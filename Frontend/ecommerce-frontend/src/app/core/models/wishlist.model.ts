export interface WishlistItem {
  productId: number;
  productName: string;
  productImageUrl: string | null;
  price: number;
  stockQuantity: number;
  rating: number;
  originalPrice: number;
  hasOptions: boolean;
}

export interface Wishlist {
  id: number;
  items: WishlistItem[];
}