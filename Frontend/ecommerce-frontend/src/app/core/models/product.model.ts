export interface Product {
  id: number;
  name: string;
  description: string;
  price: number;
  stockQuantity: number;
  rating: number;
  categoryId: number;
  categoryName: string;
  sellerId: number;
  sellerStoreName: string;
  reviewsCount: number;
  imageUrl: string | null;
  discountedPrice: number | null;
  discountPercent: number | null;
  discountEndDate: string | null;
  isHiddenBySeller: boolean;
  isHiddenByAdmin: boolean;
  isCategoryHidden: boolean;
  images: ProductImage[];
  hasOptions: boolean;
  options: ProductOption[];
  variants: ProductVariant[];
}

export interface ProductQueryParams {
  searchTerm?: string;
  categoryId?: number;
  minPrice?: number;
  maxPrice?: number;
  sortBy?: string;
  pageNumber?: number;
  pageSize?: number;
  sellerId?: number;
  stockFilter?: string;
  visibilityFilter?: string;
}

export interface PaginatedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}
export interface DeleteProductsResult {
  deletedCount: number;
  blockedCount: number;
}

export interface StockSummary {
  outOfStock: number;
  lowStock: number;
  hiddenCount: number;
  variantOutOfStock: number;
  variantLowStock: number;
  lowStockVariants: LowStockVariant[];
}
export interface ProductImage {
  id: number;
  url: string;
}
// ===== خيارات المنتج (اللون، المقاس...) =====
export interface ProductOptionValue {
  id: number;
  value: string;
  imageId: number | null; // صورة من معرض المنتج (images) بنفس الـ id
}

export interface ProductOption {
  id: number;
  name: string;
  values: ProductOptionValue[];
}

export interface ProductVariant {
  id: number;
  option1ValueId: number;
  option2ValueId: number | null;
  stockQuantity: number;
}

// ===== طلب حفظ الخيارات (محرر البائع) =====
export interface OptionValueInput {
  id?: number | null;      // null = قيمة جديدة
  value: string;
  imageId?: number | null;
}

export interface OptionInput {
  id?: number | null;      // null = خيار جديد
  name: string;
  values: OptionValueInput[];
}

export interface VariantInput {
  value1: string;          // نص قيمة الخيار الأول
  value2?: string | null;  // نص قيمة الخيار الثاني
  stockQuantity: number;
}

export interface SaveProductOptionsRequest {
  options: OptionInput[];
  variants: VariantInput[];
}

export interface VariantStockResult {
  variantStockQuantity: number;
  productStockQuantity: number;
}
export interface LowStockVariant {
  productId: number;
  productName: string;
  productImageUrl: string | null;
  variantId: number;
  optionsText: string;
  stockQuantity: number;
}