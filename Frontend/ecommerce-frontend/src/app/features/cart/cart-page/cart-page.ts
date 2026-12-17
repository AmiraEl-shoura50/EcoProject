import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { LucideAngularModule, Minus, Plus, Trash2 } from 'lucide-angular';
import { CartService } from '../../../core/services/cart';
import { ToastService } from '../../../core/services/toast';
import { CartItem } from '../../../core/models/cart.model';

@Component({
  selector: 'app-cart-page',
  standalone: true,
  imports: [CommonModule, RouterLink, LucideAngularModule],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.css'
})
export class CartPage implements OnInit {
  readonly MinusIcon = Minus;
  readonly PlusIcon = Plus;
  readonly TrashIcon = Trash2;

  constructor(
    public cartService: CartService,
    private toastService: ToastService
  ) {}

  ngOnInit(): void {
    this.cartService.loadCart();
  }

  // السطر بيتحدد بالمنتج + التركيبة (نفس المنتج بلون مختلف = سطر مختلف)
  trackItem(item: CartItem): string {
    return `${item.productId}-${item.variantId}`;
  }

  // أقصى كمية = مخزون التركيبة (أو المنتج لو من غير خيارات)
  canIncrease(item: CartItem): boolean {
    return item.quantity < item.availableStock;
  }

  increaseQuantity(item: CartItem): void {
    if (!this.canIncrease(item)) return;
    this.cartService.updateItem(item.productId, item.quantity + 1, item.variantId).subscribe();
  }

  decreaseQuantity(item: CartItem): void {
    if (item.quantity <= 1) return;
    this.cartService.updateItem(item.productId, item.quantity - 1, item.variantId).subscribe();
  }

  removeItem(item: CartItem): void {
    this.cartService.removeItem(item.productId, item.variantId).subscribe({
      next: () => this.toastService.show('تم حذف المنتج من السلة', 'success')
    });
  }

  // إجمالي التوفير من الخصومات
  savings(): number {
    const cart = this.cartService.cart();
    if (!cart) return 0;

    const total = cart.items.reduce(
      (sum, item) => sum + (item.originalUnitPrice - item.unitPrice) * item.quantity,
      0
    );
    return Math.round(total * 100) / 100;
  }
}