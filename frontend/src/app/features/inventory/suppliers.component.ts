import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SupplierDto } from '../../core/models/inventory.models';
import { InventoryService } from '../../core/services/inventory.service';

@Component({
  selector: 'app-suppliers',
  imports: [ReactiveFormsModule],
  template: `
    <div class="page-header">
      <div>
        <h2>Suppliers</h2>
        <p>Manage product vendors and suppliers</p>
      </div>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }

    <div class="split-layout">
      <div class="card">
        <h3>{{ editingId() ? 'Edit Supplier' : 'Add Supplier' }}</h3>
        <form [formGroup]="form" (ngSubmit)="save()">
          <div class="field">
            <label>Supplier Name *</label>
            <input type="text" formControlName="name" placeholder="e.g. Acme Distributors" />
          </div>
          <div class="field">
            <label>Contact Person</label>
            <input type="text" formControlName="contactPerson" placeholder="e.g. Rahim Uddin" />
          </div>
          <div class="field">
            <label>Phone</label>
            <input type="text" formControlName="phone" placeholder="017..." />
          </div>
          <div class="field">
            <label>Email</label>
            <input type="email" formControlName="email" placeholder="supplier@example.com" />
          </div>
          <div class="field">
            <label>Address</label>
            <input type="text" formControlName="address" placeholder="Dhaka" />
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
        <table>
          <thead>
            <tr>
              <th>Supplier</th>
              <th>Contact</th>
              <th>Status</th>
              <th class="actions">Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (s of suppliers(); track s.id) {
              <tr>
                <td>
                  <strong>{{ s.name }}</strong>
                  @if (s.address) {
                    <div class="sub">{{ s.address }}</div>
                  }
                </td>
                <td>
                  <div>{{ s.contactPerson || '—' }}</div>
                  @if (s.phone) {
                    <div class="sub">{{ s.phone }}</div>
                  }
                </td>
                <td>{{ s.isActive ? 'Active' : 'Inactive' }}</td>
                <td class="actions">
                  <button type="button" class="btn-link" (click)="edit(s)">Edit</button>
                  <button type="button" class="btn-link danger" (click)="remove(s)">Delete</button>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="4" class="empty">No suppliers yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `,
  styles: [`
    .page-header { margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .split-layout { display: grid; grid-template-columns: 340px 1fr; gap: 1.25rem; align-items: start; }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.25rem; h3 { margin: 0 0 1rem; font-size: 1rem; } }
    .field { margin-bottom: 0.85rem; label { display: block; font-size: 0.82rem; font-weight: 600; margin-bottom: 0.3rem; color: #334155; } input[type='text'], input[type='email'] { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; } &.check label { display: flex; align-items: center; gap: 0.45rem; } }
    .form-actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.55rem 1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.55rem 0.9rem; border-radius: 8px; cursor: pointer; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.65rem 0.75rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { color: #475569; font-size: 0.8rem; text-transform: uppercase; } .actions { text-align: right; } .empty { text-align: center; color: #64748b; padding: 1.5rem; } }
    .sub { font-size: 0.78rem; color: #64748b; }
    .btn-link { border: 0; background: transparent; color: #2563eb; font-weight: 600; cursor: pointer; margin-left: 0.5rem; &.danger { color: #dc2626; } }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
  `],
})
export class SuppliersComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly fb = inject(FormBuilder);

  readonly suppliers = signal<SupplierDto[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    contactPerson: [''],
    phone: [''],
    email: [''],
    address: [''],
    isActive: [true],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.inventoryService.getSuppliers().subscribe({
      next: (list) => this.suppliers.set(list),
    });
  }

  edit(s: SupplierDto): void {
    this.editingId.set(s.id);
    this.form.patchValue({
      name: s.name,
      contactPerson: s.contactPerson ?? '',
      phone: s.phone ?? '',
      email: s.email ?? '',
      address: s.address ?? '',
      isActive: s.isActive,
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);
    this.form.reset({
      name: '',
      contactPerson: '',
      phone: '',
      email: '',
      address: '',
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
      ? this.inventoryService.updateSupplier(id, val)
      : this.inventoryService.createSupplier(val);

    req$.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.cancelEdit();
        this.load();
      },
      error: (err) => {
        this.isSaving.set(false);
        this.errorMessage.set(err?.error?.message ?? 'Failed to save supplier.');
      },
    });
  }

  remove(s: SupplierDto): void {
    if (!confirm(`Delete supplier "${s.name}"?`)) return;
    this.inventoryService.deleteSupplier(s.id).subscribe({
      next: () => this.load(),
      error: (err) => this.errorMessage.set(err?.error?.message ?? 'Cannot delete supplier.'),
    });
  }
}
