export interface SupplierDto {
  id: string;
  name: string;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  isActive: boolean;
}

export interface SaveSupplierRequest {
  name: string;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  isActive: boolean;
}

export interface PurchaseItemDto {
  id: string;
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  unitCost: number;
  lineTotal: number;
}

export interface PurchaseDto {
  id: string;
  purchaseNumber: string;
  supplierId: string;
  supplierName: string;
  purchaseDateUtc: string;
  subTotal: number;
  discountAmount: number;
  totalAmount: number;
  paidAmount: number;
  notes?: string | null;
  receivedByName: string;
  items: PurchaseItemDto[];
}

export interface CreatePurchaseRequest {
  supplierId: string;
  discountAmount: number;
  paidAmount: number;
  notes?: string | null;
  items: { productId: string; quantity: number; unitCost: number }[];
}

export interface StockLedgerDto {
  id: string;
  productId: string;
  productName: string;
  sku: string;
  movementType: string;
  quantityChange: number;
  balanceAfter: number;
  unitCost: number;
  referenceType: string;
  referenceNumber?: string | null;
  notes?: string | null;
  createdByName: string;
  createdAtUtc: string;
}

export interface StockAdjustmentRequest {
  productId: string;
  isIncrease: boolean;
  quantity: number;
  reason: string;
  notes?: string | null;
}

export interface LowStockProductDto {
  id: string;
  name: string;
  sku: string;
  primaryBarcode: string;
  categoryName: string;
  unitShortName: string;
  stockQuantity: number;
  reorderLevel: number;
}
