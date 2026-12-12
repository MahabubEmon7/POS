export interface CustomerDto {
  id: string;
  name: string;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  creditLimit: number;
  currentDue: number;
  loyaltyPoints: number;
  isActive: boolean;
}

export interface SaveCustomerRequest {
  name: string;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  creditLimit: number;
  isActive: boolean;
}

export interface CollectDueRequest {
  amount: number;
  method: string;
  reference?: string | null;
  notes?: string | null;
}

export interface CustomerInvoiceSummaryDto {
  invoiceId: string;
  invoiceNumber: string;
  soldAtUtc: string;
  totalAmount: number;
  paidAmount: number;
  dueAmount: number;
  itemCount: number;
}

export interface CustomerHistoryDto {
  customer: CustomerDto;
  totalVisits: number;
  totalSpent: number;
  isVip: boolean;
  invoices: CustomerInvoiceSummaryDto[];
}

export interface SalesReturnItemDto {
  productId: string;
  productName: string;
  quantity: number;
  refundAmount: number;
}

export interface SalesReturnDto {
  id: string;
  returnNumber: string;
  salesInvoiceId: string;
  invoiceNumber: string;
  reason: string;
  totalRefundAmount: number;
  returnedAtUtc: string;
  processedByName: string;
  items: SalesReturnItemDto[];
}

export interface CreateSalesReturnRequest {
  salesInvoiceId: string;
  reason: string;
  items: { productId: string; quantity: number }[];
}

export interface DailySalesPointDto {
  date: string;
  invoiceCount: number;
  totalSales: number;
}

export interface MonthlySalesPointDto {
  year: number;
  month: number;
  monthLabel: string;
  invoiceCount: number;
  totalSales: number;
  estimatedProfit: number;
}

export interface TopProductDto {
  productId: string;
  productName: string;
  sku: string;
  quantitySold: number;
  revenue: number;
  currentStock: number;
  unitShortName: string;
}

export interface DashboardSummaryDto {
  todaySales: number;
  todayInvoices: number;
  periodSales: number;
  estimatedProfit?: number;
  periodEstimatedProfit: number;
  periodReturns: number;
  totalCustomerDue: number;
  lowStockCount: number;
  dailySales: DailySalesPointDto[];
  monthlySales: MonthlySalesPointDto[];
  topProducts: TopProductDto[];
}

export interface ZReportShiftDto {
  shiftId: string;
  counterName: string;
  cashierName: string;
  status: string;
  openedAtUtc: string;
  closedAtUtc?: string | null;
  openingCash: number;
  expectedCash: number;
  closingCash?: number | null;
  cashDifference?: number | null;
  invoiceCount: number;
  totalSales: number;
}
