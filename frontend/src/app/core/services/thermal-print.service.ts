import { Injectable } from '@angular/core';
import { SalesInvoiceDto } from '../models/pos.models';

/**
 * Silent ESC/POS thermal printer & cash drawer bridge.
 * Supports WebSerial (USB/COM thermal printers) or a local print agent at http://localhost:8181/print,
 * falling back gracefully to browser 80mm print if no hardware bridge is connected.
 */
@Injectable({ providedIn: 'root' })
export class ThermalPrintService {
  private serialPort: unknown = null;

  buildEscPosBytes(inv: SalesInvoiceDto, openDrawer = true): Uint8Array {
    const encoder = new TextEncoder();
    const lines: string[] = [
      '\x1B\x40', // ESC @ - Initialize printer
      '\x1B\x61\x01', // Center align
      `${inv.branchName}\n`,
      'Enterprise POS Receipt\n',
      `${inv.invoiceNumber}\n`,
      `${new Date(inv.soldAtUtc).toLocaleString()}\n`,
      `Cashier: ${inv.cashierName} (${inv.counterName})\n`,
      '--------------------------------\n',
      '\x1B\x61\x00', // Left align
    ];

    for (const item of inv.items) {
      lines.push(`${item.productName}\n`);
      lines.push(`  ${item.quantity} x ${item.unitPrice.toFixed(2)} = ${item.lineTotal.toFixed(2)}\n`);
    }

    lines.push('--------------------------------\n');
    lines.push(`SubTotal:       ${inv.subTotal.toFixed(2)}\n`);
    if (inv.discountAmount > 0) {
      lines.push(`Discount:      -${inv.discountAmount.toFixed(2)}\n`);
    }
    if (inv.taxAmount > 0) {
      lines.push(`VAT/Tax:        ${inv.taxAmount.toFixed(2)}\n`);
    }
    lines.push(`TOTAL:          ${inv.totalAmount.toFixed(2)}\n`);
    lines.push(`Paid:           ${inv.paidAmount.toFixed(2)}\n`);
    lines.push(`Change:         ${inv.changeAmount.toFixed(2)}\n`);
    lines.push('--------------------------------\n');
    lines.push('\x1B\x61\x01');
    lines.push('Thank you for shopping with us!\n\n\n');
    lines.push('\x1D\x56\x00'); // GS V 0 - Full cut

    if (openDrawer) {
      lines.push('\x1B\x70\x00\x19\xFA'); // ESC p 0 25 250 - Cash drawer kick
    }

    return encoder.encode(lines.join(''));
  }

  async printSilent(inv: SalesInvoiceDto, openDrawer = true): Promise<'serial' | 'bridge' | 'browser'> {
    const bytes = this.buildEscPosBytes(inv, openDrawer);

    // 1. Try WebSerial if already paired or supported
    const nav = navigator as Navigator & {
      serial?: { requestPort: () => Promise<{ open: (o: { baudRate: number }) => Promise<void>; writable: WritableStream }> };
    };

    if (this.serialPort && nav.serial) {
      try {
        const port = this.serialPort as { writable: WritableStream };
        const writer = port.writable.getWriter();
        await writer.write(bytes);
        writer.releaseLock();
        return 'serial';
      } catch {
        this.serialPort = null;
      }
    }

    // 2. Try local ESC/POS print agent (e.g., localhost:8181/print)
    try {
      const res = await fetch('http://localhost:8181/print', {
        method: 'POST',
        headers: { 'Content-Type': 'application/octet-stream' },
        body: new Blob([bytes.buffer as ArrayBuffer]),
      });
      if (res.ok) return 'bridge';
    } catch {
      // No local print agent running
    }

    // 3. Fallback to browser 80mm print dialog
    window.print();
    return 'browser';
  }
}
