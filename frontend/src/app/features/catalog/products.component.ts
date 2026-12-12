import { DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  CategoryDto,
  ProductDto,
  UnitDto,
} from '../../core/models/catalog.models';
import { CatalogService } from '../../core/services/catalog.service';

@Component({
  selector: 'app-products',
  imports: [ReactiveFormsModule, FormsModule, DecimalPipe],
  templateUrl: './products.component.html',
  styleUrl: './products.component.scss',
})
export class ProductsComponent implements OnInit {
  private readonly catalogService = inject(CatalogService);
  private readonly fb = inject(FormBuilder);

  readonly products = signal<ProductDto[]>([]);
  readonly categories = signal<CategoryDto[]>([]);
  readonly units = signal<UnitDto[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  searchQuery = '';
  selectedCategoryId = '';
  barcodeLookup = '';
  readonly barcodeResult = signal<ProductDto | null>(null);

  readonly showModal = signal(false);
  readonly editingId = signal<string | null>(null);
  readonly isSaving = signal(false);
  readonly modalError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    sku: ['', Validators.required],
    primaryBarcode: ['', Validators.required],
    additionalBarcodesText: [''],
    description: [''],
    categoryId: ['', Validators.required],
    unitId: ['', Validators.required],
    costPrice: [0, [Validators.required, Validators.min(0)]],
    sellingPrice: [0, [Validators.required, Validators.min(0)]],
    taxRatePercent: [0, [Validators.min(0)]],
    stockQuantity: [0, [Validators.min(0)]],
    reorderLevel: [5, [Validators.min(0)]],
    batchNumber: [''],
    expiryDate: [''],
    isActive: [true],
  });

  ngOnInit(): void {
    this.loadLookups();
    this.loadProducts();
  }

  loadLookups(): void {
    this.catalogService.getCategories(true).subscribe({
      next: (cats) => this.categories.set(cats),
    });
    this.catalogService.getUnits(true).subscribe({
      next: (u) => this.units.set(u),
    });
  }

  loadProducts(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);
    this.catalogService
      .searchProducts(this.searchQuery, this.selectedCategoryId || undefined)
      .subscribe({
        next: (list) => {
          this.products.set(list);
          this.isLoading.set(false);
        },
        error: () => {
          this.isLoading.set(false);
          this.errorMessage.set('Failed to load products.');
        },
      });
  }

  lookupByBarcode(): void {
    if (!this.barcodeLookup.trim()) {
      this.barcodeResult.set(null);
      return;
    }

    this.errorMessage.set(null);
    this.catalogService.getProductByBarcode(this.barcodeLookup).subscribe({
      next: (p) => this.barcodeResult.set(p),
      error: (err) => {
        this.barcodeResult.set(null);
        this.errorMessage.set(err?.error?.message ?? 'Barcode not found.');
      },
    });
  }

  openCreate(): void {
    this.editingId.set(null);
    this.modalError.set(null);
    this.form.reset({
      name: '',
      sku: '',
      primaryBarcode: '',
      additionalBarcodesText: '',
      description: '',
      categoryId: this.categories()[0]?.id ?? '',
      unitId: this.units()[0]?.id ?? '',
      costPrice: 0,
      sellingPrice: 0,
      taxRatePercent: 0,
      stockQuantity: 0,
      reorderLevel: 5,
      batchNumber: '',
      expiryDate: '',
      isActive: true,
    });
    this.showModal.set(true);
  }

  openEdit(product: ProductDto): void {
    this.editingId.set(product.id);
    this.modalError.set(null);
    this.form.patchValue({
      name: product.name,
      sku: product.sku,
      primaryBarcode: product.primaryBarcode,
      additionalBarcodesText: product.additionalBarcodes.join(', '),
      description: product.description ?? '',
      categoryId: product.categoryId,
      unitId: product.unitId,
      costPrice: product.costPrice,
      sellingPrice: product.sellingPrice,
      taxRatePercent: product.taxRatePercent,
      stockQuantity: product.stockQuantity,
      reorderLevel: product.reorderLevel,
      batchNumber: product.batchNumber ?? '',
      expiryDate: product.expiryDateUtc ? product.expiryDateUtc.slice(0, 10) : '',
      isActive: product.isActive,
    });
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.modalError.set('Please fill in all required fields (*).');
      return;
    }

    const raw = this.form.getRawValue();
    const additionalBarcodes = raw.additionalBarcodesText
      .split(',')
      .map((s) => s.trim())
      .filter((s) => s.length > 0);

    const payload = {
      name: raw.name,
      sku: raw.sku,
      primaryBarcode: raw.primaryBarcode,
      description: raw.description || null,
      categoryId: raw.categoryId,
      unitId: raw.unitId,
      costPrice: Number(raw.costPrice),
      sellingPrice: Number(raw.sellingPrice),
      taxRatePercent: Number(raw.taxRatePercent),
      stockQuantity: Number(raw.stockQuantity),
      reorderLevel: Number(raw.reorderLevel),
      batchNumber: raw.batchNumber || null,
      expiryDateUtc: raw.expiryDate ? new Date(raw.expiryDate).toISOString() : null,
      isActive: raw.isActive,
      additionalBarcodes,
    };

    this.isSaving.set(true);
    this.modalError.set(null);

    const id = this.editingId();
    const req$ = id
      ? this.catalogService.updateProduct(id, payload)
      : this.catalogService.createProduct(payload);

    req$.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.showModal.set(false);
        this.loadProducts();
      },
      error: (err) => {
        this.isSaving.set(false);
        this.modalError.set(err?.error?.message ?? 'Failed to save product.');
      },
    });
  }

  deleteProduct(product: ProductDto): void {
    if (!confirm(`Delete "${product.name}"?`)) return;

    this.catalogService.deleteProduct(product.id).subscribe({
      next: () => this.loadProducts(),
      error: (err) =>
        this.errorMessage.set(err?.error?.message ?? 'Failed to delete product.'),
    });
  }
}
