export interface CartItem {
  productId: number;
  variantId: number;              // 0 = من غير خيارات
  productName: string;
  productImageUrl: string | null; // صورة اللون المختار لو موجودة
  optionsText: string | null;     // "اللون: أحمر · المقاس: M"
  unitPrice: number;
  quantity: number;
  availableStock: number;         // أقصى كمية للسطر ده
  subtotal: number;
  originalUnitPrice: number;
}

export interface Cart {
  id: number;
  items: CartItem[];
  totalPrice: number;
  removedCount: number;
}

export interface AddToCartRequest {
  productId: number;
  quantity: number;
  variantId?: number; // مطلوب للمنتجات اللي لها خيارات، وبيتجاهل (0) للباقي
}