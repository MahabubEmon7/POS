import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { UnitDto } from '../../core/models/catalog.models';
import { CatalogService } from '../../core/services/catalog.service';

@Component({
  selector: 'app-units',
  imports: [ReactiveFormsModule],
  template: `
    <div class="page-header">
      <div>
        <h2>Units of Measure</h2>
        <p>Manage product units (pcs, kg, box, L)</p>
      </div>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }

    <div class="split-layout">
      <div class="card">
        <h3>{{ editingId() ? 'Edit Unit' : 'Add Unit' }}</h3>
        <form [formGroup]="form" (ngSubmit)="save()">
          <div class="field">
            <label>Unit Name *</label>
            <input type="text" formControlName="name" placeholder="e.g. Pack" />
          </div>
          <div class="field">
            <label>Short Name *</label>
            <input type="text" formControlName="shortName" placeholder="e.g. pk" />
          </div>
          <div class="field check">
            <label>
              <input type="checkbox" formControlName="isActive" /> Active
            </label>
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
              <th>Name</th>
              <th>Short Name</th>
              <th>Status</th>
              <th class="actions">Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (u of units(); track u.id) {
              <tr>
                <td><strong>{{ u.name }}</strong></td>
                <td><code>{{ u.shortName }}</code></td>
                <td>{{ u.isActive ? 'Active' : 'Inactive' }}</td>
                <td class="actions">
                  <button type="button" class="btn-link" (click)="edit(u)">Edit</button>
                  <button type="button" class="btn-link danger" (click)="remove(u)">Delete</button>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="4" class="empty">No units yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `,
  styles: [`
    .page-header { margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .split-layout { display: grid; grid-template-columns: 320px 1fr; gap: 1.25rem; align-items: start; }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.25rem; h3 { margin: 0 0 1rem; font-size: 1rem; } }
    .field { margin-bottom: 0.9rem; label { display: block; font-size: 0.82rem; font-weight: 600; margin-bottom: 0.3rem; color: #334155; } input[type='text'] { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; } &.check label { display: flex; align-items: center; gap: 0.45rem; } }
    .form-actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.55rem 1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.55rem 0.9rem; border-radius: 8px; cursor: pointer; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.65rem 0.75rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { color: #475569; font-size: 0.8rem; text-transform: uppercase; } .actions { text-align: right; } .empty { text-align: center; color: #64748b; padding: 1.5rem; } }
    .btn-link { border: 0; background: transparent; color: #2563eb; font-weight: 600; cursor: pointer; margin-left: 0.5rem; &.danger { color: #dc2626; } }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; }
  `],
})
export class UnitsComponent implements OnInit {
  private readonly catalogService = inject(CatalogService);
  private readonly fb = inject(FormBuilder);

  readonly units = signal<UnitDto[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    shortName: ['', Validators.required],
    isActive: [true],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.catalogService.getUnits().subscribe({
      next: (list) => this.units.set(list),
    });
  }

  edit(u: UnitDto): void {
    this.editingId.set(u.id);
    this.form.patchValue({
      name: u.name,
      shortName: u.shortName,
      isActive: u.isActive,
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', shortName: '', isActive: true });
  }

  save(): void {
    if (this.form.invalid) return;
    this.isSaving.set(true);
    this.errorMessage.set(null);

    const val = this.form.getRawValue();
    const id = this.editingId();
    const req$ = id
      ? this.catalogService.updateUnit(id, val)
      : this.catalogService.createUnit(val);

    req$.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.cancelEdit();
        this.load();
      },
      error: (err) => {
        this.isSaving.set(false);
        this.errorMessage.set(err?.error?.message ?? 'Failed to save unit.');
      },
    });
  }

  remove(u: UnitDto): void {
    if (!confirm(`Delete unit "${u.name}"?`)) return;
    this.catalogService.deleteUnit(u.id).subscribe({
      next: () => this.load(),
      error: (err) => this.errorMessage.set(err?.error?.message ?? 'Cannot delete unit.'),
    });
  }
}
