export interface ShiftDto {
  id: string;
  branchId: string;
  counterName: string;
  cashierName: string;
  status: string;
  openedAtUtc: string;
  closedAtUtc?: string | null;
  openingCash: number;
  expectedCash: number;
  closingCash?: number | null;
  cashDifference?: number | null;
  notes?: string | null;
}

export interface OpenShiftRequest {
  counterName: string;
  openingCash: number;
  notes?: string | null;
}

export interface CloseShiftRequest {
  closingCash: number;
  notes?: string | null;
}

export interface CheckoutItemRequest {
  productId: string;
  quantity: number;
  discountAmount: number;
}

export interface CheckoutPaymentRequest {
  method: string;
  amount: number;
  reference?: string | null;
}

export interface CheckoutRequest {
  customerId?: string | null;
  customerName?: string | null;
  customerPhone?: string | null;
  discountAmount: number;
  promoCode?: string | null;
  loyaltyPointsToRedeem?: number;
  notes?: string | null;
  items: CheckoutItemRequest[];
  payments: CheckoutPaymentRequest[];
}

export interface SalesInvoiceItemDto {
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  taxRatePercent: number;
  taxAmount: number;
  discountAmount: number;
  lineTotal: number;
}

export interface PaymentDto {
  method: string;
  amount: number;
  reference?: string | null;
}

export interface SalesInvoiceDto {
  id: string;
  invoiceNumber: string;
  branchName: string;
  counterName: string;
  cashierName: string;
  customerName?: string | null;
  customerPhone?: string | null;
  soldAtUtc: string;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  paidAmount: number;
  dueAmount?: number;
  changeAmount: number;
  promoCode?: string | null;
  loyaltyPointsEarned?: number;
  loyaltyPointsRedeemed?: number;
  notes?: string | null;
  items: SalesInvoiceItemDto[];
  payments: PaymentDto[];
}

export interface HoldCartItem {
  productId: string;
  productName: string;
  sku: string;
  primaryBarcode: string;
  unitPrice: number;
  taxRatePercent: number;
  quantity: number;
  discountAmount: number;
}

export interface HoldCartRequest {
  label?: string | null;
  customerName?: string | null;
  discountAmount: number;
  items: HoldCartItem[];
}

export interface HoldCartDto {
  holdId: string;
  label: string;
  cashierName: string;
  customerName?: string | null;
  discountAmount: number;
  heldAtUtc: string;
  items: HoldCartItem[];
}
