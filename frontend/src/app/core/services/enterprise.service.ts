import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface PromoValidationDto {
  code: string;
  discountPercent: number;
  discountAmount: number;
}

export interface KitchenItemDto {
  productId: string;
  productName: string;
  quantity: number;
}

export interface KitchenOrderDto {
  id: string;
  orderNumber: string;
  tableNumber: string;
  status: string;
  notes?: string | null;
  createdByName: string;
  createdAtUtc: string;
  items: KitchenItemDto[];
}

export interface ExpiringProductDto {
  id: string;
  name: string;
  sku: string;
  batchNumber?: string | null;
  expiryDateUtc: string;
  stockQuantity: number;
  unitShortName: string;
  daysRemaining: number;
}

@Injectable({ providedIn: 'root' })
export class EnterpriseService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  validatePromo(code: string, subTotal: number): Observable<PromoValidationDto> {
    return this.http.get<PromoValidationDto>(`${this.base}/promocodes/validate`, {
      params: { code: code.trim(), subTotal },
    });
  }

  getKitchenOrders(): Observable<KitchenOrderDto[]> {
    return this.http.get<KitchenOrderDto[]>(`${this.base}/kitchen/orders`);
  }

  createKitchenOrder(payload: {
    tableNumber: string;
    notes?: string | null;
    items: KitchenItemDto[];
  }): Observable<KitchenOrderDto> {
    return this.http.post<KitchenOrderDto>(`${this.base}/kitchen/orders`, payload);
  }

  updateKitchenStatus(id: string, status: string): Observable<KitchenOrderDto> {
    return this.http.patch<KitchenOrderDto>(`${this.base}/kitchen/orders/${id}/status`, { status });
  }

  getExpiringProducts(days = 30): Observable<ExpiringProductDto[]> {
    return this.http.get<ExpiringProductDto[]>(`${this.base}/inventory/expiring`, {
      params: { days },
    });
  }
}
