export interface CategoryDto {
  id: string;
  name: string;
  description?: string | null;
  isActive: boolean;
}

export interface SaveCategoryRequest {
  name: string;
  description?: string | null;
  isActive: boolean;
}

export interface UnitDto {
  id: string;
  name: string;
  shortName: string;
  isActive: boolean;
}

export interface SaveUnitRequest {
  name: string;
  shortName: string;
  isActive: boolean;
}

export interface ProductDto {
  id: string;
  name: string;
  sku: string;
  primaryBarcode: string;
  description?: string | null;
  categoryId: string;
  categoryName: string;
  unitId: string;
  unitShortName: string;
  costPrice: number;
  sellingPrice: number;
  taxRatePercent: number;
  stockQuantity: number;
  reorderLevel: number;
  batchNumber?: string | null;
  expiryDateUtc?: string | null;
  isActive: boolean;
  additionalBarcodes: string[];
}

export interface SaveProductRequest {
  name: string;
  sku: string;
  primaryBarcode: string;
  description?: string | null;
  categoryId: string;
  unitId: string;
  costPrice: number;
  sellingPrice: number;
  taxRatePercent: number;
  stockQuantity: number;
  reorderLevel: number;
  isActive: boolean;
  additionalBarcodes?: string[];
  batchNumber?: string | null;
  expiryDateUtc?: string | null;
}
