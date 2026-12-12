import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CheckoutRequest,
  CloseShiftRequest,
  HoldCartDto,
  HoldCartRequest,
  OpenShiftRequest,
  SalesInvoiceDto,
  ShiftDto,
} from '../models/pos.models';

@Injectable({ providedIn: 'root' })
export class PosService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // Shifts
  getCurrentShift(): Observable<ShiftDto | null> {
    return this.http.get<ShiftDto | null>(`${this.base}/shifts/current`);
  }

  openShift(payload: OpenShiftRequest): Observable<ShiftDto> {
    return this.http.post<ShiftDto>(`${this.base}/shifts/open`, payload);
  }

  closeShift(payload: CloseShiftRequest): Observable<ShiftDto> {
    return this.http.post<ShiftDto>(`${this.base}/shifts/close`, payload);
  }

  // Checkout & Invoices
  checkout(payload: CheckoutRequest): Observable<SalesInvoiceDto> {
    return this.http.post<SalesInvoiceDto>(`${this.base}/pos/checkout`, payload);
  }

  getRecentInvoices(take = 30): Observable<SalesInvoiceDto[]> {
    return this.http.get<SalesInvoiceDto[]>(`${this.base}/pos/invoices`, {
      params: { take },
    });
  }

  // Hold / Recall Cart (Redis)
  getHeldCarts(): Observable<HoldCartDto[]> {
    return this.http.get<HoldCartDto[]>(`${this.base}/pos/hold`);
  }

  holdCart(payload: HoldCartRequest): Observable<HoldCartDto> {
    return this.http.post<HoldCartDto>(`${this.base}/pos/hold`, payload);
  }

  deleteHeldCart(holdId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/pos/hold/${encodeURIComponent(holdId)}`);
  }
}
