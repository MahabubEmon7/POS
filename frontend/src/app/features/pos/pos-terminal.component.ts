import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ProductDto } from '../../core/models/catalog.models';
import { CustomerDto } from '../../core/models/part6.models';
import {
  CheckoutPaymentRequest,
  HoldCartDto,
  SalesInvoiceDto,
  ShiftDto,
} from '../../core/models/pos.models';
import { CatalogService } from '../../core/services/catalog.service';
import { EnterpriseService } from '../../core/services/enterprise.service';
import { OfflineQueueService } from '../../core/services/offline-queue.service';
import { Part6Service } from '../../core/services/part6.service';
import { PosService } from '../../core/services/pos.service';
import { ThermalPrintService } from '../../core/services/thermal-print.service';

export interface CartLine {
  productId: string;
  productName: string;
  sku: string;
  primaryBarcode: string;
  unitPrice: number;
  taxRatePercent: number;
  stockQuantity: number;
  quantity: number;
  discountAmount: number;
}

@Component({
  selector: 'app-pos-terminal',
  imports: [FormsModule, DecimalPipe, DatePipe],
  templateUrl: './pos-terminal.component.html',
  styleUrl: './pos-terminal.component.scss',
})
export class PosTerminalComponent implements OnInit {
  private readonly posService = inject(PosService);
  private readonly catalogService = inject(CatalogService);
  private readonly part6Service = inject(Part6Service);
  private readonly enterpriseService = inject(EnterpriseService);
  readonly offlineQueue = inject(OfflineQueueService);
  private readonly thermalPrint = inject(ThermalPrintService);

  // Shift state
  readonly currentShift = signal<ShiftDto | null>(null);
  readonly shiftLoading = signal(true);
  counterName = 'Counter-1';
  openingCash = 0;
  readonly showCloseShiftModal = signal(false);
  closingCash = 0;
  closeNotes = '';

  // Catalog & Barcode
  barcodeInput = '';
  productSearch = '';
  readonly products = signal<ProductDto[]>([]);
  readonly filteredProducts = computed(() => {
    const q = this.productSearch.trim().toLowerCase();
    const list = this.products();
    if (!q) return list.slice(0, 24);
    return list
      .filter(
        (p) =>
          p.name.toLowerCase().includes(q) ||
          p.sku.toLowerCase().includes(q) ||
          p.primaryBarcode.toLowerCase().includes(q)
      )
      .slice(0, 24);
  });

  // Cart
  readonly cart = signal<CartLine[]>([]);
  readonly customers = signal<CustomerDto[]>([]);
  selectedCustomerId = '';
  customerName = '';
  customerPhone = '';
  billDiscount = 0;
  promoCodeInput = '';
  readonly appliedPromo = signal<{ code: string; discountAmount: number } | null>(null);
  loyaltyPointsToRedeem = 0;
  readonly kotMessage = signal<string | null>(null);

  // Split payments
  readonly payments = signal<CheckoutPaymentRequest[]>([
    { method: 'Cash', amount: 0, reference: '' },
  ]);

  // Hold / Recall (Redis)
  readonly heldCarts = signal<HoldCartDto[]>([]);
  readonly showHoldModal = signal(false);

  // Receipt
  readonly lastInvoice = signal<SalesInvoiceDto | null>(null);
  readonly showReceiptModal = signal(false);

  // UI feedback
  readonly isProcessing = signal(false);
  readonly errorMessage = signal<string | null>(null);

  // Computed totals
  readonly subTotal = computed(() =>
    this.cart().reduce((sum, item) => sum + item.unitPrice * item.quantity, 0)
  );

  readonly taxTotal = computed(() =>
    this.cart().reduce((sum, item) => {
      const taxable = Math.max(0, item.unitPrice * item.quantity - item.discountAmount);
      return sum + Math.round(taxable * (item.taxRatePercent / 100) * 100) / 100;
    }, 0)
  );

  readonly grandTotal = computed(() => {
    const itemDiscounts = this.cart().reduce((sum, i) => sum + i.discountAmount, 0);
    const promoDisc = this.appliedPromo()?.discountAmount ?? 0;
    const loyaltyDisc = Number(this.loyaltyPointsToRedeem || 0);
    return Math.max(
      0,
      Math.round((this.subTotal() - itemDiscounts - Number(this.billDiscount || 0) - promoDisc - loyaltyDisc + this.taxTotal()) * 100) / 100
    );
  });

  readonly selectedCustomer = computed(() =>
    this.customers().find((c) => c.id === this.selectedCustomerId) ?? null
  );

  readonly totalPaid = computed(() =>
    this.payments().reduce((sum, p) => sum + Number(p.amount || 0), 0)
  );

  readonly changeAmount = computed(() =>
    Math.max(0, Math.round((this.totalPaid() - this.grandTotal()) * 100) / 100)
  );

  ngOnInit(): void {
    this.loadShift();
    this.loadProducts();
    this.loadHeldCarts();
    this.part6Service.getCustomers(true).subscribe({ next: (c) => this.customers.set(c) });
  }

  loadShift(): void {
    this.shiftLoading.set(true);
    this.posService.getCurrentShift().subscribe({
      next: (s) => {
        this.currentShift.set(s);
        this.shiftLoading.set(false);
      },
      error: () => {
        this.currentShift.set(null);
        this.shiftLoading.set(false);
      },
    });
  }

  loadProducts(): void {
    this.catalogService.searchProducts(undefined, undefined).subscribe({
      next: (list) => this.products.set(list.filter((p) => p.isActive)),
    });
  }

  loadHeldCarts(): void {
    this.posService.getHeldCarts().subscribe({
      next: (list) => this.heldCarts.set(list),
    });
  }

  openShift(): void {
    this.errorMessage.set(null);
    this.posService
      .openShift({
        counterName: this.counterName || 'Counter-1',
        openingCash: Number(this.openingCash || 0),
      })
      .subscribe({
        next: (s) => this.currentShift.set(s),
        error: (err) => this.errorMessage.set(err?.error?.message ?? 'Failed to open shift.'),
      });
  }

  openCloseShiftModal(): void {
    this.posService.getCurrentShift().subscribe({
      next: (s) => {
        this.currentShift.set(s);
        this.closingCash = s?.expectedCash ?? 0;
        this.closeNotes = '';
        this.showCloseShiftModal.set(true);
      },
    });
  }

  confirmCloseShift(): void {
    this.posService
      .closeShift({
        closingCash: Number(this.closingCash || 0),
        notes: this.closeNotes || null,
      })
      .subscribe({
        next: () => {
          this.showCloseShiftModal.set(false);
          this.currentShift.set(null);
          this.clearCart();
        },
        error: (err) => this.errorMessage.set(err?.error?.message ?? 'Failed to close shift.'),
      });
  }

  scanBarcode(): void {
    const code = this.barcodeInput.trim();
    if (!code) return;

    this.errorMessage.set(null);
    this.catalogService.getProductByBarcode(code).subscribe({
      next: (product) => {
        this.addProductToCart(product);
        this.barcodeInput = '';
      },
      error: (err) => {
        this.errorMessage.set(err?.error?.message ?? `Barcode '${code}' not found.`);
        this.barcodeInput = '';
      },
    });
  }

  addProductToCart(product: ProductDto): void {
    this.errorMessage.set(null);
    if (product.stockQuantity <= 0) {
      this.errorMessage.set(`'${product.name}' is out of stock!`);
      return;
    }

    const existing = this.cart().find((c) => c.productId === product.id);
    if (existing) {
      if (existing.quantity + 1 > product.stockQuantity) {
        this.errorMessage.set(`Only ${product.stockQuantity} in stock for '${product.name}'.`);
        return;
      }
      this.cart.update((lines) =>
        lines.map((l) =>
          l.productId === product.id ? { ...l, quantity: l.quantity + 1 } : l
        )
      );
    } else {
      this.cart.update((lines) => [
        ...lines,
        {
          productId: product.id,
          productName: product.name,
          sku: product.sku,
          primaryBarcode: product.primaryBarcode,
          unitPrice: product.sellingPrice,
          taxRatePercent: product.taxRatePercent,
          stockQuantity: product.stockQuantity,
          quantity: 1,
          discountAmount: 0,
        },
      ]);
    }

    this.syncSinglePaymentIfExact();
  }

  updateQty(productId: string, delta: number): void {
    this.errorMessage.set(null);
    this.cart.update((lines) =>
      lines
        .map((l) => {
          if (l.productId !== productId) return l;
          const nextQty = l.quantity + delta;
          if (nextQty <= 0) return null;
          if (nextQty > l.stockQuantity) {
            this.errorMessage.set(`Max stock is ${l.stockQuantity} for '${l.productName}'.`);
            return l;
          }
          return { ...l, quantity: nextQty };
        })
        .filter((x): x is CartLine => x !== null)
    );
    this.syncSinglePaymentIfExact();
  }

  removeLine(productId: string): void {
    this.cart.update((lines) => lines.filter((l) => l.productId !== productId));
    this.syncSinglePaymentIfExact();
  }

  clearCart(): void {
    this.cart.set([]);
    this.selectedCustomerId = '';
    this.customerName = '';
    this.customerPhone = '';
    this.billDiscount = 0;
    this.promoCodeInput = '';
    this.appliedPromo.set(null);
    this.loyaltyPointsToRedeem = 0;
    this.kotMessage.set(null);
    this.payments.set([{ method: 'Cash', amount: 0, reference: '' }]);
  }

  applyPromo(): void {
    if (!this.promoCodeInput.trim()) return;
    this.errorMessage.set(null);
    this.enterpriseService.validatePromo(this.promoCodeInput, this.subTotal()).subscribe({
      next: (res) => {
        this.appliedPromo.set({ code: res.code, discountAmount: res.discountAmount });
        this.syncSinglePaymentIfExact();
      },
      error: (err) => {
        this.appliedPromo.set(null);
        this.errorMessage.set(err?.error?.message ?? 'Invalid promo code.');
      },
    });
  }

  sendToKitchen(): void {
    if (this.cart().length === 0) return;
    const tableNumber = prompt('Table # / Order label (e.g. Table-4 or Takeaway):', 'Takeaway') ?? 'Takeaway';
    this.enterpriseService
      .createKitchenOrder({
        tableNumber,
        items: this.cart().map((c) => ({
          productId: c.productId,
          productName: c.productName,
          quantity: c.quantity,
        })),
      })
      .subscribe({
        next: (kot) => this.kotMessage.set(`Sent to Kitchen: ${kot.orderNumber} (${kot.tableNumber})`),
        error: (err) => this.errorMessage.set(err?.error?.message ?? 'Failed to send KOT.'),
      });
  }

  addPaymentRow(): void {
    const remaining = Math.max(0, Math.round((this.grandTotal() - this.totalPaid()) * 100) / 100);
    this.payments.update((rows) => [
      ...rows,
      { method: 'Bkash', amount: remaining, reference: '' },
    ]);
  }

  removePaymentRow(index: number): void {
    if (this.payments().length === 1) return;
    this.payments.update((rows) => rows.filter((_, i) => i !== index));
  }

  fillExactCash(): void {
    this.payments.set([{ method: 'Cash', amount: this.grandTotal(), reference: '' }]);
  }

  private syncSinglePaymentIfExact(): void {
    if (this.payments().length === 1) {
      this.payments.update((rows) => [{ ...rows[0], amount: this.grandTotal() }]);
    }
  }

  holdCurrentCart(): void {
    if (this.cart().length === 0) return;
    const label = prompt('Enter a label for this held cart (optional):') ?? '';

    this.posService
      .holdCart({
        label: label || null,
        customerName: this.customerName || null,
        discountAmount: Number(this.billDiscount || 0),
        items: this.cart().map((c) => ({
          productId: c.productId,
          productName: c.productName,
          sku: c.sku,
          primaryBarcode: c.primaryBarcode,
          unitPrice: c.unitPrice,
          taxRatePercent: c.taxRatePercent,
          quantity: c.quantity,
          discountAmount: c.discountAmount,
        })),
      })
      .subscribe({
        next: () => {
          this.clearCart();
          this.loadHeldCarts();
        },
        error: (err) => this.errorMessage.set(err?.error?.message ?? 'Failed to hold cart.'),
      });
  }

  recallCart(held: HoldCartDto): void {
    this.cart.set(
      held.items.map((i) => ({
        productId: i.productId,
        productName: i.productName,
        sku: i.sku,
        primaryBarcode: i.primaryBarcode,
        unitPrice: i.unitPrice,
        taxRatePercent: i.taxRatePercent,
        stockQuantity: 999999,
        quantity: i.quantity,
        discountAmount: i.discountAmount,
      }))
    );
    this.customerName = held.customerName ?? '';
    this.billDiscount = held.discountAmount;
    this.syncSinglePaymentIfExact();
    this.showHoldModal.set(false);

    this.posService.deleteHeldCart(held.holdId).subscribe({
      next: () => this.loadHeldCarts(),
    });
  }

  discardHeldCart(holdId: string): void {
    this.posService.deleteHeldCart(holdId).subscribe({
      next: () => this.loadHeldCarts(),
    });
  }

  completeCheckout(): void {
    if (this.cart().length === 0) {
      this.errorMessage.set('Cart is empty.');
      return;
    }

    const validPayments = this.payments().filter((p) => Number(p.amount) > 0);
    if (validPayments.length === 0 && !this.selectedCustomerId) {
      this.errorMessage.set('Enter payment amount or select a registered customer for due sale.');
      return;
    }

    if (this.totalPaid() < this.grandTotal() && !this.selectedCustomerId) {
      this.errorMessage.set('Paid amount is less than total.');
      return;
    }

    const payload = {
      customerId: this.selectedCustomerId || null,
      customerName: this.selectedCustomer()?.name ?? (this.customerName || null),
      customerPhone: this.selectedCustomer()?.phone ?? (this.customerPhone || null),
      discountAmount: Number(this.billDiscount || 0),
      promoCode: this.appliedPromo()?.code ?? null,
      loyaltyPointsToRedeem: Number(this.loyaltyPointsToRedeem || 0),
      notes: null,
      items: this.cart().map((c) => ({
        productId: c.productId,
        quantity: c.quantity,
        discountAmount: c.discountAmount,
      })),
      payments: validPayments.map((p) => ({
        method: p.method,
        amount: Number(p.amount),
        reference: p.reference || null,
      })),
    };

    if (!this.offlineQueue.isOnline()) {
      this.offlineQueue.enqueue(payload).then((queued) => {
        this.clearCart();
        this.errorMessage.set(
          `Offline: Bill queued (${queued.localId}). Will auto-sync when internet returns.`
        );
      });
      return;
    }

    this.isProcessing.set(true);
    this.errorMessage.set(null);

    this.posService.checkout(payload).subscribe({
      next: (invoice) => {
        this.isProcessing.set(false);
        this.lastInvoice.set(invoice);
        this.showReceiptModal.set(true);
        this.clearCart();
        this.loadProducts();
        this.loadShift();
        this.part6Service.getCustomers(true).subscribe({ next: (c) => this.customers.set(c) });
      },
      error: (err) => {
        this.isProcessing.set(false);
        if (err?.status === 0) {
          this.offlineQueue.enqueue(payload).then((queued) => {
            this.clearCart();
            this.errorMessage.set(
              `Network unreachable: Bill queued (${queued.localId}) in IndexedDB for auto-sync.`
            );
          });
          return;
        }
        this.errorMessage.set(err?.error?.message ?? 'Checkout failed.');
      },
    });
  }

  printReceipt(): void {
    window.print();
  }

  async printSilentEscPos(): Promise<void> {
    const inv = this.lastInvoice();
    if (!inv) return;
    await this.thermalPrint.printSilent(inv, true);
  }

  lookupCustomerByPhone(): void {
    const phone = this.customerPhone.trim();
    if (!phone) return;
    this.part6Service.getCustomerByPhone(phone).subscribe({
      next: (cust) => {
        this.selectedCustomerId = cust.id;
        this.customerName = cust.name;
        if (!this.customers().some((c) => c.id === cust.id)) {
          this.customers.update((list) => [...list, cust]);
        }
      },
      error: () => {
        this.selectedCustomerId = '';
      },
    });
  }

  sendWhatsAppReceipt(): void {
    const inv = this.lastInvoice();
    if (!inv?.customerPhone) return;
    let digits = inv.customerPhone.replace(/\D/g, '');
    if (digits.startsWith('01')) {
      digits = `88${digits}`;
    }
    const text = [
      `*${inv.branchName} - Receipt*`,
      `Invoice: ${inv.invoiceNumber}`,
      `Total: ${inv.totalAmount.toFixed(2)}`,
      `Paid: ${inv.paidAmount.toFixed(2)}`,
      inv.loyaltyPointsEarned ? `Loyalty Earned: +${inv.loyaltyPointsEarned} pts` : '',
      'Thank you for shopping with us!',
    ]
      .filter(Boolean)
      .join('\n');

    window.open(`https://wa.me/${digits}?text=${encodeURIComponent(text)}`, '_blank');
  }
}
