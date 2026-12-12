import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CheckoutRequest } from '../models/pos.models';

export interface QueuedCheckout {
  localId: string;
  queuedAtUtc: string;
  payload: CheckoutRequest;
}

const DB_NAME = 'pos-offline-db';
const STORE_NAME = 'pendingCheckouts';

@Injectable({ providedIn: 'root' })
export class OfflineQueueService {
  private readonly http = inject(HttpClient);

  readonly isOnline = signal(navigator.onLine);
  readonly queuedCount = signal(0);
  readonly isSyncing = signal(false);

  constructor() {
    window.addEventListener('online', () => {
      this.isOnline.set(true);
      this.syncAll();
    });
    window.addEventListener('offline', () => this.isOnline.set(false));
    this.refreshCount();
  }

  async enqueue(payload: CheckoutRequest): Promise<QueuedCheckout> {
    const item: QueuedCheckout = {
      localId: `OFFLINE-${Date.now()}`,
      queuedAtUtc: new Date().toISOString(),
      payload,
    };

    const db = await this.openDb();
    await new Promise<void>((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readwrite');
      tx.objectStore(STORE_NAME).put(item);
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });

    await this.refreshCount();
    return item;
  }

  async getAll(): Promise<QueuedCheckout[]> {
    const db = await this.openDb();
    return new Promise((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readonly');
      const req = tx.objectStore(STORE_NAME).getAll();
      req.onsuccess = () => resolve(req.result as QueuedCheckout[]);
      req.onerror = () => reject(req.error);
    });
  }

  async remove(localId: string): Promise<void> {
    const db = await this.openDb();
    await new Promise<void>((resolve, reject) => {
      const tx = db.transaction(STORE_NAME, 'readwrite');
      tx.objectStore(STORE_NAME).delete(localId);
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
    await this.refreshCount();
  }

  async syncAll(): Promise<{ synced: number; failed: number }> {
    if (!this.isOnline() || this.isSyncing()) {
      return { synced: 0, failed: 0 };
    }

    const items = await this.getAll();
    if (items.length === 0) return { synced: 0, failed: 0 };

    this.isSyncing.set(true);
    let synced = 0;
    let failed = 0;

    for (const item of items) {
      try {
        await firstValueFrom(
          this.http.post(`${environment.apiUrl}/pos/checkout`, item.payload)
        );
        await this.remove(item.localId);
        synced++;
      } catch {
        failed++;
      }
    }

    this.isSyncing.set(false);
    await this.refreshCount();
    return { synced, failed };
  }

  async refreshCount(): Promise<void> {
    try {
      const all = await this.getAll();
      this.queuedCount.set(all.length);
    } catch {
      this.queuedCount.set(0);
    }
  }

  private openDb(): Promise<IDBDatabase> {
    return new Promise((resolve, reject) => {
      const req = indexedDB.open(DB_NAME, 1);
      req.onupgradeneeded = () => {
        const db = req.result;
        if (!db.objectStoreNames.contains(STORE_NAME)) {
          db.createObjectStore(STORE_NAME, { keyPath: 'localId' });
        }
      };
      req.onsuccess = () => resolve(req.result);
      req.onerror = () => reject(req.error);
    });
  }
}
