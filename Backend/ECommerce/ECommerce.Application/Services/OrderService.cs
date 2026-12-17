using AutoMapper;
using ECommerce.Application.DTOs.Common;
using ECommerce.Application.DTOs.Order;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Interfaces.Services;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Application.Common;
namespace ECommerce.Application.Services;

public class OrderService : IOrderService
{

    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEmailService _emailService;
    private readonly INotificationService _notificationService;
    private readonly IFileStorageService _fileStorageService;
    private readonly IPaymentService _paymentService;
    private readonly IPricingService _pricingService;
    private readonly IStockService _stockService;

    private readonly IVariantImageService _variantImages;
    public OrderService(
     IUnitOfWork unitOfWork,
     IMapper mapper,
     IEmailService emailService,
     INotificationService notificationService,
     IFileStorageService fileStorageService,
     IPaymentService paymentService,
     IPricingService pricingService,
     IStockService stockService,
     IVariantImageService variantImages)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _emailService = emailService;
        _notificationService = notificationService;
        _fileStorageService = fileStorageService;
        _paymentService = paymentService;
        _pricingService = pricingService;
        _stockService = stockService;
        _variantImages = variantImages;
    }



    public async Task<IEnumerable<CheckoutResultDto>> CheckoutAsync(int customerId, CreateOrderDto dto)
    {
        var cart = await _unitOfWork.Carts.GetByCustomerIdAsync(customerId);
        if (cart is null || !cart.Items.Any())
            return Enumerable.Empty<CheckoutResultDto>();

        var paymentMethod = await _unitOfWork.PaymentMethods.GetByIdAsync(dto.PaymentMethodId);
        if (paymentMethod is null || paymentMethod.IsHidden)
            return Enumerable.Empty<CheckoutResultDto>();
        var unavailable = await _unitOfWork.Products.GetUnavailableIdsAsync(cart.Items.Select(i => i.ProductId).ToList());
        if (unavailable.Count > 0)
            return Enumerable.Empty<CheckoutResultDto>();
        // يتحقق من التركيبات والمخزون ويخصمهم (null = في سطر غير صالح، ومفيش حاجة اتغيّرت)
        var optionTexts = await _stockService.TryDeductAsync(cart.Items.ToList());
        if (optionTexts is null)
            return Enumerable.Empty<CheckoutResultDto>();

        // ✅ دفتر الأسعار بيتحمّل مرة واحدة لكل الطلب
        var priceBook = await _pricingService.LoadAsync();

        var groupedBySeller = cart.Items.GroupBy(i => i.Product.SellerId);
        var createdOrders = new List<(Order Order, int SellerId)>();

        foreach (var group in groupedBySeller)
        {
            var order = new Order
            {
                CustomerId = customerId,
                PaymentMethodId = dto.PaymentMethodId,
                Status = OrderStatus.Pending,
                CreatedDate = DateTime.UtcNow,
                Items = new List<OrderItem>()
            };

            decimal totalAmount = 0;

            foreach (var item in group)
            {
                // ✅ السعر بعد الخصم لحظة الشراء، وده اللي بيتسجل في الطلب ويتحاسب بيه العميل
                var unitPrice = priceBook.GetPrice(item.Product).Final;

                order.Items.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    VariantId = item.VariantId,
                    OptionsText = optionTexts.GetValueOrDefault(item.VariantId),
                    Quantity = item.Quantity,
                    UnitPrice = unitPrice
                });

                totalAmount += unitPrice * item.Quantity;
            }

            order.TotalAmount = totalAmount;
            await _unitOfWork.Orders.AddAsync(order);
            createdOrders.Add((order, group.Key));
        }

        cart.Items.Clear();

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (ConcurrencyException)
        {
            // عميل تاني اشترى من نفس المخزون في نفس اللحظة، ومفيش حاجة اتحفظت
            return Enumerable.Empty<CheckoutResultDto>();
        }

        var results = new List<CheckoutResultDto>();
        var allCreatedOrders = new List<Order>();

        foreach (var (order, sellerId) in createdOrders)
        {
            var seller = await _unitOfWork.Sellers.GetByIdAsync(sellerId);
            if (seller is not null)
            {
                await _notificationService.CreateAndSendAsync(
                    seller.UserId, "طلب جديد! 📦", $"وصلك طلب جديد رقم #{order.Id}");
            }

            var full = await _unitOfWork.Orders.GetWithItemsAsync(order.Id);
            if (full is null) continue;
            allCreatedOrders.Add(full);
        }

        foreach (var order in allCreatedOrders)
        {
            string? paymentUrl = null;

            if (paymentMethod.Type == PaymentMethodType.Gateway)
            {
                paymentUrl = await _paymentService.InitiateGatewayPaymentAsync(order.Id);
            }
            else
            {
                var customerEmail = order.Customer?.User?.Email;
                if (!string.IsNullOrEmpty(customerEmail))
                {
                    var transferLink = string.IsNullOrEmpty(order.PaymentMethod.TransferUrl)
                        ? string.Empty
                        : $"<p><a href=\"{System.Net.WebUtility.HtmlEncode(order.PaymentMethod.TransferUrl)}\">اضغط هنا لإتمام التحويل</a></p>";

                    _ = _emailService.SendEmailAsync(customerEmail,
                        $"طلبك #{order.Id} في انتظار تأكيد الدفع",
                        $"<p>يرجى تحويل {order.TotalAmount} جنيه عبر {order.PaymentMethod.MethodName} ثم رفع إثبات التحويل</p>{transferLink}");
                }
            }

            var refreshedOrder = await _unitOfWork.Orders.GetWithItemsAsync(order.Id);
            results.Add(new CheckoutResultDto
            {
                Order = _mapper.Map<OrderDto>(refreshedOrder),
                PaymentUrl = paymentUrl
            });
        }

        await _variantImages.ApplyAsync(results.SelectMany(r => r.Order.Items));

        return results;
    }
 

    public async Task<PaymentProofDto?> SubmitPaymentProofAsync(int customerId, int orderId, SubmitPaymentProofDto dto)
    {
        var order = await _unitOfWork.Orders.GetWithItemsAsync(orderId);
        if (order is null || order.CustomerId != customerId) return null;
        if (order.PaymentGroupId is not null) return null; // الإثبات بيتم على الدفعة مش الطلب
        // ✅ الميزة دي بس لطريقة الدفع اليدوية
        if (order.PaymentMethod.Type != PaymentMethodType.Manual) return null;

        if (order.Status != OrderStatus.Pending) return null;

        using var stream = dto.Image.OpenReadStream();
        var imageUrl = await _fileStorageService.UploadImageAsync(stream, dto.Image.FileName, "payment-proofs");

        var proof = new PaymentProof
        {
            OrderId = orderId,
            ImageUrl = imageUrl,
            TransferReference = dto.TransferReference,
            SubmittedAt = DateTime.UtcNow,
            IsApproved = null
        };

        await _unitOfWork.PaymentProofs.AddAsync(proof);

        order.Status = OrderStatus.AwaitingConfirmation;
        _unitOfWork.Orders.Update(order);

        await _unitOfWork.SaveChangesAsync();

        var sellerId = order.Items.First().Product.SellerId;
        var seller = await _unitOfWork.Sellers.GetByIdAsync(sellerId);
        if (seller is not null)
        {
            await _notificationService.CreateAndSendAsync(
                seller.UserId, "إثبات دفع جديد 🧾", $"العميل أرسل إثبات دفع للطلب #{orderId}، برجاء المراجعة");
        }

        return _mapper.Map<PaymentProofDto>(proof);
    }

    public async Task<bool> ReviewPaymentProofAsync(int sellerId, int orderId, ReviewPaymentProofDto dto)
    {
        var order = await _unitOfWork.Orders.GetWithItemsAsync(orderId);
        if (order is null) return false;
        if (order.PaymentGroupId is not null) return false; // مراجعة الدفع بقت للأدمن
        var hasSellerProduct = order.Items.Any(i => i.Product.SellerId == sellerId);
        if (!hasSellerProduct) return false;

        if (order.Status != OrderStatus.AwaitingConfirmation) return false;

        var latestProof = order.PaymentProofs
            .Where(p => p.IsApproved == null)
            .OrderByDescending(p => p.SubmittedAt)
            .FirstOrDefault();

        if (latestProof is null) return false;

        latestProof.ReviewedAt = DateTime.UtcNow;
        latestProof.IsApproved = dto.Approve;

        if (dto.Approve)
        {
            order.Status = OrderStatus.Confirmed;
        }
        else
        {
            latestProof.RejectionReason = dto.RejectionReason;
            order.Status = OrderStatus.Pending;
        }

        _unitOfWork.PaymentProofs.Update(latestProof);
        _unitOfWork.Orders.Update(order);
        await _unitOfWork.SaveChangesAsync();

        await _notificationService.CreateAndSendAsync(
            order.Customer.UserId,
            dto.Approve ? "تم تأكيد الدفع ✅" : "تم رفض إثبات الدفع ❌",
            dto.Approve
                ? $"تم تأكيد استلام دفعتك للطلب #{order.Id}"
                : $"تم رفض إثبات الدفع للطلب #{order.Id}. السبب: {dto.RejectionReason ?? "غير محدد"}");

        return true;
    }

   

    public async Task<bool> CancelAsync(int orderId, int customerId)
    {
        var order = await _unitOfWork.Orders.GetWithItemsAsync(orderId);
        if (order is null || order.CustomerId != customerId) return false;

        if (order.Status != OrderStatus.Pending &&
            order.Status != OrderStatus.AwaitingConfirmation &&
            order.Status != OrderStatus.Confirmed)
            return false;

        await _stockService.RestoreAsync(order.Items);

        order.Status = OrderStatus.Cancelled;
        _unitOfWork.Orders.Update(order);

        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<SellerOrderDto>> GetOrdersForSellerAsync(int sellerId)
    {
        var orders = await _unitOfWork.Orders.GetBySellerAsync(sellerId);
        var dtos = _mapper.Map<List<SellerOrderDto>>(orders);

        await _variantImages.ApplyAsync(dtos.SelectMany(o => o.Items));
        return dtos;
    }


    public async Task<bool> UpdateStatusAsync(int orderId, int sellerId, string newStatus)
    {
        var order = await _unitOfWork.Orders.GetWithItemsAsync(orderId);
        if (order is null) return false;

        var hasSellerProduct = order.Items.Any(i => i.Product.SellerId == sellerId);
        if (!hasSellerProduct) return false;

        if (!Enum.TryParse<OrderStatus>(newStatus, true, out var status)) return false;

        var validTransitions = new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Confirmed] = new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
            [OrderStatus.Shipped] = new[] { OrderStatus.Delivered },
        };

        if (!validTransitions.TryGetValue(order.Status, out var allowedNext) || !allowedNext.Contains(status))
            return false;
        // ✅ لو البائع ألغى الطلب، نرجّع الكميات للمخزون (زي إلغاء العميل بالظبط)
        if (status == OrderStatus.Cancelled)
        {
            await _stockService.RestoreAsync(order.Items);
        }

        order.Status = status;

        if (status == OrderStatus.Delivered)
        {
            order.CompletedDate = DateTime.UtcNow;
        }

        _unitOfWork.Orders.Update(order);
        await _unitOfWork.SaveChangesAsync();

        await _notificationService.CreateAndSendAsync(
            order.Customer.UserId, "تحديث حالة الطلب", $"طلبك #{order.Id} أصبح: {status}");

        return true;
    }
    public async Task<int> DeleteCancelledForSellerAsync(int sellerId, List<int> orderIds)
    {
        // ✅ الفلترة جوه الـ Query: طلبات هذا البائع فقط، وملغية فقط
        var orders = (await _unitOfWork.Orders.FindAsync(o =>
            orderIds.Contains(o.Id) &&
            o.Status == OrderStatus.Cancelled &&
            !o.IsDeletedBySeller &&
            o.Items.Any(i => i.Product.SellerId == sellerId))).ToList();

        foreach (var order in orders)
        {
            order.IsDeletedBySeller = true;
            _unitOfWork.Orders.Update(order);
        }

        await _unitOfWork.SaveChangesAsync();
        return orders.Count;
    }
    public async Task<int> DeleteCancelledAsync(int customerId, List<int> orderIds)
    {
        // ✅ بنفلتر بالـ customerId والحالة، فمحدش يقدر يمسح طلب غيره أو طلب لسه شغال
        var orders = (await _unitOfWork.Orders.FindAsync(o =>
            orderIds.Contains(o.Id) &&
            o.CustomerId == customerId &&
            o.Status == OrderStatus.Cancelled &&
            !o.IsDeletedByCustomer)).ToList();

        foreach (var order in orders)
        {
            order.IsDeletedByCustomer = true;
            _unitOfWork.Orders.Update(order);
        }

        await _unitOfWork.SaveChangesAsync();
        return orders.Count;
    }


    public async Task<OrderDto?> GetByIdAsync(int orderId, int customerId)
    {
        var order = await _unitOfWork.Orders.GetWithItemsAsync(orderId);
        if (order is null || order.CustomerId != customerId) return null;

        var dto = _mapper.Map<OrderDto>(order);
        await MarkReviewedItemsAsync(customerId, new[] { dto });
        await _variantImages.ApplyAsync(dto.Items);
        return dto;
    }

    public async Task<PaginatedResultDto<OrderDto>> GetMyOrdersAsync(int customerId, int pageNumber, int pageSize)
    {
        var (items, totalCount) = await _unitOfWork.Orders.GetByCustomerPagedAsync(customerId, pageNumber, pageSize);

        var dtos = _mapper.Map<List<OrderDto>>(items);
        await MarkReviewedItemsAsync(customerId, dtos);
        await _variantImages.ApplyAsync(dtos.SelectMany(o => o.Items));
        return new PaginatedResultDto<OrderDto>
        {
            Items = dtos,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // بتعلّم عناصر الطلبات المتوصّلة اللي العميل قيّمها قبل كده (استعلام واحد لكل الصفحة)
    private async Task MarkReviewedItemsAsync(int customerId, IEnumerable<OrderDto> orders)
    {
        var delivered = orders.Where(o => o.Status == OrderStatus.Delivered.ToString()).ToList();
        if (delivered.Count == 0) return;

        var reviewed = await _unitOfWork.Reviews.GetReviewedItemsAsync(
            customerId, delivered.Select(o => o.Id).ToList());

        var keys = reviewed.ToHashSet();

        foreach (var order in delivered)
            foreach (var item in order.Items)
                item.IsReviewed = keys.Contains((order.Id, item.ProductId));
    }

}



