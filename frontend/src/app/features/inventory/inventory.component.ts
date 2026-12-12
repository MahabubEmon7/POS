import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ProductDto } from '../../core/models/catalog.models';
import {
  LowStockProductDto,
  StockLedgerDto,
} from '../../core/models/inventory.models';
import { CatalogService } from '../../core/services/catalog.service';
import { InventoryService } from '../../core/services/inventory.service';

@Component({
  selector: 'app-inventory',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="page-header">
      <div>
        <h2>Inventory &amp; Stock Ledger</h2>
        <p>Audit every stock movement, monitor low stock, and record adjustments</p>
      </div>
      <button type="button" class="btn-primary" (click)="openAdjust()">+ Stock Adjustment</button>
    </div>

    <div class="tabs">
      <button type="button" [class.active]="tab() === 'stock'" (click)="tab.set('stock')">
        Current Stock ({{ products().length }})
      </button>
      <button type="button" [class.active]="tab() === 'ledger'" (click)="tab.set('ledger')">
        Stock Ledger ({{ ledger().length }})
      </button>
      <button type="button" [class.active]="tab() === 'low'" (click)="tab.set('low')">
        Low Stock Alerts ({{ lowStock().length }})
      </button>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }

    @if (tab() === 'stock') {
      <div class="card">
        <table>
          <thead>
            <tr>
              <th>Product</th>
              <th>Category</th>
              <th>Barcode</th>
              <th class="num">In Stock</th>
              <th class="num">Reorder Level</th>
            </tr>
          </thead>
          <tbody>
            @for (p of products(); track p.id) {
              <tr>
                <td>
                  <strong>{{ p.name }}</strong>
                  <div class="sub mono">{{ p.sku }}</div>
                </td>
                <td>{{ p.categoryName }}</td>
                <td class="mono">{{ p.primaryBarcode }}</td>
                <td class="num">
                  <span [class.low-pill]="p.stockQuantity <= p.reorderLevel">
                    <strong>{{ p.stockQuantity }} {{ p.unitShortName }}</strong>
                  </span>
                </td>
                <td class="num">{{ p.reorderLevel }} {{ p.unitShortName }}</td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">No products found.</td></tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (tab() === 'ledger') {
      <div class="toolbar">
        <select [(ngModel)]="filterProductId" (change)="loadLedger()">
          <option value="">All Products</option>
          @for (p of products(); track p.id) {
            <option [value]="p.id">{{ p.name }} ({{ p.sku }})</option>
          }
        </select>
      </div>

      <div class="card">
        <table>
          <thead>
            <tr>
              <th>Date</th>
              <th>Product</th>
              <th>Movement</th>
              <th>Reference</th>
              <th class="num">Change</th>
              <th class="num">Balance After</th>
              <th>By</th>
            </tr>
          </thead>
          <tbody>
            @for (row of ledger(); track row.id) {
              <tr>
                <td>{{ row.createdAtUtc | date: 'short' }}</td>
                <td>
                  <strong>{{ row.productName }}</strong>
                  <div class="sub mono">{{ row.sku }}</div>
                </td>
                <td>{{ row.movementType }}</td>
                <td>
                  <div>{{ row.referenceType }}</div>
                  @if (row.referenceNumber) {
                    <div class="sub mono">{{ row.referenceNumber }}</div>
                  }
                </td>
                <td class="num">
                  <span [class.pos]="row.quantityChange > 0" [class.neg]="row.quantityChange < 0">
                    {{ row.quantityChange > 0 ? '+' : '' }}{{ row.quantityChange | number: '1.0-3' }}
                  </span>
                </td>
                <td class="num"><strong>{{ row.balanceAfter | number: '1.0-3' }}</strong></td>
                <td>{{ row.createdByName }}</td>
              </tr>
            } @empty {
              <tr><td colspan="7" class="empty">No stock movements recorded yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    } @else {
      <div class="card">
        <table>
          <thead>
            <tr>
              <th>Product</th>
              <th>Category</th>
              <th>Barcode</th>
              <th class="num">Current Stock</th>
              <th class="num">Reorder Level</th>
            </tr>
          </thead>
          <tbody>
            @for (item of lowStock(); track item.id) {
              <tr>
                <td>
                  <strong>{{ item.name }}</strong>
                  <div class="sub mono">{{ item.sku }}</div>
                </td>
                <td>{{ item.categoryName }}</td>
                <td class="mono">{{ item.primaryBarcode }}</td>
                <td class="num">
                  <span class="low-pill">{{ item.stockQuantity }} {{ item.unitShortName }}</span>
                </td>
                <td class="num">{{ item.reorderLevel }} {{ item.unitShortName }}</td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">All products are above reorder level.</td></tr>
            }
          </tbody>
        </table>
      </div>
    }

    @if (showModal()) {
      <div class="modal-backdrop" (click)="showModal.set(false)">
        <div class="modal" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h3>Stock Adjustment</h3>
            <button type="button" class="close-btn" (click)="showModal.set(false)">&times;</button>
          </div>

          @if (modalError()) {
            <div class="alert-error">{{ modalError() }}</div>
          }

          <div class="field">
            <label>Product *</label>
            <select [(ngModel)]="adjProductId">
              <option value="">-- Select Product --</option>
              @for (p of products(); track p.id) {
                <option [value]="p.id">{{ p.name }} (Stock: {{ p.stockQuantity }})</option>
              }
            </select>
          </div>

          <div class="grid-2">
            <div class="field">
              <label>Adjustment Type</label>
              <select [(ngModel)]="adjIsIncrease">
                <option [ngValue]="false">Decrease (Damage / Expired / Loss)</option>
                <option [ngValue]="true">Increase (Found / Count Correction)</option>
              </select>
            </div>
            <div class="field">
              <label>Quantity *</label>
              <input type="number" min="0.001" step="1" [(ngModel)]="adjQuantity" />
            </div>
          </div>

          <div class="field">
            <label>Reason *</label>
            <select [(ngModel)]="adjReason">
              <option value="Damaged">Damaged</option>
              <option value="Expired">Expired</option>
              <option value="StockCount">Physical Stock Count</option>
              <option value="Lost">Lost / Shrinkage</option>
            </select>
          </div>

          <div class="field">
            <label>Notes</label>
            <input type="text" [(ngModel)]="adjNotes" placeholder="Optional details" />
          </div>

          <div class="modal-footer">
            <button type="button" class="btn-secondary" (click)="showModal.set(false)">Cancel</button>
            <button type="button" class="btn-primary" [disabled]="isSaving()" (click)="submitAdjust()">
              {{ isSaving() ? 'Saving...' : 'Apply Adjustment' }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .tabs { display: flex; gap: 0.5rem; margin-bottom: 1rem; button { border: 1px solid #cbd5e1; background: #fff; padding: 0.5rem 1rem; border-radius: 8px; font-weight: 600; color: #475569; cursor: pointer; &.active { background: #0f172a; color: #fff; border-color: #0f172a; } } }
    .toolbar { margin-bottom: 1rem; select { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; min-width: 260px; background: #fff; } }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.7rem 0.9rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { background: #f8fafc; color: #475569; font-size: 0.8rem; text-transform: uppercase; } .num { text-align: right; } .empty { text-align: center; color: #64748b; padding: 2rem; } }
    .sub { font-size: 0.78rem; color: #64748b; }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
    .pos { color: #15803d; font-weight: 700; }
    .neg { color: #b91c1c; font-weight: 700; }
    .low-pill { background: #fef2f2; color: #b91c1c; padding: 0.2rem 0.55rem; border-radius: 999px; font-weight: 600; font-size: 0.8rem; }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.55rem 1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.55rem 0.9rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
    .modal-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); display: grid; place-items: center; padding: 1rem; z-index: 50; }
    .modal { width: 100%; max-width: 500px; background: #fff; border-radius: 14px; padding: 1.5rem; }
    .modal-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; h3 { margin: 0; } .close-btn { border: 0; background: transparent; font-size: 1.4rem; cursor: pointer; } }
    .grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; }
    .field { margin-bottom: 0.85rem; label { display: block; font-size: 0.82rem; font-weight: 600; margin-bottom: 0.3rem; color: #334155; } input, select { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; } }
    .modal-footer { display: flex; justify-content: flex-end; gap: 0.65rem; margin-top: 1rem; }
  `],
})
export class InventoryComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly catalogService = inject(CatalogService);

  readonly tab = signal<'stock' | 'ledger' | 'low'>('stock');
  readonly ledger = signal<StockLedgerDto[]>([]);
  readonly lowStock = signal<LowStockProductDto[]>([]);
  readonly products = signal<ProductDto[]>([]);
  readonly errorMessage = signal<string | null>(null);

  filterProductId = '';

  readonly showModal = signal(false);
  readonly isSaving = signal(false);
  readonly modalError = signal<string | null>(null);

  adjProductId = '';
  adjIsIncrease = false;
  adjQuantity = 1;
  adjReason = 'Damaged';
  adjNotes = '';

  ngOnInit(): void {
    this.catalogService.searchProducts().subscribe({ next: (p) => this.products.set(p) });
    this.loadLedger();
    this.loadLowStock();
  }

  loadLedger(): void {
    this.inventoryService.getStockLedger(this.filterProductId || undefined).subscribe({
      next: (list) => this.ledger.set(list),
    });
  }

  loadLowStock(): void {
    this.inventoryService.getLowStock().subscribe({
      next: (list) => this.lowStock.set(list),
    });
  }

  openAdjust(): void {
    this.modalError.set(null);
    this.adjProductId = this.products()[0]?.id ?? '';
    this.adjIsIncrease = false;
    this.adjQuantity = 1;
    this.adjReason = 'Damaged';
    this.adjNotes = '';
    this.showModal.set(true);
  }

  submitAdjust(): void {
    if (!this.adjProductId || this.adjQuantity <= 0) {
      this.modalError.set('Select a product and enter a valid quantity.');
      return;
    }

    this.isSaving.set(true);
    this.modalError.set(null);

    this.inventoryService
      .adjustStock({
        productId: this.adjProductId,
        isIncrease: this.adjIsIncrease,
        quantity: Number(this.adjQuantity),
        reason: this.adjReason,
        notes: this.adjNotes || null,
      })
      .subscribe({
        next: () => {
          this.isSaving.set(false);
          this.showModal.set(false);
          this.loadLedger();
          this.loadLowStock();
          this.catalogService.searchProducts().subscribe({ next: (p) => this.products.set(p) });
        },
        error: (err) => {
          this.isSaving.set(false);
          this.modalError.set(err?.error?.message ?? 'Adjustment failed.');
        },
      });
  }
}
