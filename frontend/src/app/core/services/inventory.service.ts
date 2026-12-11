import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreatePurchaseRequest,
  LowStockProductDto,
  PurchaseDto,
  SaveSupplierRequest,
  StockAdjustmentRequest,
  StockLedgerDto,
  SupplierDto,
} from '../models/inventory.models';

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // Suppliers
  getSuppliers(activeOnly = false): Observable<SupplierDto[]> {
    return this.http.get<SupplierDto[]>(`${this.base}/suppliers`, {
      params: { activeOnly },
    });
  }

  createSupplier(payload: SaveSupplierRequest): Observable<SupplierDto> {
    return this.http.post<SupplierDto>(`${this.base}/suppliers`, payload);
  }

  updateSupplier(id: string, payload: SaveSupplierRequest): Observable<SupplierDto> {
    return this.http.put<SupplierDto>(`${this.base}/suppliers/${id}`, payload);
  }

  deleteSupplier(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/suppliers/${id}`);
  }

  // Purchases (GRN)
  getPurchases(take = 50): Observable<PurchaseDto[]> {
    return this.http.get<PurchaseDto[]>(`${this.base}/purchases`, {
      params: { take },
    });
  }

  createPurchase(payload: CreatePurchaseRequest): Observable<PurchaseDto> {
    return this.http.post<PurchaseDto>(`${this.base}/purchases`, payload);
  }

  // Inventory & Stock Ledger
  getStockLedger(productId?: string, take = 100): Observable<StockLedgerDto[]> {
    let params = new HttpParams().set('take', take);
    if (productId) params = params.set('productId', productId);
    return this.http.get<StockLedgerDto[]>(`${this.base}/inventory/ledger`, { params });
  }

  getLowStock(): Observable<LowStockProductDto[]> {
    return this.http.get<LowStockProductDto[]>(`${this.base}/inventory/low-stock`);
  }

  adjustStock(payload: StockAdjustmentRequest): Observable<StockLedgerDto> {
    return this.http.post<StockLedgerDto>(`${this.base}/inventory/adjust`, payload);
  }
}
