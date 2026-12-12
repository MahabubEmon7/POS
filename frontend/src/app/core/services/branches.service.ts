import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface BranchDto {
  id: string;
  name: string;
  code: string;
  address?: string | null;
  phone?: string | null;
  isActive: boolean;
}

export interface SaveBranchRequest {
  name: string;
  code: string;
  address?: string | null;
  phone?: string | null;
  isActive: boolean;
}

export interface StockTransferRequest {
  productId: string;
  fromBranchId: string;
  toBranchId: string;
  quantity: number;
  notes?: string | null;
}

@Injectable({ providedIn: 'root' })
export class BranchesService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  getBranches(): Observable<BranchDto[]> {
    return this.http.get<BranchDto[]>(`${this.base}/branches`);
  }

  createBranch(payload: SaveBranchRequest): Observable<BranchDto> {
    return this.http.post<BranchDto>(`${this.base}/branches`, payload);
  }

  updateBranch(id: string, payload: SaveBranchRequest): Observable<BranchDto> {
    return this.http.put<BranchDto>(`${this.base}/branches/${id}`, payload);
  }

  deleteBranch(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/branches/${id}`);
  }

  transferStock(payload: StockTransferRequest): Observable<{ referenceNumber: string; message: string }> {
    return this.http.post<{ referenceNumber: string; message: string }>(
      `${this.base}/inventory/transfer`,
      payload
    );
  }
}
