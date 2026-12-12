import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SalesReturnDto } from '../../core/models/part6.models';
import { SalesInvoiceDto } from '../../core/models/pos.models';
import { Part6Service } from '../../core/services/part6.service';
import { PosService } from '../../core/services/pos.service';

@Component({
  selector: 'app-returns',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="page-header">
      <div>
        <h2>Sales &amp; Returns</h2>
        <p>View recent sales invoices and process customer returns back into stock</p>
      </div>
    </div>

    <div class="tabs">
      <button type="button" [class.active]="tab() === 'invoices'" (click)="tab.set('invoices')">
        Recent Invoices ({{ invoices().length }})
      </button>
      <button type="button" [class.active]="tab() === 'returns'" (click)="tab.set('returns')">
        Return History ({{ returns().length }})
      </button>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }
    @if (successMessage()) {
      <div class="alert-success">{{ successMessage() }}</div>
    }

    @if (tab() === 'invoices') {
      <div class="card">
        <table>
          <thead>
            <tr>
              <th>Invoice #</th>
              <th>Date</th>
              <th>Customer</th>
              <th>Cashier</th>
              <th class="num">Total</th>
              <th class="num">Paid</th>
              <th class="actions">Action</th>
            </tr>
          </thead>
          <tbody>
            @for (inv of invoices(); track inv.id) {
              <tr>
                <td><strong class="mono">{{ inv.invoiceNumber }}</strong></td>
                <td>{{ inv.soldAtUtc | date: 'short' }}</td>
                <td>{{ inv.customerName || 'Walk-in' }}</td>
                <td>{{ inv.cashierName }}</td>
                <td class="num"><strong>{{ inv.totalAmount | number: '1.2-2' }}</strong></td>
                <td class="num">{{ inv.paidAmount | number: '1.2-2' }}</td>
                <td class="actions">
                  <button type="button" class="btn-link" (click)="openReturn(inv)">Return Items</button>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="7" class="empty">No sales invoices yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    } @else {
      <div class="card">
        <table>
          <thead>
            <tr>
              <th>Return #</th>
              <th>Invoice #</th>
              <th>Date</th>
              <th>Reason</th>
              <th class="num">Refund</th>
              <th>By</th>
            </tr>
          </thead>
          <tbody>
            @for (r of returns(); track r.id) {
              <tr>
                <td><strong class="mono">{{ r.returnNumber }}</strong></td>
                <td class="mono">{{ r.invoiceNumber }}</td>
                <td>{{ r.returnedAtUtc | date: 'short' }}</td>
                <td>{{ r.reason }}</td>
                <td class="num"><strong>{{ r.totalRefundAmount | number: '1.2-2' }}</strong></td>
                <td>{{ r.processedByName }}</td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="empty">No returns processed yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    }

    @if (selectedInvoice(); as inv) {
      <div class="modal-backdrop">
        <div class="modal">
          <div class="modal-header">
            <h3>Return Items &mdash; {{ inv.invoiceNumber }}</h3>
            <button type="button" class="close-btn" (click)="selectedInvoice.set(null)">&times;</button>
          </div>

          <div class="field">
            <label>Return Reason *</label>
            <input type="text" [(ngModel)]="returnReason" placeholder="e.g. Defective / Wrong size" />
          </div>

          <table class="return-items">
            <thead>
              <tr>
                <th>Product</th>
                <th class="num">Sold</th>
                <th class="num">Return Qty</th>
              </tr>
            </thead>
            <tbody>
              @for (item of returnRows(); track item.productId) {
                <tr>
                  <td>{{ item.productName }}</td>
                  <td class="num">{{ item.maxQty }}</td>
                  <td class="num">
                    <input
                      type="number"
                      min="0"
                      [max]="item.maxQty"
                      step="1"
                      [(ngModel)]="item.qty"
                      class="qty-input"
                    />
                  </td>
                </tr>
              }
            </tbody>
          </table>

          <div class="modal-footer">
            <button type="button" class="btn-secondary" (click)="selectedInvoice.set(null)">Cancel</button>
            <button type="button" class="btn-primary" [disabled]="isSaving()" (click)="submitReturn()">
              {{ isSaving() ? 'Processing...' : 'Confirm Return' }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .page-header { margin-bottom: 1rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .tabs { display: flex; gap: 0.5rem; margin-bottom: 1rem; button { border: 1px solid #cbd5e1; background: #fff; padding: 0.5rem 1rem; border-radius: 8px; font-weight: 600; color: #475569; cursor: pointer; &.active { background: #0f172a; color: #fff; border-color: #0f172a; } } }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.7rem 0.9rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { background: #f8fafc; color: #475569; font-size: 0.8rem; text-transform: uppercase; } .num { text-align: right; } .actions { text-align: right; } .empty { text-align: center; color: #64748b; padding: 2rem; } }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
    .btn-link { border: 0; background: transparent; color: #2563eb; font-weight: 600; cursor: pointer; }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.55rem 1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.55rem 0.9rem; border-radius: 8px; cursor: pointer; }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
    .alert-success { background: #ecfdf5; color: #065f46; border: 1px solid #a7f3d0; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
    .modal-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); display: grid; place-items: center; padding: 1rem; z-index: 50; }
    .modal { width: 100%; max-width: 520px; background: #fff; border-radius: 14px; padding: 1.5rem; }
    .modal-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; h3 { margin: 0; } .close-btn { border: 0; background: transparent; font-size: 1.4rem; cursor: pointer; } }
    .field { margin-bottom: 1rem; label { display: block; font-size: 0.82rem; font-weight: 600; margin-bottom: 0.3rem; } input { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; } }
    .qty-input { width: 80px; text-align: right; padding: 0.35rem 0.5rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .modal-footer { display: flex; justify-content: flex-end; gap: 0.6rem; margin-top: 1rem; }
  `],
})
export class ReturnsComponent implements OnInit {
  private readonly posService = inject(PosService);
  private readonly part6Service = inject(Part6Service);

  readonly tab = signal<'invoices' | 'returns'>('invoices');
  readonly invoices = signal<SalesInvoiceDto[]>([]);
  readonly returns = signal<SalesReturnDto[]>([]);
  readonly selectedInvoice = signal<SalesInvoiceDto | null>(null);
  readonly returnRows = signal<{ productId: string; productName: string; maxQty: number; qty: number }[]>([]);
  returnReason = '';
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
    this.posService.getRecentInvoices().subscribe({ next: (list) => this.invoices.set(list) });
    this.part6Service.getReturns().subscribe({ next: (list) => this.returns.set(list) });
  }

  openReturn(inv: SalesInvoiceDto): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.selectedInvoice.set(inv);
    this.returnReason = '';
    this.returnRows.set(
      inv.items.map((i) => ({
        productId: i.productId,
        productName: i.productName,
        maxQty: i.quantity,
        qty: 0,
      }))
    );
  }

  submitReturn(): void {
    const inv = this.selectedInvoice();
    if (!inv) return;

    const itemsToReturn = this.returnRows().filter((r) => r.qty > 0);
    if (itemsToReturn.length === 0 || !this.returnReason.trim()) {
      this.errorMessage.set('Enter a return reason and at least one return quantity.');
      return;
    }

    this.isSaving.set(true);
    this.part6Service
      .createReturn({
        salesInvoiceId: inv.id,
        reason: this.returnReason,
        items: itemsToReturn.map((r) => ({ productId: r.productId, quantity: Number(r.qty) })),
      })
      .subscribe({
        next: (ret) => {
          this.isSaving.set(false);
          this.selectedInvoice.set(null);
          this.successMessage.set(
            `Return ${ret.returnNumber} processed (${ret.totalRefundAmount.toFixed(2)} refunded, stock restored).`
          );
          this.loadAll();
        },
        error: (err) => {
          this.isSaving.set(false);
          this.errorMessage.set(err?.error?.message ?? 'Return failed.');
        },
      });
  }
}
