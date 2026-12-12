import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { EnterpriseService, KitchenOrderDto } from '../../core/services/enterprise.service';

@Component({
  selector: 'app-kitchen-display',
  imports: [DatePipe],
  template: `
    <div class="page-header">
      <div>
        <h2>Kitchen Display System (KOT)</h2>
        <p>Live restaurant orders &mdash; auto-refreshes every 10 seconds</p>
      </div>
      <button type="button" class="btn-secondary" (click)="loadOrders()">Refresh</button>
    </div>

    <div class="kot-grid">
      @for (o of orders(); track o.id) {
        <div class="kot-card" [class.preparing]="o.status === 'Preparing'" [class.ready]="o.status === 'Ready'">
          <div class="kot-top">
            <strong class="mono">{{ o.orderNumber }}</strong>
            <span class="table-pill">{{ o.tableNumber }}</span>
          </div>
          <div class="kot-meta">
            <span>{{ o.status }}</span>
            <span>{{ o.createdAtUtc | date: 'shortTime' }}</span>
          </div>
          <ul class="kot-items">
            @for (item of o.items; track item.productId) {
              <li><strong>{{ item.quantity }}x</strong> {{ item.productName }}</li>
            }
          </ul>
          @if (o.notes) {
            <div class="kot-notes">Note: {{ o.notes }}</div>
          }
          <div class="kot-actions">
            @if (o.status === 'Pending') {
              <button type="button" class="btn-primary" (click)="setStatus(o.id, 'Preparing')">Start Preparing</button>
            }
            @if (o.status === 'Preparing') {
              <button type="button" class="btn-success" (click)="setStatus(o.id, 'Ready')">Mark Ready</button>
            }
            @if (o.status === 'Ready') {
              <button type="button" class="btn-secondary" (click)="setStatus(o.id, 'Served')">Served / Done</button>
            }
          </div>
        </div>
      } @empty {
        <div class="empty-card">No active kitchen orders. Send a KOT from the POS Terminal!</div>
      }
    </div>
  `,
  styles: [`
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .kot-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(270px, 1fr)); gap: 1rem; }
    .kot-card { background: #fff; border: 2px solid #cbd5e1; border-radius: 12px; padding: 1rem; display: flex; flex-direction: column; gap: 0.65rem; &.preparing { border-color: #f59e0b; background: #fffbeb; } &.ready { border-color: #16a34a; background: #f0fdf4; } }
    .kot-top { display: flex; justify-content: space-between; align-items: center; }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
    .table-pill { background: #0f172a; color: #fff; padding: 0.2rem 0.55rem; border-radius: 6px; font-size: 0.8rem; font-weight: 600; }
    .kot-meta { display: flex; justify-content: space-between; font-size: 0.8rem; color: #475569; font-weight: 600; }
    .kot-items { margin: 0; padding-left: 1.1rem; font-size: 0.92rem; li { margin-bottom: 0.25rem; } }
    .kot-notes { font-size: 0.82rem; color: #b45309; background: rgba(245, 158, 11, 0.12); padding: 0.35rem 0.5rem; border-radius: 6px; }
    .kot-actions { margin-top: auto; button { width: 100%; } }
    .btn-primary { background: #2563eb; color: #fff; border: 0; padding: 0.5rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-success { background: #16a34a; color: #fff; border: 0; padding: 0.5rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; padding: 0.5rem 0.9rem; border-radius: 8px; font-weight: 600; cursor: pointer; }
    .empty-card { grid-column: 1 / -1; background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 2.5rem; text-align: center; color: #64748b; }
  `],
})
export class KitchenDisplayComponent implements OnInit, OnDestroy {
  private readonly enterpriseService = inject(EnterpriseService);
  readonly orders = signal<KitchenOrderDto[]>([]);
  private timer: ReturnType<typeof setInterval> | null = null;

  ngOnInit(): void {
    this.loadOrders();
    this.timer = setInterval(() => this.loadOrders(), 10000);
  }

  ngOnDestroy(): void {
    if (this.timer) clearInterval(this.timer);
  }

  loadOrders(): void {
    this.enterpriseService.getKitchenOrders().subscribe({
      next: (list) => this.orders.set(list),
    });
  }

  setStatus(id: string, status: string): void {
    this.enterpriseService.updateKitchenStatus(id, status).subscribe({
      next: () => this.loadOrders(),
    });
  }
}
