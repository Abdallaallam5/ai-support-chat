import { Component, inject } from '@angular/core';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-toast-container',
  template: `
    <div class="toasts" aria-live="polite">
      @for (t of toast.toasts(); track t.id) {
        <div class="toast" [class]="'toast toast--' + t.type" (click)="toast.dismiss(t.id)">{{ t.text }}</div>
      }
    </div>
  `,
  styles: `
    .toasts { position: fixed; bottom: 20px; right: 20px; display: flex; flex-direction: column; gap: 8px; z-index: 1000; max-width: 380px; }
    .toast { padding: 12px 16px; border-radius: 10px; color: #fff; font-size: 14px; box-shadow: var(--shadow-lg); cursor: pointer; animation: in .2s ease-out; }
    .toast--success { background: var(--green-600); }
    .toast--error { background: var(--red-600); }
    .toast--info { background: var(--gray-800); }
    @media (max-width: 600px) { .toasts { left: 12px; right: 12px; bottom: 76px; max-width: none; } }
    @keyframes in { from { opacity: 0; transform: translateY(8px); } }
  `,
})
export class ToastContainer {
  protected readonly toast = inject(ToastService);
}
