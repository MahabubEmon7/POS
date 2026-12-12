import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CollectDueRequest,
  CreateSalesReturnRequest,
  CustomerDto,
  CustomerHistoryDto,
  DashboardSummaryDto,
  SalesReturnDto,
  SaveCustomerRequest,
  ZReportShiftDto,
} from '../models/part6.models';

@Injectable({ providedIn: 'root' })
export class Part6Service {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // Customers & Due Collection
  getCustomers(activeOnly = false): Observable<CustomerDto[]> {
    return this.http.get<CustomerDto[]>(`${this.base}/customers`, {
      params: { activeOnly },
    });
  }

  getCustomerByPhone(phone: string): Observable<CustomerDto> {
    return this.http.get<CustomerDto>(
      `${this.base}/customers/by-phone/${encodeURIComponent(phone.trim())}`
    );
  }

  getCustomerHistory(id: string): Observable<CustomerHistoryDto> {
    return this.http.get<CustomerHistoryDto>(`${this.base}/customers/${id}/history`);
  }

  createCustomer(payload: SaveCustomerRequest): Observable<CustomerDto> {
    return this.http.post<CustomerDto>(`${this.base}/customers`, payload);
  }

  updateCustomer(id: string, payload: SaveCustomerRequest): Observable<CustomerDto> {
    return this.http.put<CustomerDto>(`${this.base}/customers/${id}`, payload);
  }

  collectDue(id: string, payload: CollectDueRequest): Observable<CustomerDto> {
    return this.http.post<CustomerDto>(`${this.base}/customers/${id}/collect-due`, payload);
  }

  deleteCustomer(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/customers/${id}`);
  }

  // Sales Returns
  getReturns(take = 50): Observable<SalesReturnDto[]> {
    return this.http.get<SalesReturnDto[]>(`${this.base}/returns`, {
      params: { take },
    });
  }

  createReturn(payload: CreateSalesReturnRequest): Observable<SalesReturnDto> {
    return this.http.post<SalesReturnDto>(`${this.base}/returns`, payload);
  }

  // Reports & Dashboard
  getDashboardSummary(days = 30, branchId?: string): Observable<DashboardSummaryDto> {
    const params: Record<string, string | number> = { days };
    if (branchId) params['branchId'] = branchId;
    return this.http.get<DashboardSummaryDto>(`${this.base}/reports/summary`, { params });
  }

  getZReport(take = 30, branchId?: string): Observable<ZReportShiftDto[]> {
    const params: Record<string, string | number> = { take };
    if (branchId) params['branchId'] = branchId;
    return this.http.get<ZReportShiftDto[]>(`${this.base}/reports/z-report`, { params });
  }
}
