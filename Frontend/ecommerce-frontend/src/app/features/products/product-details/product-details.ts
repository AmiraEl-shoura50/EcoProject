import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideAngularModule, Heart, Minus, Plus, ShoppingCart } from 'lucide-angular';
import { ProductService } from '../../../core/services/product';
import { CartService } from '../../../core/services/cart';
import { WishlistService } from '../../../core/services/wishlist';
import { AuthService } from '../../../core/services/auth';
import { ToastService } from '../../../core/services/toast';
import { Product, ProductOption, ProductOptionValue, ProductVariant } from '../../../core/models/product.model';
import { ProductReviews } from '../../../shared/components/product-reviews/product-reviews';
import { Stars } from '../../../shared/components/stars/stars';
import { ProductGallery } from '../../../shared/components/product-gallery/product-gallery';

@Component({
  selector: 'app-product-details',
  standalone: true,
  imports: [CommonModule, LucideAngularModule, ProductReviews, Stars, RouterLink, ProductGallery],
  templateUrl: './product-details.html',
  styleUrl: './product-details.css'
})
export class ProductDetails implements OnInit {
  product = signal<Product | null>(null);
  isLoading = signal<boolean>(true);
  quantity = signal<number>(1);
  isAddingToCart = signal<boolean>(false);

  // اختيار العميل: optionId -> valueId
  selected = signal<Record<number, number>>({});

  readonly HeartIcon = Heart;
  readonly MinusIcon = Minus;
  readonly PlusIcon = Plus;
  readonly CartIcon = ShoppingCart;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private productService: ProductService,
    public cartService: CartService,
    public wishlistService: WishlistService,
    public authService: AuthService,
    private toastService: ToastService
  ) {}

  ngOnInit(): void {
    this.route.params.subscribe(params => {
      this.loadProduct(+params['id']);
    });
  }

  private loadProduct(id: number): void {
    this.isLoading.set(true);
    this.quantity.set(1);
    this.selected.set({});

    this.productService.getById(id).subscribe({
      next: (response) => {
        this.product.set(response.data);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
      }
    });
  }

  // ================= الخيارات =================

  options = computed<ProductOption[]>(() => this.product()?.options ?? []);
  hasOptions = computed<boolean>(() => (this.product()?.hasOptions ?? false) && this.options().length > 0);

  // الخيارات اللي العميل لسه ما اختارش قيمة فيها
  missingOptions = computed<ProductOption[]>(() =>
    this.options().filter(option => this.selected()[option.id] === undefined)
  );

  selectedVariant = computed<ProductVariant | null>(() => {
    if (!this.hasOptions() || this.missingOptions().length > 0) return null;

    const [first, second] = this.options();
    const value1 = this.selected()[first.id];
    const value2 = second ? this.selected()[second.id] : null;

    return this.product()?.variants.find(
      v => v.option1ValueId === value1 && (v.option2ValueId ?? null) === value2
    ) ?? null;
  });

  // الاختيار كامل لكن التركيبة نفدت أو مش موجودة
  isCombinationUnavailable = computed<boolean>(() =>
    this.hasOptions() &&
    this.missingOptions().length === 0 &&
    (this.selectedVariant()?.stockQuantity ?? 0) === 0
  );

  // مخزون التركيبة المختارة، أو مخزون المنتج لو من غير خيارات
  availableStock = computed<number>(() => {
    if (!this.hasOptions()) return this.product()?.stockQuantity ?? 0;
    return this.selectedVariant()?.stockQuantity ?? 0;
  });

  // لحد ما العميل يكمّل اختياره منعرفش المخزون، فنسيب الكمية 1
  maxQuantity = computed<number>(() =>
    this.hasOptions() && !this.selectedVariant() ? 1 : this.availableStock()
  );

  // أول قيمة مختارة مربوطة بصورة، بتحدد الصورة اللي تظهر في الـ Gallery
  focusUrl = computed<string | null>(() => {
    const product = this.product();
    if (!product) return null;

    for (const option of this.options()) {
      const valueId = this.selected()[option.id];
      const value = option.values.find(v => v.id === valueId);
      const url = value ? this.imageOf(value) : null;
      if (url) return url;
    }

    return null;
  });

  imageOf(value: ProductOptionValue): string | null {
    if (value.imageId == null) return null;
    return this.product()?.images?.find(image => image.id === value.imageId)?.url ?? null;
  }

  isSelected(option: ProductOption, value: ProductOptionValue): boolean {
    return this.selected()[option.id] === value.id;
  }

  selectedValueName(option: ProductOption): string | null {
    const valueId = this.selected()[option.id];
    return option.values.find(v => v.id === valueId)?.value ?? null;
  }

  // القيمة دي مفيش لها أي مخزون في أي تركيبة
  isOutOfStock(option: ProductOption, value: ProductOptionValue): boolean {
    const slot = this.slotOf(option);
    return !(this.product()?.variants ?? []).some(
      v => v.stockQuantity > 0 && this.variantHasValue(v, slot, value.id)
    );
  }

  // القيمة متاحة، لكن مش مع الاختيار الحالي للخيار التاني (باهتة بس قابلة للاختيار)
  isDimmed(option: ProductOption, value: ProductOptionValue): boolean {
    const other = this.options().find(o => o.id !== option.id);
    if (!other) return false;

    const otherValueId = this.selected()[other.id];
    if (otherValueId === undefined) return false;

    const slot = this.slotOf(option);
    const otherSlot = this.slotOf(other);

    return !(this.product()?.variants ?? []).some(
      v => v.stockQuantity > 0 &&
           this.variantHasValue(v, slot, value.id) &&
           this.variantHasValue(v, otherSlot, otherValueId)
    );
  }

  select(option: ProductOption, value: ProductOptionValue): void {
    if (this.isOutOfStock(option, value)) return;

    this.selected.update(current => ({ ...current, [option.id]: value.id }));
    this.quantity.update(q => Math.max(1, Math.min(q, this.maxQuantity())));
  }

  private slotOf(option: ProductOption): number {
    return this.options().findIndex(o => o.id === option.id);
  }

  // الخيار الأول = Option1ValueId، والتاني = Option2ValueId
  private variantHasValue(variant: ProductVariant, slot: number, valueId: number): boolean {
    return slot === 0 ? variant.option1ValueId === valueId : variant.option2ValueId === valueId;
  }

  // ================= الكمية والسلة =================

  increaseQuantity(): void {
    if (this.quantity() < this.maxQuantity()) {
      this.quantity.update(q => q + 1);
    }
  }

  decreaseQuantity(): void {
    if (this.quantity() > 1) {
      this.quantity.update(q => q - 1);
    }
  }

  addToCart(): void {
    if (!this.authService.isLoggedIn()) {
      this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
      return;
    }

    const product = this.product();
    if (!product) return;

    const missing = this.missingOptions();
    if (this.hasOptions() && missing.length > 0) {
      this.toastService.show(`اختر ${missing.map(o => o.name).join(' و')} أولًا`, 'info');
      return;
    }

    this.isAddingToCart.set(true);

    this.cartService.addItem({
      productId: product.id,
      variantId: this.selectedVariant()?.id ?? 0,
      quantity: this.quantity()
    }).subscribe({
      next: () => {
        this.isAddingToCart.set(false);
        this.toastService.show('تمت الإضافة للسلة بنجاح', 'success');
      },
      error: () => {
        this.isAddingToCart.set(false);
      }
    });
  }

  toggleWishlist(): void {
    if (!this.authService.isLoggedIn()) {
      this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
      return;
    }

    const product = this.product();
    if (!product) return;

    if (this.wishlistService.isInWishlist(product.id)) {
      this.wishlistService.removeItem(product.id).subscribe({
        next: () => this.toastService.show('تمت الإزالة من المفضلة', 'success')
      });
    } else {
      this.wishlistService.addItem(product.id).subscribe({
        next: () => this.toastService.show('تمت الإضافة للمفضلة', 'success')
      });
    }
  }

  scrollToReviews(): void {
    document.getElementById('reviews')?.scrollIntoView({ behavior: 'smooth' });
  }

  // البائع والمدير مينفعش يشتروا
  get cannotBuy(): boolean {
    const role = this.authService.userRole();
    return role === 'Seller' || role === 'Admin';
  }

  galleryImages = computed<string[]>(() => {
    const product = this.product();
    if (!product) return [];

    const urls = product.images?.map(image => image.url) ?? [];
    return urls.length > 0 ? urls : (product.imageUrl ? [product.imageUrl] : []);
  });
}