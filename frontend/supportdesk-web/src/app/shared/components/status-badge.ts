import { Component, computed, input } from '@angular/core';
import { ConversationStatus, STATUS_LABELS } from '../../core/models';

@Component({
  selector: 'app-status-badge',
  template: `<span class="badge" [class]="'badge badge--' + status()"><i></i>{{ label() }}</span>`,
  styles: `
    .badge {
      display: inline-flex; align-items: center; gap: 6px;
      padding: 3px 10px; border-radius: 999px;
      font-size: 12px; font-weight: 600; white-space: nowrap;
    }
    i { width: 7px; height: 7px; border-radius: 50%; background: currentColor; }
    .badge--AiActive    { background: var(--blue-50);  color: var(--blue-700); }
    .badge--NeedsReply  { background: var(--amber-50); color: var(--amber-700); }
    .badge--NeedsReply i { animation: pulse 1.4s infinite; }
    .badge--HumanActive { background: var(--green-50); color: var(--green-700); }
    .badge--Ended       { background: var(--gray-100); color: var(--gray-600); }
    @keyframes pulse { 50% { opacity: .3; } }
  `,
})
export class StatusBadge {
  readonly status = input.required<ConversationStatus>();
  readonly label = computed(() => STATUS_LABELS[this.status()]);
}
