import { DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DashboardSummaryDto } from '../../core/models/part6.models';
import { AuthService } from '../../core/services/auth.service';
import { Part6Service } from '../../core/services/part6.service';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, DecimalPipe],
  template: `
    <div class="welcome-banner">
      <div>
        <h2>Welcome, {{ authService.user()?.fullName }}</h2>
        <p>
          Role: <strong>{{ authService.user()?.role }}</strong> &middot;
          Branch: <strong>{{ authService.user()?.branchName }}</strong>
        </p>
      </div>
      <div class="quick-actions">
        <a routerLink="/pos" class="btn-primary">Open POS Terminal</a>
        <a routerLink="/purchases" class="btn-secondary">Receive Stock (GRN)</a>
        <a routerLink="/reports" class="btn-secondary">Z-Report</a>
      </div>
    </div>

    @if (summary(); as s) {
      <div class="kpi-grid">
        <div class="kpi">
          <div class="kpi-label">Today's Sales</div>
          <div class="kpi-val">{{ s.todaySales | number: '1.2-2' }}</div>
          <div class="kpi-sub">{{ s.todayInvoices }} invoice(s)</div>
        </div>
        <div class="kpi">
          <div class="kpi-label">30-Day Profit (Est.)</div>
          <div class="kpi-val profit">{{ s.periodEstimatedProfit | number: '1.2-2' }}</div>
          <div class="kpi-sub">Revenue: {{ s.periodSales | number: '1.2-2' }}</div>
        </div>
        <div class="kpi">
          <div class="kpi-label">Customer Due (Baki)</div>
          <div class="kpi-val warn">{{ s.totalCustomerDue | number: '1.2-2' }}</div>
          <div class="kpi-sub"><a routerLink="/customers">Collect Due &rarr;</a></div>
        </div>
        <div class="kpi">
          <div class="kpi-label">Low Stock Alerts</div>
          <div class="kpi-val" [class.warn]="s.lowStockCount > 0">{{ s.lowStockCount }}</div>
          <div class="kpi-sub"><a routerLink="/inventory">View Inventory &rarr;</a></div>
        </div>
      </div>
    }
  `,
  styles: [`
    .welcome-banner {
      background: #fff;
      border: 1px solid #e2e8f0;
      border-radius: 12px;
      padding: 1.25rem 1.5rem;
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.25rem;
      h2 { margin: 0 0 0.25rem; color: #0f172a; }
      p { margin: 0; color: #475569; font-size: 0.9rem; }
    }
    .quick-actions { display: flex; gap: 0.6rem; }
    .btn-primary { background: #2563eb; color: #fff; text-decoration: none; padding: 0.6rem 1.1rem; border-radius: 8px; font-weight: 600; font-size: 0.9rem; }
    .btn-secondary { background: #fff; color: #334155; border: 1px solid #cbd5e1; text-decoration: none; padding: 0.6rem 1rem; border-radius: 8px; font-weight: 600; font-size: 0.9rem; }
    .kpi-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 1rem; }
    .kpi {
      background: #fff;
      border: 1px solid #e2e8f0;
      border-radius: 12px;
      padding: 1.15rem;
      .kpi-label { font-size: 0.82rem; color: #64748b; font-weight: 600; }
      .kpi-val { font-size: 1.6rem; font-weight: 800; color: #0f172a; margin: 0.3rem 0; &.profit { color: #15803d; } &.warn { color: #dc2626; } }
      .kpi-sub { font-size: 0.8rem; color: #64748b; a { color: #2563eb; text-decoration: none; font-weight: 600; } }
    }
  `],
})
export class DashboardComponent implements OnInit {
  readonly authService = inject(AuthService);
  private readonly part6Service = inject(Part6Service);

  readonly summary = signal<DashboardSummaryDto | null>(null);

  ngOnInit(): void {
    this.part6Service.getDashboardSummary(30).subscribe({
      next: (s) => this.summary.set(s),
    });
  }
}
