import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { CustomerDto, CustomerHistoryDto } from '../../core/models/part6.models';
import { Part6Service } from '../../core/services/part6.service';

@Component({
  selector: 'app-customers',
  imports: [ReactiveFormsModule, FormsModule, DecimalPipe, DatePipe],
  template: `
    <div class="page-header">
      <div>
        <h2>Customers, Loyalty &amp; History</h2>
        <p>Search customers by phone or name, view 360&deg; purchase history, and collect due</p>
      </div>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }

    <div class="split-layout">
      <div class="card">
        <h3>{{ editingId() ? 'Edit Customer' : 'Add Customer' }}</h3>
        <form [formGroup]="form" (ngSubmit)="save()">
          <div class="field">
            <label>Name *</label>
            <input type="text" formControlName="name" placeholder="Customer name" />
          </div>
          <div class="field">
            <label>Phone</label>
            <input type="text" formControlName="phone" placeholder="017..." />
          </div>
          <div class="field">
            <label>Email</label>
            <input type="email" formControlName="email" placeholder="Optional" />
          </div>
          <div class="field">
            <label>Address</label>
            <input type="text" formControlName="address" placeholder="Address" />
          </div>
          <div class="field">
            <label>Credit Limit (0 = Unlimited)</label>
            <input type="number" min="0" step="0.01" formControlName="creditLimit" />
          </div>
          <div class="field check">
            <label><input type="checkbox" formControlName="isActive" /> Active</label>
          </div>
          <div class="form-actions">
            <button type="submit" class="btn-primary" [disabled]="isSaving()">
              {{ editingId() ? 'Update' : 'Create' }}
            </button>
            @if (editingId()) {
              <button type="button" class="btn-secondary" (click)="cancelEdit()">Cancel</button>
            }
          </div>
        </form>
      </div>

      <div class="card">
        <div class="search-wrap">
          <input
            type="text"
            [ngModel]="searchTerm()"
            (ngModelChange)="searchTerm.set($event)"
            placeholder="Search by phone number or name..."
          />
        </div>

        <table>
          <thead>
            <tr>
              <th>Customer</th>
              <th>Phone</th>
              <th class="num">Points</th>
              <th class="num">Current Due</th>
              <th class="actions">Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (c of filteredCustomers(); track c.id) {
              <tr>
                <td>
                  <strong>{{ c.name }}</strong>
                  @if (c.address) {
                    <div class="sub">{{ c.address }}</div>
                  }
                </td>
                <td class="mono">{{ c.phone || '—' }}</td>
                <td class="num">{{ c.loyaltyPoints }}</td>
                <td class="num">
                  <span [class.due-badge]="c.currentDue > 0">
                    {{ c.currentDue | number: '1.2-2' }}
                  </span>
                </td>
                <td class="actions">
                  <button type="button" class="btn-link" (click)="openHistory(c)">History</button>
                  @if (c.currentDue > 0) {
                    <button type="button" class="btn-link" (click)="openCollect(c)">Collect</button>
                  }
                  <button type="button" class="btn-link" (click)="edit(c)">Edit</button>
                  <button type="button" class="btn-link danger" (click)="remove(c)">Delete</button>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">No customers found.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>

    <!-- Customer 360 History Modal -->
    @if (historyData(); as h) {
      <div class="modal-backdrop">
        <div class="modal modal-wide">
          <div class="modal-header">
            <div style="display: flex; align-items: center; gap: 0.6rem;">
              <h3>{{ h.customer.name }}</h3>
              @if (h.isVip) {
                <span class="vip-badge">VIP</span>
              }
            </div>
            <button type="button" class="close-btn" (click)="historyData.set(null)">&times;</button>
          </div>
          <p class="due-info">Phone: <strong class="mono">{{ h.customer.phone || 'N/A' }}</strong></p>

          <div class="stats-grid">
            <div class="stat"><span>Visits</span><strong>{{ h.totalVisits }}</strong></div>
            <div class="stat"><span>Total Spent</span><strong>{{ h.totalSpent | number: '1.2-2' }}</strong></div>
            <div class="stat"><span>Loyalty Pts</span><strong>{{ h.customer.loyaltyPoints }}</strong></div>
            <div class="stat"><span>Current Due</span><strong>{{ h.customer.currentDue | number: '1.2-2' }}</strong></div>
          </div>

          <table>
            <thead>
              <tr>
                <th>Invoice #</th>
                <th>Date</th>
                <th class="num">Items</th>
                <th class="num">Total</th>
                <th class="num">Paid</th>
                <th class="num">Due</th>
              </tr>
            </thead>
            <tbody>
              @for (inv of h.invoices; track inv.invoiceId) {
                <tr>
                  <td class="mono"><strong>{{ inv.invoiceNumber }}</strong></td>
                  <td>{{ inv.soldAtUtc | date: 'short' }}</td>
                  <td class="num">{{ inv.itemCount }}</td>
                  <td class="num"><strong>{{ inv.totalAmount | number: '1.2-2' }}</strong></td>
                  <td class="num">{{ inv.paidAmount | number: '1.2-2' }}</td>
                  <td class="num">{{ inv.dueAmount | number: '1.2-2' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="empty">No purchase history yet.</td></tr>
              }
            </tbody>
          </table>

          <div class="modal-footer">
            <button type="button" class="btn-secondary" (click)="historyData.set(null)">Close</button>
          </div>
        </div>
      </div>
    }

    @if (collectingCustomer(); as cust) {
      <div class="modal-backdrop">
        <div class="modal">
          <div class="modal-header">
            <h3>Collect Due &mdash; {{ cust.name }}</h3>
            <button type="button" class="close-btn" (click)="collectingCustomer.set(null)">&times;</button>
          </div>
          <p class="due-info">Current Due: <strong>{{ cust.currentDue | number: '1.2-2' }}</strong></p>

          <div class="field">
            <label>Amount *</label>
            <input type="number" min="0.01" [max]="cust.currentDue" step="0.01" [(ngModel)]="collectAmount" />
          </div>
          <div class="field">
            <label>Method</label>
            <select [(ngModel)]="collectMethod">
              <option value="Cash">Cash</option>
              <option value="Bkash">bKash</option>
              <option value="Nagad">Nagad</option>
              <option value="Card">Card</option>
            </select>
          </div>
          <div class="field">
            <label>Reference / Notes</label>
            <input type="text" [(ngModel)]="collectNotes" placeholder="Optional" />
          </div>

          <div class="modal-footer">
            <button type="button" class="btn-secondary" (click)="collectingCustomer.set(null)">Cancel</button>
            <button type="button" class="btn-primary" (click)="submitCollect()">Confirm Payment</button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .page-header { margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .split-layout { display: grid; grid-template-columns: 330px 1fr; gap: 1.25rem; align-items: start; }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.25rem; h3 { margin: 0 0 1rem; font-size: 1rem; } }
    .search-wrap { margin-bottom: 0.9rem; input { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; } }
    .field { margin-bottom: 0.85rem; label { display: block; font-size: 0.82rem; font-weight: 600; margin-bottom: 0.3rem; color: #334155; } input, select { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; } &.check label { display: flex; align-items: center; gap: 0.45rem; } &.check input { width: auto; } }
    .form-actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.55rem 1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.55rem 0.9rem; border-radius: 8px; cursor: pointer; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.65rem 0.75rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { color: #475569; font-size: 0.8rem; text-transform: uppercase; } .num { text-align: right; } .actions { text-align: right; white-space: nowrap; } .empty { text-align: center; color: #64748b; padding: 1.5rem; } }
    .sub { font-size: 0.78rem; color: #64748b; }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
    .due-badge { background: #fef2f2; color: #b91c1c; padding: 0.2rem 0.55rem; border-radius: 999px; font-weight: 700; font-size: 0.82rem; }
    .vip-badge { background: linear-gradient(135deg, #f59e0b, #d97706); color: #fff; font-size: 0.72rem; font-weight: 800; padding: 0.15rem 0.55rem; border-radius: 999px; }
    .btn-link { border: 0; background: transparent; color: #2563eb; font-weight: 600; cursor: pointer; margin-left: 0.5rem; &.danger { color: #dc2626; } }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
    .modal-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); display: grid; place-items: center; padding: 1rem; z-index: 50; }
    .modal { width: 100%; max-width: 420px; background: #fff; border-radius: 14px; padding: 1.5rem; max-height: 90vh; overflow-y: auto; &.modal-wide { max-width: 680px; } }
    .modal-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.75rem; h3 { margin: 0; } .close-btn { border: 0; background: transparent; font-size: 1.4rem; cursor: pointer; } }
    .due-info { margin: 0 0 1rem; color: #334155; }
    .stats-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 0.65rem; margin-bottom: 1rem; .stat { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 0.65rem; span { display: block; font-size: 0.75rem; color: #64748b; } strong { font-size: 1.05rem; color: #0f172a; } } }
    .modal-footer { display: flex; justify-content: flex-end; gap: 0.6rem; margin-top: 1rem; }
  `],
})
export class CustomersComponent implements OnInit {
  private readonly part6Service = inject(Part6Service);
  private readonly fb = inject(FormBuilder);

  readonly customers = signal<CustomerDto[]>([]);
  readonly searchTerm = signal('');
  readonly filteredCustomers = computed(() => {
    const q = this.searchTerm().trim().toLowerCase();
    const list = this.customers();
    if (!q) return list;
    return list.filter(
      (c) =>
        c.name.toLowerCase().includes(q) ||
        (c.phone && c.phone.toLowerCase().includes(q))
    );
  });

  readonly editingId = signal<string | null>(null);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly historyData = signal<CustomerHistoryDto | null>(null);

  readonly collectingCustomer = signal<CustomerDto | null>(null);
  collectAmount = 0;
  collectMethod = 'Cash';
  collectNotes = '';

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    phone: [''],
    email: [''],
    address: [''],
    creditLimit: [0, [Validators.min(0)]],
    isActive: [true],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.part6Service.getCustomers().subscribe({
      next: (list) => this.customers.set(list),
    });
  }

  openHistory(c: CustomerDto): void {
    this.part6Service.getCustomerHistory(c.id).subscribe({
      next: (data) => this.historyData.set(data),
      error: () => this.errorMessage.set('Failed to load customer history.'),
    });
  }

  edit(c: CustomerDto): void {
    this.editingId.set(c.id);
    this.form.patchValue({
      name: c.name,
      phone: c.phone ?? '',
      email: c.email ?? '',
      address: c.address ?? '',
      creditLimit: c.creditLimit,
      isActive: c.isActive,
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);
    this.form.reset({
      name: '',
      phone: '',
      email: '',
      address: '',
      creditLimit: 0,
      isActive: true,
    });
  }

  save(): void {
    if (this.form.invalid) return;
    this.isSaving.set(true);
    this.errorMessage.set(null);

    const val = this.form.getRawValue();
    const id = this.editingId();
    const req$ = id
      ? this.part6Service.updateCustomer(id, val)
      : this.part6Service.createCustomer(val);

    req$.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.cancelEdit();
        this.load();
      },
      error: (err) => {
        this.isSaving.set(false);
        this.errorMessage.set(err?.error?.message ?? 'Failed to save customer.');
      },
    });
  }

  openCollect(c: CustomerDto): void {
    this.collectingCustomer.set(c);
    this.collectAmount = c.currentDue;
    this.collectMethod = 'Cash';
    this.collectNotes = '';
  }

  submitCollect(): void {
    const cust = this.collectingCustomer();
    if (!cust || this.collectAmount <= 0) return;

    this.part6Service
      .collectDue(cust.id, {
        amount: Number(this.collectAmount),
        method: this.collectMethod,
        notes: this.collectNotes || null,
      })
      .subscribe({
        next: () => {
          this.collectingCustomer.set(null);
          this.load();
        },
        error: (err) => this.errorMessage.set(err?.error?.message ?? 'Due collection failed.'),
      });
  }

  remove(c: CustomerDto): void {
    if (!confirm(`Delete customer "${c.name}"?`)) return;
    this.part6Service.deleteCustomer(c.id).subscribe({
      next: () => this.load(),
      error: (err) => this.errorMessage.set(err?.error?.message ?? 'Cannot delete customer.'),
    });
  }
}
