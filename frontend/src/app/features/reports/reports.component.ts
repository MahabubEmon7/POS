import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DashboardSummaryDto, ZReportShiftDto } from '../../core/models/part6.models';
import { AuthService } from '../../core/services/auth.service';
import { BranchDto, BranchesService } from '../../core/services/branches.service';
import { Part6Service } from '../../core/services/part6.service';

@Component({
  selector: 'app-reports',
  imports: [DatePipe, DecimalPipe, FormsModule],
  template: `
    <div class="page-header" style="display: flex; justify-content: space-between; align-items: center;">
      <div>
        <h2>Reports &amp; Z-Report</h2>
        <p>Sales performance, profit estimation, top products, and shift cash reconciliation</p>
      </div>
      @if (authService.user()?.role === 'SuperAdmin') {
        <select [(ngModel)]="selectedBranchId" (change)="loadReports()" style="padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 8px; background: #fff;">
          @for (b of branches(); track b.id) {
            <option [value]="b.id">{{ b.name }}</option>
          }
        </select>
      }
    </div>

    @if (summary(); as s) {
      <div class="kpi-grid">
        <div class="kpi">
          <div class="kpi-label">Today's Sales</div>
          <div class="kpi-val">{{ s.todaySales | number: '1.2-2' }}</div>
          <div class="kpi-sub">{{ s.todayInvoices }} invoice(s)</div>
        </div>
        <div class="kpi">
          <div class="kpi-label">30-Day Sales</div>
          <div class="kpi-val">{{ s.periodSales | number: '1.2-2' }}</div>
        </div>
        <div class="kpi">
          <div class="kpi-label">Est. 30-Day Profit</div>
          <div class="kpi-val profit">{{ s.periodEstimatedProfit | number: '1.2-2' }}</div>
        </div>
        <div class="kpi">
          <div class="kpi-label">30-Day Returns</div>
          <div class="kpi-val">{{ s.periodReturns | number: '1.2-2' }}</div>
        </div>
      </div>

      <div class="two-col">
        <div class="card">
          <h3>Daily Sales (Recent)</h3>
          <table>
            <thead>
              <tr>
                <th>Date</th>
                <th class="num">Invoices</th>
                <th class="num">Total Sales</th>
              </tr>
            </thead>
            <tbody>
              @for (d of s.dailySales; track d.date) {
                <tr>
                  <td>{{ d.date | date: 'mediumDate' }}</td>
                  <td class="num">{{ d.invoiceCount }}</td>
                  <td class="num"><strong>{{ d.totalSales | number: '1.2-2' }}</strong></td>
                </tr>
              } @empty {
                <tr><td colspan="3" class="empty">No sales data yet.</td></tr>
              }
            </tbody>
          </table>
        </div>

        <div class="card">
          <h3>Item Sales &amp; Remaining Stock</h3>
          <table>
            <thead>
              <tr>
                <th>Product</th>
                <th class="num">Qty Sold</th>
                <th class="num">Revenue</th>
                <th class="num">In Stock</th>
              </tr>
            </thead>
            <tbody>
              @for (t of s.topProducts; track t.productId) {
                <tr>
                  <td>
                    <strong>{{ t.productName }}</strong>
                    <div class="sub mono">{{ t.sku }}</div>
                  </td>
                  <td class="num">{{ t.quantitySold }} {{ t.unitShortName }}</td>
                  <td class="num"><strong>{{ t.revenue | number: '1.2-2' }}</strong></td>
                  <td class="num">{{ t.currentStock }} {{ t.unitShortName }}</td>
                </tr>
              } @empty {
                <tr><td colspan="4" class="empty">No product sales yet.</td></tr>
              }
            </tbody>
          </table>
        </div>
      </div>

      <div class="card">
        <h3>Monthly Sales &amp; Profit (Last 12 Months)</h3>
        <table>
          <thead>
            <tr>
              <th>Month</th>
              <th class="num">Invoices</th>
              <th class="num">Total Sales</th>
              <th class="num">Est. Profit</th>
            </tr>
          </thead>
          <tbody>
            @for (m of s.monthlySales; track m.monthLabel) {
              <tr>
                <td><strong>{{ m.monthLabel }}</strong></td>
                <td class="num">{{ m.invoiceCount }}</td>
                <td class="num"><strong>{{ m.totalSales | number: '1.2-2' }}</strong></td>
                <td class="num" style="color: #15803d; font-weight: 700;">{{ m.estimatedProfit | number: '1.2-2' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="4" class="empty">No monthly sales recorded yet.</td></tr>
            }
          </tbody>
        </table>
      </div>
    }

    <div class="card">
      <h3>Z-Report (Shift Cash Reconciliation)</h3>
      <table>
        <thead>
          <tr>
            <th>Counter</th>
            <th>Cashier</th>
            <th>Opened</th>
            <th>Status</th>
            <th class="num">Invoices</th>
            <th class="num">Sales</th>
            <th class="num">Opening</th>
            <th class="num">Expected</th>
            <th class="num">Closing</th>
            <th class="num">Diff</th>
          </tr>
        </thead>
        <tbody>
          @for (z of zReports(); track z.shiftId) {
            <tr>
              <td><strong>{{ z.counterName }}</strong></td>
              <td>{{ z.cashierName }}</td>
              <td>{{ z.openedAtUtc | date: 'short' }}</td>
              <td>{{ z.status }}</td>
              <td class="num">{{ z.invoiceCount }}</td>
              <td class="num"><strong>{{ z.totalSales | number: '1.2-2' }}</strong></td>
              <td class="num">{{ z.openingCash | number: '1.2-2' }}</td>
              <td class="num">{{ z.expectedCash | number: '1.2-2' }}</td>
              <td class="num">{{ z.closingCash !== null && z.closingCash !== undefined ? (z.closingCash | number: '1.2-2') : '—' }}</td>
              <td class="num">{{ z.cashDifference !== null && z.cashDifference !== undefined ? (z.cashDifference | number: '1.2-2') : '—' }}</td>
            </tr>
          } @empty {
            <tr><td colspan="10" class="empty">No shifts recorded yet.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-header { margin-bottom: 1.25rem; h2 { margin: 0; color: #0f172a; } p { margin: 0.2rem 0 0; color: #64748b; font-size: 0.88rem; } }
    .kpi-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 1rem; margin-bottom: 1.25rem; }
    .kpi { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.1rem; .kpi-label { font-size: 0.8rem; color: #64748b; font-weight: 600; } .kpi-val { font-size: 1.5rem; font-weight: 800; color: #0f172a; margin-top: 0.25rem; &.profit { color: #15803d; } } .kpi-sub { font-size: 0.78rem; color: #64748b; margin-top: 0.2rem; } }
    .two-col { display: grid; grid-template-columns: 1fr 1fr; gap: 1.25rem; margin-bottom: 1.25rem; }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.25rem; margin-bottom: 1.25rem; h3 { margin: 0 0 0.85rem; font-size: 1rem; color: #0f172a; } }
    table { width: 100%; border-collapse: collapse; font-size: 0.88rem; th, td { padding: 0.6rem 0.65rem; text-align: left; border-bottom: 1px solid #f1f5f9; } th { color: #475569; font-size: 0.78rem; text-transform: uppercase; } .num { text-align: right; } .empty { text-align: center; color: #64748b; padding: 1.5rem; } }
    .sub { font-size: 0.76rem; color: #64748b; }
    .mono { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; }
  `],
})
export class ReportsComponent implements OnInit {
  private readonly part6Service = inject(Part6Service);
  private readonly branchesService = inject(BranchesService);
  readonly authService = inject(AuthService);

  readonly summary = signal<DashboardSummaryDto | null>(null);
  readonly zReports = signal<ZReportShiftDto[]>([]);
  readonly branches = signal<BranchDto[]>([]);
  selectedBranchId = '';

  ngOnInit(): void {
    this.selectedBranchId = this.authService.user()?.branchId ?? '';
    if (this.authService.user()?.role === 'SuperAdmin') {
      this.branchesService.getBranches().subscribe({
        next: (list) => this.branches.set(list),
      });
    }
    this.loadReports();
  }

  loadReports(): void {
    const branchId = this.selectedBranchId || undefined;
    this.part6Service.getDashboardSummary(30, branchId).subscribe({ next: (s) => this.summary.set(s) });
    this.part6Service.getZReport(30, branchId).subscribe({ next: (z) => this.zReports.set(z) });
  }
}
