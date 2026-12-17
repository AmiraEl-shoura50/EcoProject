import { Component, OnInit, computed, input, output, signal } from '@angular/core';
import { LucideAngularModule, ImagePlus, Plus, Trash2, X } from 'lucide-angular';
import { ProductService } from '../../../core/services/product';
import { ToastService } from '../../../core/services/toast';
import { Product, ProductImage, SaveProductOptionsRequest } from '../../../core/models/product.model';

// نفس حدود الباك (ProductOptionRules و StockRules)
const MAX_OPTIONS = 2;
const MAX_VALUES = 10;
const MAX_VARIANTS = 50;
const MAX_STOCK = 1_000_000;
const MAX_TEXT = 50;

interface ValueDraft {
  key: string;            // مفتاح ثابت في الواجهة (مش نص القيمة)
  id: number | null;      // رقم القيمة على السيرفر لو موجودة
  value: string;
  imageId: number | null;
}

interface OptionDraft {
  key: string;
  id: number | null;
  name: string;
  values: ValueDraft[];
}

interface ComboState {
  included: boolean;
  stock: number;
}

interface ComboRow {
  key: string;
  first: ValueDraft;
  second: ValueDraft | null;
}

@Component({
  selector: 'app-product-options-editor',
  standalone: true,
  imports: [LucideAngularModule],
  templateUrl: './product-options-editor.html'
})
export class ProductOptionsEditor implements OnInit {
  readonly PlusIcon = Plus;
  readonly TrashIcon = Trash2;
  readonly CloseIcon = X;
  readonly ImageIcon = ImagePlus;

  readonly maxOptions = MAX_OPTIONS;
  readonly maxValues = MAX_VALUES;
  readonly maxVariants = MAX_VARIANTS;

  productId = input.required<number>();
  saved = output<void>();
  closed = output<void>();

  isLoading = signal<boolean>(true);
  isSaving = signal<boolean>(false);
  productName = signal<string>('');
  images = signal<ProductImage[]>([]);
  hadOptions = signal<boolean>(false);

  options = signal<OptionDraft[]>([]);
  combos = signal<Record<string, ComboState>>({});
  pickerKey = signal<string | null>(null); // القيمة اللي نافذة اختيار صورتها مفتوحة

  private counter = 0;

  constructor(
    private productService: ProductService,
    private toastService: ToastService
  ) {}

  ngOnInit(): void {
    this.productService.getById(this.productId()).subscribe({
      next: (response) => {
        this.hydrate(response.data);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
        this.closed.emit();
      }
    });
  }

  // ================= تحميل الحالة الحالية =================

  private hydrate(product: Product): void {
    this.productName.set(product.name);
    this.images.set(product.images ?? []);

    const drafts: OptionDraft[] = (product.options ?? []).map(option => ({
      key: `eo${option.id}`,
      id: option.id,
      name: option.name,
      values: option.values.map(value => ({
        key: `ev${value.id}`,
        id: value.id,
        value: value.value,
        imageId: value.imageId
      }))
    }));

    this.options.set(drafts);
    this.hadOptions.set(drafts.length > 0);

    // التركيبات الموجودة بكمياتها. أي تركيبة مش موجودة (البائع مكانش عاملها) تبدأ غير محددة
    const stockByKey = new Map<string, number>();
    for (const variant of product.variants ?? []) {
      const key = variant.option2ValueId !== null
        ? `ev${variant.option1ValueId}|ev${variant.option2ValueId}`
        : `ev${variant.option1ValueId}`;
      stockByKey.set(key, variant.stockQuantity);
    }

    const state: Record<string, ComboState> = {};
    for (const row of this.rows()) {
      const stock = stockByKey.get(row.key);
      state[row.key] = stock === undefined
        ? { included: false, stock: 0 }
        : { included: true, stock };
    }
    this.combos.set(state);
  }

  // ================= الخيارات والقيم =================

  private newKey(prefix: string): string {
    return `${prefix}${++this.counter}`;
  }

  private updateOption(key: string, change: (option: OptionDraft) => OptionDraft): void {
    this.options.update(list => list.map(o => (o.key === key ? change(o) : o)));
  }

  addOption(): void {
    if (this.options().length >= MAX_OPTIONS) return;

    this.options.update(list => [
      ...list,
      { key: this.newKey('no'), id: null, name: '', values: [this.blankValue()] }
    ]);
  }

  removeOption(key: string): void {
    this.options.update(list => list.filter(o => o.key !== key));
  }

  setOptionName(key: string, name: string): void {
    this.updateOption(key, o => ({ ...o, name }));
  }

  private blankValue(): ValueDraft {
    return { key: this.newKey('nv'), id: null, value: '', imageId: null };
  }

  addValue(optionKey: string): void {
    this.updateOption(optionKey, o =>
      o.values.length >= MAX_VALUES ? o : { ...o, values: [...o.values, this.blankValue()] }
    );
  }

  removeValue(optionKey: string, valueKey: string): void {
    this.updateOption(optionKey, o => ({ ...o, values: o.values.filter(v => v.key !== valueKey) }));
    if (this.pickerKey() === valueKey) this.pickerKey.set(null);
  }

  setValueText(optionKey: string, valueKey: string, text: string): void {
    this.updateOption(optionKey, o => ({
      ...o,
      values: o.values.map(v => (v.key === valueKey ? { ...v, value: text } : v))
    }));
  }

  // ================= الصور =================

  togglePicker(valueKey: string): void {
    this.pickerKey.update(current => (current === valueKey ? null : valueKey));
  }

  pickImage(optionKey: string, valueKey: string, imageId: number | null): void {
    this.updateOption(optionKey, o => ({
      ...o,
      values: o.values.map(v => (v.key === valueKey ? { ...v, imageId } : v))
    }));
    this.pickerKey.set(null);
  }

  imageUrl(imageId: number | null): string | null {
    if (imageId === null) return null;
    return this.images().find(i => i.id === imageId)?.url ?? null;
  }

  // ================= التركيبات =================

  // الخيارات بعد تجاهل القيم الفاضية (دي اللي بتتحول لتركيبات وبتتبعت)
  private cleanOptions = computed<OptionDraft[]>(() =>
    this.options()
      .map(o => ({ ...o, values: o.values.filter(v => v.value.trim() !== '') }))
      .filter(o => o.values.length > 0)
  );

  rows = computed<ComboRow[]>(() => {
    const [first, second] = this.cleanOptions();
    if (!first) return [];

    const list: ComboRow[] = [];
    for (const a of first.values) {
      if (second) {
        for (const b of second.values) list.push({ key: `${a.key}|${b.key}`, first: a, second: b });
      } else {
        list.push({ key: a.key, first: a, second: null });
      }
    }
    return list;
  });

  // التركيبة الجديدة (قيمة اتضافت دلوقتي) بتبدأ محددة بكمية صفر
  stateOf(key: string): ComboState {
    return this.combos()[key] ?? { included: true, stock: 0 };
  }

  setIncluded(key: string, included: boolean): void {
    this.combos.update(c => ({ ...c, [key]: { ...this.stateOf(key), included } }));
  }

  setStock(key: string, raw: string): void {
    const text = raw.trim();
    const stock = text === '' ? 0 : Number(text);
    this.combos.update(c => ({ ...c, [key]: { ...this.stateOf(key), stock } }));
  }

  rowLabel(row: ComboRow): string {
    const first = row.first.value.trim();
    return row.second ? `${first} · ${row.second.value.trim()}` : first;
  }

  includedCount = computed<number>(() =>
    this.rows().filter(r => this.stateOf(r.key).included).length
  );

  totalStock = computed<number>(() =>
    this.rows()
      .filter(r => this.stateOf(r.key).included)
      .reduce((sum, r) => sum + (Number.isFinite(this.stateOf(r.key).stock) ? this.stateOf(r.key).stock : 0), 0)
  );

  // ================= الحفظ =================

  // بترجّع رسالة الخطأ، أو null لو كل شيء سليم
  private validate(): string | null {
    const options = this.options();
    if (options.length === 0) return null; // إلغاء كل الخيارات

    const names = new Set<string>();

    for (const option of options) {
      const name = option.name.trim();
      if (!name) return 'اسم الخيار مطلوب';
      if (name.length > MAX_TEXT) return `اسم الخيار «${name}» طويل جدًا`;
      if (!names.add(name.toLowerCase())) return `الخيار «${name}» مكرر`;

      const texts = option.values.map(v => v.value.trim()).filter(t => t !== '');
      if (texts.length === 0) return `أضف قيمة واحدة على الأقل للخيار «${name}»`;
      if (texts.length > MAX_VALUES) return `الحد الأقصى ${MAX_VALUES} قيم للخيار «${name}»`;

      const seen = new Set<string>();
      for (const text of texts) {
        if (text.length > MAX_TEXT) return `القيمة «${text}» طويلة جدًا`;
        if (!seen.add(text.toLowerCase())) return `القيمة «${text}» مكررة في الخيار «${name}»`;
      }
    }

    const included = this.rows().filter(r => this.stateOf(r.key).included);
    if (included.length === 0) return 'حدد تركيبة واحدة على الأقل';
    if (included.length > MAX_VARIANTS) {
      return `الحد الأقصى ${MAX_VARIANTS} تركيبة، ألغِ تحديد ${included.length - MAX_VARIANTS} تركيبة`;
    }

    for (const row of included) {
      const { stock } = this.stateOf(row.key);
      if (!Number.isInteger(stock) || stock < 0 || stock > MAX_STOCK) {
        return `كمية «${this.rowLabel(row)}» يجب أن تكون رقمًا صحيحًا بين 0 و 1,000,000`;
      }
    }

    // كل قيمة لازم تدخل في تركيبة محددة، وإلا العميل هيختارها ومش هيلاقي مخزون
    for (const option of this.cleanOptions()) {
      for (const value of option.values) {
        const used = included.some(r => r.first.key === value.key || r.second?.key === value.key);
        if (!used) return `القيمة «${value.value.trim()}» غير مستخدمة في أي تركيبة، حدد لها تركيبة أو احذفها`;
      }
    }

    return null;
  }

  save(): void {
    const error = this.validate();
    if (error) {
      this.toastService.show(error, 'error');
      return;
    }

    if (this.options().length === 0 && this.hadOptions()) {
      const ok = confirm('سيتم إلغاء كل الخيارات والتركيبات، وسيبقى مخزون المنتج الحالي كما هو ويمكنك تعديله بعد ذلك. هل تريد المتابعة؟');
      if (!ok) return;
    }

    const body: SaveProductOptionsRequest = {
      options: this.cleanOptions().map(option => ({
        id: option.id,
        name: option.name.trim(),
        values: option.values.map(value => ({
          id: value.id,
          value: value.value.trim(),
          imageId: value.imageId
        }))
      })),
      variants: this.rows()
        .filter(row => this.stateOf(row.key).included)
        .map(row => ({
          value1: row.first.value.trim(),
          value2: row.second ? row.second.value.trim() : null,
          stockQuantity: this.stateOf(row.key).stock
        }))
    };

    this.isSaving.set(true);

    this.productService.saveOptions(this.productId(), body).subscribe({
      next: () => {
        this.isSaving.set(false);
        this.toastService.show('تم حفظ الخيارات والكميات بنجاح', 'success');
        this.saved.emit();
      },
      error: () => this.isSaving.set(false) // رسالة الخطأ بتظهر من الـ Interceptor
    });
  }

  close(): void {
    this.closed.emit();
  }
}