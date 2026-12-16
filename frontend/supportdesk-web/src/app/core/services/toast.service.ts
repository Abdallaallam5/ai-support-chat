import { Injectable, signal } from '@angular/core';

export type ToastType = 'success' | 'error' | 'info';

export interface Toast {
  id: number;
  type: ToastType;
  text: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private nextId = 1;
  readonly toasts = signal<Toast[]>([]);

  success(text: string) { this.show('success', text); }
  error(text: string) { this.show('error', text, 6000); }
  info(text: string) { this.show('info', text); }

  dismiss(id: number) {
    this.toasts.update(list => list.filter(t => t.id !== id));
  }

  private show(type: ToastType, text: string, duration = 3500) {
    const id = this.nextId++;
    this.toasts.update(list => [...list.slice(-3), { id, type, text }]);
    setTimeout(() => this.dismiss(id), duration);
  }
}
