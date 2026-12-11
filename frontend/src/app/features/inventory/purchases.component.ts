import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ProductDto } from '../../core/models/catalog.models';
import { PurchaseDto, SupplierDto } from '../../core/models/inventory.models';
import { CatalogService } from '../../core/services/catalog.service';
import { InventoryService } from '../../core/services/inventory.service';

interface GrnRow {
  productId: string;
  quantity: number;
  unitCost: number;
}

@Component({
  selector: 'app-purchases',
  imports: [FormsModule, DecimalPipe, DatePipe],
  template: `
    <div class="page-header">
      <div>
        <h2>Purchases (GRN)</h2>
        <p>Receive stock from suppliers and automatically update inventory &amp; ledger</p>
      </div>
      <button type="button" class="btn-primary" (click)="toggleForm()">
        {{ showForm() ? 'Close Form' : '+ Receive Stock (GRN)' }}
      </button>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }
    @if (successMessage()) {
      <div class="alert-success">{{ successMessage() }}</div>
    }

    @if (showForm()) {
      <div class="card grn-card">
        <h3>New Goods Received Note (GRN)</h3>

        <div class="grn-meta">
          <div class="field">
            <label>Supplier *</label>
            <select [(ngModel)]="supplierId">
              <option value="">-- Select Supplier --</option>
              @for (s of suppliers(); track s.id) {
                <option [value]="s.id">{{ s.name }}</option>
              }
            </select>
          </div>
          <div class="field">
            <label>Discount</label>
            <input type="number" min="0" step="0.01" [(ngModel)]="discountAmount" />
          </div>
          <div class="field">
            <label>Paid Amount</label>
            <input type="number" min="0" step="0.01" [(ngModel)]="paidAmount" />
          </div>
          <div class="field">
            <label>Notes</label>
            <input type="text" [(ngModel)]="notes" placeholder="Optional invoice ref" />
          </div>
        </div>

        <table class="items-table">
          <thead>
            <tr>
              <th>Product *</th>
              <th class="num">Qty *</th>
              <th class="num">Unit Cost *</th>
              <th class="num">Line Total</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track $index) {
              <tr>
                <td>
                  <select [(ngModel)]="row.productId" (change)="onProductSelect(row)">
                    <option value="">-- Select Product --</option>
                    @for (p of products(); track p.id) {
                      <option [value]="p.id">{{ p.name }} ({{ p.sku }})</option>
                    }
                  </select>
                </td>
                <td class="num">
                  <input type="number" min="0.001" step="1" [(ngModel)]="row.quantity" />
                </td>
                <td class="num">
                  <input type="number" min="0" step="0.01" [(ngModel)]="row.unitCost" />
                </td>
                <td class="num">
                  <strong>{{ row.quantity * row.unitCost | number: '1.2-2' }}</strong>
                </td>
                <td class="actions">
                  <button type="button" class="btn-link danger" (click)="removeRow($index)">
                    Remove
                  </button>
                </td>
              </tr>
            }
          </tbody>
        </table>

        <div class="grn-footer">
          <button type="button" class="btn-secondary" (click)="addRow()">+ Add Item Row</button>
          <div class="totals">
            <span>SubTotal: <strong>{{ subTotal() | number: '1.2-2' }}</strong></span>
            <span>Total: <strong>{{ totalAmount() | number: '1.2-2' }}</strong></span>
            <button type="button" class="btn-primary" [disabled]="isSaving()" (click)="submitGrn()">
              {{ isSaving() ? 'Saving...' : 'Complete GRN' }}
            </button>
          </div>
        </div>
      </div>
    }

    <div class="card">
      <h3>Recent Purchases</h3>
      <table>
        <thead>
          <tr>
            <th>GRN #</th>
            <th>Date</th>
            <th>Supplier</th>
            <th>Items</th>
            <th class="num">Total</th>
            <th class="num">Paid</th>
            <th>Received By</th>
          </tr>
        </thead>
        <tbody>
          @for (p of purchases(); track p.id) {
            <tr>
              <td><strong class="mono">{{ p.purchaseNumber }}</strong></td>
              <td>{{ p.purchaseDateUtc | date: 'short' }}</td>
              <td>{{ p.supplierName }}</td>
              <td>{{ p.items.length }} item(s)</td>
              <td class="num"><strong>{{ p.totalAmount | number: '1.2-2' }}</strong></td>
              <td class="num">{{ p.paidAmount | number: '1.2-2' }}</td>
              <td>{{ p.receivedByName }}</td>
            </tr>
          } @empty {
            <tr><td colspan="7" class="empty">No purchases recorded yet.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.25rem; margin-bottom: 1.25rem; h3 { margin: 0 0 1rem; font-size: 1rem; color: #0f172a; } }
    .grn-meta { display: grid; grid-template-columns: repeat(4, 1fr); gap: 0.75rem; margin-bottom: 1rem; }
    .field { label { display: block; font-size: 0.8rem; font-weight: 600; color: #334155; margin-bottom: 0.25rem; } input, select { width: 100%; box-sizing: border-box; padding: 0.5rem 0.65rem; border: 1px solid #cbd5e1; border-radius: 8px; } }
    .items-table input, .items-table select { padding: 0.45rem 0.6rem; border: 1px solid #cbd5e1; border-radius: 6px; width: 100%; box-sizing: border-box; }
    .grn-footer { display: flex; justify-content: space-between; align-items: center; margin-top: 1rem; padding-top: 1rem; border-top: 1px solid #e2e8f0; .totals { display: flex; align-items: center; gap: 1.25rem; } }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.65rem 0.75rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { color: #475569; font-size: 0.8rem; text-transform: uppercase; } .num { text-align: right; } .actions { text-align: right; } .empty { text-align: center; color: #64748b; padding: 1.5rem; } }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.55rem 1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.5rem 0.9rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-link.danger { border: 0; background: transparent; color: #dc2626; font-weight: 600; cursor: pointer; }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
    .alert-success { background: #ecfdf5; color: #065f46; border: 1px solid #a7f3d0; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
  `],
})
export class PurchasesComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly catalogService = inject(CatalogService);

  readonly suppliers = signal<SupplierDto[]>([]);
  readonly products = signal<ProductDto[]>([]);
  readonly purchases = signal<PurchaseDto[]>([]);
  readonly showForm = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  supplierId = '';
  discountAmount = 0;
  paidAmount = 0;
  notes = '';
  readonly rows = signal<GrnRow[]>([{ productId: '', quantity: 1, unitCost: 0 }]);

  readonly subTotal = computed(() =>
    this.rows().reduce((sum, r) => sum + Number(r.quantity || 0) * Number(r.unitCost || 0), 0)
  );
  readonly totalAmount = computed(() => Math.max(0, this.subTotal() - Number(this.discountAmount || 0)));

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
    this.inventoryService.getSuppliers(true).subscribe({ next: (s) => this.suppliers.set(s) });
    this.catalogService.searchProducts().subscribe({ next: (p) => this.products.set(p) });
    this.inventoryService.getPurchases().subscribe({ next: (list) => this.purchases.set(list) });
  }

  toggleForm(): void {
    this.showForm.set(!this.showForm());
    this.errorMessage.set(null);
    this.successMessage.set(null);
  }

  addRow(): void {
    this.rows.update((r) => [...r, { productId: '', quantity: 1, unitCost: 0 }]);
  }

  removeRow(index: number): void {
    if (this.rows().length === 1) return;
    this.rows.update((r) => r.filter((_, i) => i !== index));
  }

  onProductSelect(row: GrnRow): void {
    const prod = this.products().find((p) => p.id === row.productId);
    if (prod) {
      row.unitCost = prod.costPrice;
    }
  }

  submitGrn(): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);

    if (!this.supplierId) {
      this.errorMessage.set('Please select a supplier.');
      return;
    }

    const validItems = this.rows().filter((r) => r.productId && r.quantity > 0);
    if (validItems.length === 0) {
      this.errorMessage.set('Please add at least one valid product row.');
      return;
    }

    this.isSaving.set(true);
    this.inventoryService
      .createPurchase({
        supplierId: this.supplierId,
        discountAmount: Number(this.discountAmount || 0),
        paidAmount: Number(this.paidAmount || 0),
        notes: this.notes || null,
        items: validItems.map((r) => ({
          productId: r.productId,
          quantity: Number(r.quantity),
          unitCost: Number(r.unitCost),
        })),
      })
      .subscribe({
        next: (created) => {
          this.isSaving.set(false);
          this.showForm.set(false);
          this.successMessage.set(`GRN ${created.purchaseNumber} saved and stock updated!`);
          this.rows.set([{ productId: '', quantity: 1, unitCost: 0 }]);
          this.discountAmount = 0;
          this.paidAmount = 0;
          this.notes = '';
          this.loadAll();
        },
        error: (err) => {
          this.isSaving.set(false);
          this.errorMessage.set(err?.error?.message ?? 'Failed to save purchase.');
        },
      });
  }
}
