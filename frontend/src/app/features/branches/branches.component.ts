import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProductDto } from '../../core/models/catalog.models';
import { BranchDto, BranchesService } from '../../core/services/branches.service';
import { CatalogService } from '../../core/services/catalog.service';

@Component({
  selector: 'app-branches',
  imports: [ReactiveFormsModule, FormsModule],
  template: `
    <div class="page-header">
      <div>
        <h2>Branches &amp; Stock Transfer</h2>
        <p>Manage store branches and transfer stock between locations</p>
      </div>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }
    @if (successMessage()) {
      <div class="alert-success">{{ successMessage() }}</div>
    }

    <div class="split-layout">
      <div class="card">
        <h3>{{ editingId() ? 'Edit Branch' : 'Add Branch' }}</h3>
        <form [formGroup]="form" (ngSubmit)="saveBranch()">
          <div class="field">
            <label>Branch Name *</label>
            <input type="text" formControlName="name" placeholder="e.g. Dhanmondi Branch" />
          </div>
          <div class="field">
            <label>Code *</label>
            <input type="text" formControlName="code" placeholder="e.g. DHK-02" />
          </div>
          <div class="field">
            <label>Phone</label>
            <input type="text" formControlName="phone" placeholder="017..." />
          </div>
          <div class="field">
            <label>Address</label>
            <input type="text" formControlName="address" placeholder="Road 27, Dhanmondi" />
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

      <div>
        <div class="card" style="margin-bottom: 1.25rem;">
          <h3>Store Branches</h3>
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Code</th>
                <th>Address</th>
                <th>Status</th>
                <th class="actions">Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (b of branches(); track b.id) {
                <tr>
                  <td><strong>{{ b.name }}</strong></td>
                  <td class="mono">{{ b.code }}</td>
                  <td>{{ b.address || '—' }}</td>
                  <td>{{ b.isActive ? 'Active' : 'Inactive' }}</td>
                  <td class="actions">
                    <button type="button" class="btn-link" (click)="editBranch(b)">Edit</button>
                    <button type="button" class="btn-link danger" (click)="deleteBranch(b)">Delete</button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <div class="card">
          <h3>Branch-to-Branch Stock Transfer</h3>
          <div class="grid-2">
            <div class="field">
              <label>Product *</label>
              <select [(ngModel)]="transferProductId">
                <option value="">-- Select Product --</option>
                @for (p of products(); track p.id) {
                  <option [value]="p.id">{{ p.name }} ({{ p.sku }})</option>
                }
              </select>
            </div>
            <div class="field">
              <label>Quantity *</label>
              <input type="number" min="0.001" step="1" [(ngModel)]="transferQty" />
            </div>
            <div class="field">
              <label>From Branch *</label>
              <select [(ngModel)]="fromBranchId">
                <option value="">-- Source --</option>
                @for (b of branches(); track b.id) {
                  <option [value]="b.id">{{ b.name }}</option>
                }
              </select>
            </div>
            <div class="field">
              <label>To Branch *</label>
              <select [(ngModel)]="toBranchId">
                <option value="">-- Destination --</option>
                @for (b of branches(); track b.id) {
                  <option [value]="b.id">{{ b.name }}</option>
                }
              </select>
            </div>
          </div>
          <div class="field">
            <label>Notes</label>
            <input type="text" [(ngModel)]="transferNotes" placeholder="Optional transfer note" />
          </div>
          <button type="button" class="btn-primary" (click)="submitTransfer()">Transfer Stock</button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-header { margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .split-layout { display: grid; grid-template-columns: 330px 1fr; gap: 1.25rem; align-items: start; }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.25rem; h3 { margin: 0 0 1rem; font-size: 1rem; } }
    .grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; }
    .field { margin-bottom: 0.85rem; label { display: block; font-size: 0.82rem; font-weight: 600; margin-bottom: 0.3rem; color: #334155; } input, select { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; background: #fff; } &.check label { display: flex; align-items: center; gap: 0.45rem; } &.check input { width: auto; } }
    .form-actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.55rem 1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.55rem 0.9rem; border-radius: 8px; cursor: pointer; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.65rem 0.75rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { color: #475569; font-size: 0.8rem; text-transform: uppercase; } .actions { text-align: right; } }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
    .btn-link { border: 0; background: transparent; color: #2563eb; font-weight: 600; cursor: pointer; margin-left: 0.5rem; &.danger { color: #dc2626; } }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
    .alert-success { background: #ecfdf5; color: #065f46; border: 1px solid #a7f3d0; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
  `],
})
export class BranchesComponent implements OnInit {
  private readonly branchesService = inject(BranchesService);
  private readonly catalogService = inject(CatalogService);
  private readonly fb = inject(FormBuilder);

  readonly branches = signal<BranchDto[]>([]);
  readonly products = signal<ProductDto[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  transferProductId = '';
  fromBranchId = '';
  toBranchId = '';
  transferQty = 1;
  transferNotes = '';

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    code: ['', Validators.required],
    phone: [''],
    address: [''],
    isActive: [true],
  });

  ngOnInit(): void {
    this.loadBranches();
    this.catalogService.searchProducts().subscribe({ next: (p) => this.products.set(p) });
  }

  loadBranches(): void {
    this.branchesService.getBranches().subscribe({
      next: (list) => {
        this.branches.set(list);
        if (!this.fromBranchId && list.length > 0) this.fromBranchId = list[0].id;
        if (!this.toBranchId && list.length > 1) this.toBranchId = list[1].id;
      },
    });
  }

  editBranch(b: BranchDto): void {
    this.editingId.set(b.id);
    this.form.patchValue({
      name: b.name,
      code: b.code,
      phone: b.phone ?? '',
      address: b.address ?? '',
      isActive: b.isActive,
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', code: '', phone: '', address: '', isActive: true });
  }

  saveBranch(): void {
    if (this.form.invalid) return;
    this.isSaving.set(true);
    this.errorMessage.set(null);

    const val = this.form.getRawValue();
    const id = this.editingId();
    const req$ = id
      ? this.branchesService.updateBranch(id, val)
      : this.branchesService.createBranch(val);

    req$.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.cancelEdit();
        this.loadBranches();
      },
      error: (err) => {
        this.isSaving.set(false);
        this.errorMessage.set(err?.error?.message ?? 'Failed to save branch.');
      },
    });
  }

  deleteBranch(b: BranchDto): void {
    if (!confirm(`Delete branch "${b.name}"?`)) return;
    this.branchesService.deleteBranch(b.id).subscribe({
      next: () => this.loadBranches(),
      error: (err) => this.errorMessage.set(err?.error?.message ?? 'Cannot delete branch.'),
    });
  }

  submitTransfer(): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);
    if (!this.transferProductId || !this.fromBranchId || !this.toBranchId || this.transferQty <= 0) {
      this.errorMessage.set('Select product, source branch, destination branch, and quantity.');
      return;
    }

    this.branchesService
      .transferStock({
        productId: this.transferProductId,
        fromBranchId: this.fromBranchId,
        toBranchId: this.toBranchId,
        quantity: Number(this.transferQty),
        notes: this.transferNotes || null,
      })
      .subscribe({
        next: (res) => {
          this.successMessage.set(`${res.message} (Ref: ${res.referenceNumber})`);
          this.transferNotes = '';
        },
        error: (err) => this.errorMessage.set(err?.error?.message ?? 'Transfer failed.'),
      });
  }
}
