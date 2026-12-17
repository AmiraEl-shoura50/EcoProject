export interface CreateOrderRequest {
  paymentMethodId: number;
}

export interface OrderItem {
  productId: number;
  variantId: number;
  optionsText: string | null; // "اللون: أحمر · المقاس: M" (نص ثابت وقت الشراء)
  productName: string;
  productImageUrl: string | null;
  quantity: number;
  unitPrice: number;
  subtotal: number;
  isReviewed: boolean;
  
}


export interface Order {
  id: number;
  status: string;
  createdDate: string;
  completedDate: string | null;
  totalAmount: number;
  paymentMethodName: string;
  paymentMethodType: 'Manual' | 'Gateway';
  paymentGroupId: number | null;
  items: OrderItem[];
  paymentTransferUrl: string | null;
}

export interface CheckoutResult {
  order: Order;
  paymentUrl: string | null;
}
export interface PaymentProof {
  id: number;
  orderId: number;
  imageUrl: string;
  transferReference: string | null;
  submittedAt: string;
  reviewedAt: string | null;
  isApproved: boolean | null;
  rejectionReason: string | null;
}
export interface SellerOrder {
  id: number;
  status: string;
  createdDate: string;
  totalAmount: number;
  paymentMethodName: string;
  paymentMethodType: 'Manual' | 'Gateway';
  customerName: string;
  customerPhone: string | null;
  customerAddress: string;
  items: OrderItem[];
  latestPaymentProof: PaymentProof | null;
}
export interface CheckoutResponse {
  paymentGroupId: number | null;
  totalAmount: number;
  orders: CheckoutResult[];
}