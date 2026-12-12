import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  BranchLookupDto,
  RoleLookupDto,
  UserDto,
  UsersService,
} from '../../core/services/users.service';

@Component({
  selector: 'app-users',
  imports: [ReactiveFormsModule],
  template: `
    <div class="page-header">
      <div>
        <h2>Users &amp; Roles</h2>
        <p>Create cashiers, managers, and admin accounts with PIN &amp; branch access</p>
      </div>
      <button type="button" class="btn-primary" (click)="openCreate()">+ New User</button>
    </div>

    @if (errorMessage()) {
      <div class="alert-error">{{ errorMessage() }}</div>
    }

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>Full Name</th>
            <th>Username</th>
            <th>Email</th>
            <th>Role</th>
            <th>Branch</th>
            <th>Status</th>
            <th class="actions">Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (u of users(); track u.id) {
            <tr>
              <td><strong>{{ u.fullName }}</strong></td>
              <td class="mono">{{ u.username }}</td>
              <td>{{ u.email }}</td>
              <td><span class="role-pill">{{ u.roleName }}</span></td>
              <td>{{ u.branchName }}</td>
              <td>
                <span class="status-pill" [class.inactive]="!u.isActive">
                  {{ u.isActive ? 'Active' : 'Inactive' }}
                </span>
              </td>
              <td class="actions">
                <button type="button" class="btn-link" (click)="openEdit(u)">Edit</button>
                <button type="button" class="btn-link danger" (click)="remove(u)">Delete</button>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="7" class="empty">No users found.</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (showModal()) {
      <div class="modal-backdrop">
        <div class="modal">
          <div class="modal-header">
            <h3>{{ editingId() ? 'Edit User' : 'Create New User' }}</h3>
            <button type="button" class="close-btn" (click)="showModal.set(false)">&times;</button>
          </div>

          @if (modalError()) {
            <div class="alert-error">{{ modalError() }}</div>
          }

          <form [formGroup]="form" (ngSubmit)="save()">
            <div class="grid-2">
              <div class="field span-2">
                <label>Full Name *</label>
                <input type="text" formControlName="fullName" placeholder="e.g. Rahim Cashier" />
              </div>

              <div class="field">
                <label>Username *</label>
                <input
                  type="text"
                  formControlName="username"
                  [readonly]="!!editingId()"
                  placeholder="e.g. rahim"
                />
              </div>

              <div class="field">
                <label>Email *</label>
                <input type="email" formControlName="email" placeholder="rahim@pos.local" />
              </div>

              <div class="field">
                <label>Role *</label>
                <select formControlName="roleId">
                  @for (r of roles(); track r.id) {
                    <option [value]="r.id">{{ r.name }}</option>
                  }
                </select>
              </div>

              <div class="field">
                <label>Branch *</label>
                <select formControlName="branchId">
                  @for (b of branches(); track b.id) {
                    <option [value]="b.id">{{ b.name }}</option>
                  }
                </select>
              </div>

              <div class="field">
                <label>{{ editingId() ? 'New Password (optional)' : 'Password * (min 6 chars)' }}</label>
                <input type="password" formControlName="password" placeholder="••••••" />
              </div>

              <div class="field">
                <label>{{ editingId() ? 'New PIN (optional)' : 'Quick PIN (4-digit)' }}</label>
                <input type="password" formControlName="pin" maxlength="8" placeholder="e.g. 5678" />
              </div>

              <div class="field check span-2">
                <label><input type="checkbox" formControlName="isActive" /> Account Active</label>
              </div>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn-secondary" (click)="showModal.set(false)">Cancel</button>
              <button type="submit" class="btn-primary" [disabled]="isSaving()">
                {{ isSaving() ? 'Saving...' : (editingId() ? 'Update User' : 'Create User') }}
              </button>
            </div>
          </form>
        </div>
      </div>
    }
  `,
  styles: [`
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; th, td { padding: 0.75rem 1rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { background: #f8fafc; color: #475569; font-size: 0.8rem; text-transform: uppercase; } .actions { text-align: right; } .empty { text-align: center; color: #64748b; padding: 2rem; } }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
    .role-pill { background: #eff6ff; color: #1d4ed8; padding: 0.2rem 0.6rem; border-radius: 999px; font-size: 0.78rem; font-weight: 600; }
    .status-pill { background: #dcfce7; color: #166534; padding: 0.2rem 0.55rem; border-radius: 999px; font-size: 0.78rem; font-weight: 600; &.inactive { background: #f1f5f9; color: #64748b; } }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.6rem 1.1rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.55rem 0.95rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-link { border: 0; background: transparent; color: #2563eb; font-weight: 600; cursor: pointer; margin-left: 0.5rem; &.danger { color: #dc2626; } }
    .alert-error { background: #fef2f2; color: #b91c1c; border: 1px solid #fecaca; padding: 0.65rem 0.9rem; border-radius: 8px; margin-bottom: 1rem; font-size: 0.88rem; }
    .modal-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); display: grid; place-items: center; padding: 1rem; z-index: 50; }
    .modal { width: 100%; max-width: 560px; background: #fff; border-radius: 14px; padding: 1.5rem; }
    .modal-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; h3 { margin: 0; } .close-btn { border: 0; background: transparent; font-size: 1.5rem; line-height: 1; padding: 0.25rem 0.5rem; cursor: pointer; color: #64748b; } }
    .grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 0.85rem; .span-2 { grid-column: span 2; } }
    .field { label { display: block; font-size: 0.82rem; font-weight: 600; color: #334155; margin-bottom: 0.3rem; } input, select { width: 100%; box-sizing: border-box; padding: 0.55rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; } &.check label { display: flex; align-items: center; gap: 0.45rem; } &.check input { width: auto; } }
    .modal-footer { display: flex; justify-content: flex-end; gap: 0.65rem; margin-top: 1.25rem; padding-top: 1rem; border-top: 1px solid #e2e8f0; }
  `],
})
export class UsersComponent implements OnInit {
  private readonly usersService = inject(UsersService);
  private readonly fb = inject(FormBuilder);

  readonly users = signal<UserDto[]>([]);
  readonly roles = signal<RoleLookupDto[]>([]);
  readonly branches = signal<BranchLookupDto[]>([]);
  readonly errorMessage = signal<string | null>(null);

  readonly showModal = signal(false);
  readonly editingId = signal<string | null>(null);
  readonly isSaving = signal(false);
  readonly modalError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    username: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    roleId: ['', Validators.required],
    branchId: ['', Validators.required],
    password: [''],
    pin: [''],
    isActive: [true],
  });

  ngOnInit(): void {
    this.usersService.getLookups().subscribe({
      next: (res) => {
        this.roles.set(res.roles);
        this.branches.set(res.branches);
      },
    });
    this.loadUsers();
  }

  loadUsers(): void {
    this.usersService.getUsers().subscribe({
      next: (list) => this.users.set(list),
      error: (err) => this.errorMessage.set(err?.error?.message ?? 'Failed to load users.'),
    });
  }

  openCreate(): void {
    this.editingId.set(null);
    this.modalError.set(null);
    const cashierRole = this.roles().find((r) => r.name === 'Cashier') ?? this.roles()[0];
    this.form.reset({
      fullName: '',
      username: '',
      email: '',
      roleId: cashierRole?.id ?? '',
      branchId: this.branches()[0]?.id ?? '',
      password: '',
      pin: '',
      isActive: true,
    });
    this.showModal.set(true);
  }

  openEdit(u: UserDto): void {
    this.editingId.set(u.id);
    this.modalError.set(null);
    this.form.patchValue({
      fullName: u.fullName,
      username: u.username,
      email: u.email,
      roleId: u.roleId,
      branchId: u.branchId,
      password: '',
      pin: '',
      isActive: u.isActive,
    });
    this.showModal.set(true);
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.modalError.set('Please fill all required fields (*).');
      return;
    }

    const raw = this.form.getRawValue();
    const id = this.editingId();

    if (!id && (!raw.password || raw.password.length < 6)) {
      this.modalError.set('Password is required (min 6 characters).');
      return;
    }

    this.isSaving.set(true);
    this.modalError.set(null);

    const req$ = id
      ? this.usersService.updateUser(id, {
          fullName: raw.fullName,
          email: raw.email,
          roleId: raw.roleId,
          branchId: raw.branchId,
          isActive: raw.isActive,
          newPassword: raw.password || null,
          newPin: raw.pin || null,
        })
      : this.usersService.createUser({
          fullName: raw.fullName,
          username: raw.username,
          email: raw.email,
          password: raw.password,
          pin: raw.pin || null,
          roleId: raw.roleId,
          branchId: raw.branchId,
          isActive: raw.isActive,
        });

    req$.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.showModal.set(false);
        this.loadUsers();
      },
      error: (err) => {
        this.isSaving.set(false);
        this.modalError.set(err?.error?.message ?? 'Failed to save user.');
      },
    });
  }

  remove(u: UserDto): void {
    if (!confirm(`Delete user "${u.fullName}"?`)) return;
    this.usersService.deleteUser(u.id).subscribe({
      next: () => this.loadUsers(),
      error: (err) => this.errorMessage.set(err?.error?.message ?? 'Cannot delete user.'),
    });
  }
}
