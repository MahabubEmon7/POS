import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CategoryDto,
  ProductDto,
  SaveCategoryRequest,
  SaveProductRequest,
  SaveUnitRequest,
  UnitDto,
} from '../models/catalog.models';

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // Categories
  getCategories(activeOnly = false): Observable<CategoryDto[]> {
    return this.http.get<CategoryDto[]>(`${this.base}/categories`, {
      params: { activeOnly },
    });
  }

  createCategory(payload: SaveCategoryRequest): Observable<CategoryDto> {
    return this.http.post<CategoryDto>(`${this.base}/categories`, payload);
  }

  updateCategory(id: string, payload: SaveCategoryRequest): Observable<CategoryDto> {
    return this.http.put<CategoryDto>(`${this.base}/categories/${id}`, payload);
  }

  deleteCategory(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/categories/${id}`);
  }

  // Units
  getUnits(activeOnly = false): Observable<UnitDto[]> {
    return this.http.get<UnitDto[]>(`${this.base}/units`, {
      params: { activeOnly },
    });
  }

  createUnit(payload: SaveUnitRequest): Observable<UnitDto> {
    return this.http.post<UnitDto>(`${this.base}/units`, payload);
  }

  updateUnit(id: string, payload: SaveUnitRequest): Observable<UnitDto> {
    return this.http.put<UnitDto>(`${this.base}/units/${id}`, payload);
  }

  deleteUnit(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/units/${id}`);
  }

  // Products
  searchProducts(query?: string, categoryId?: string): Observable<ProductDto[]> {
    let params = new HttpParams();
    if (query?.trim()) params = params.set('query', query.trim());
    if (categoryId) params = params.set('categoryId', categoryId);
    return this.http.get<ProductDto[]>(`${this.base}/products`, { params });
  }

  getProductByBarcode(barcode: string): Observable<ProductDto> {
    return this.http.get<ProductDto>(
      `${this.base}/products/barcode/${encodeURIComponent(barcode.trim())}`
    );
  }

  createProduct(payload: SaveProductRequest): Observable<ProductDto> {
    return this.http.post<ProductDto>(`${this.base}/products`, payload);
  }

  updateProduct(id: string, payload: SaveProductRequest): Observable<ProductDto> {
    return this.http.put<ProductDto>(`${this.base}/products/${id}`, payload);
  }

  deleteProduct(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/products/${id}`);
  }
}
