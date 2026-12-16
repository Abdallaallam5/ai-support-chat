import { Component, ElementRef, effect, input, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Message } from '../../core/models';
import { FormatMessagePipe, InitialsPipe } from '../pipes/pipes';

/**
 * Renders the messages of one conversation.
 * perspective = 'customer' -> customer messages on the right.
 * perspective = 'support'  -> AI / admin messages on the right (admin dashboard).
 */
@Component({
  selector: 'app-message-thread',
  imports: [DatePipe, FormatMessagePipe, InitialsPipe],
  template: `
    <div class="thread" #scroller>
      @for (m of messages(); track m.id) {
        @if (m.senderType === 'System') {
          <div class="system"><span>{{ m.content }}</span></div>
        } @else {
          <div class="row" [class.mine]="isMine(m)">
            <div class="avatar" [class]="'avatar avatar--' + m.senderType">
              @if (m.senderType === 'Ai') { AI } @else { {{ m.senderName | initials }} }
            </div>
            <div class="bubble" [class]="'bubble bubble--' + m.senderType">
              <div class="meta">
                <strong>{{ senderLabel(m) }}</strong>
                <span>{{ m.createdAt | date: 'shortTime' }}</span>
              </div>
              <div class="text" dir="auto" [innerHTML]="m.content | formatMessage"></div>
            </div>
          </div>
        }
      } @empty {
        <ng-content />
      }

      @if (typing()) {
        <div class="row">
          <div class="avatar avatar--Ai">AI</div>
          <div class="bubble bubble--Ai typing" aria-label="Assistant is typing">
            <span></span><span></span><span></span>
          </div>
        </div>
      }
    </div>
  `,
  styles: `
    :host { display: block; min-height: 0; flex: 1; }
    .thread { height: 100%; overflow-y: auto; padding: 24px; display: flex; flex-direction: column; gap: 14px; scroll-behavior: smooth; }
    .row { display: flex; gap: 10px; align-items: flex-end; max-width: 78%; }
    .row.mine { margin-left: auto; flex-direction: row-reverse; }
    .avatar {
      flex: none; width: 32px; height: 32px; border-radius: 50%;
      display: grid; place-items: center; font-size: 11px; font-weight: 700; color: #fff;
    }
    .avatar--Customer { background: var(--gray-500); }
    .avatar--Ai { background: linear-gradient(135deg, var(--brand-500), var(--brand-700)); }
    .avatar--Admin { background: var(--green-600); }
    .bubble { padding: 10px 14px; border-radius: 16px; background: #fff; border: 1px solid var(--gray-200); box-shadow: var(--shadow-xs); min-width: 0; }
    .mine .bubble { background: var(--brand-600); border-color: var(--brand-600); color: #fff; border-bottom-right-radius: 4px; }
    .row:not(.mine) .bubble { border-bottom-left-radius: 4px; }
    .row:not(.mine) .bubble--Admin { border-color: var(--green-200); background: var(--green-50); }
    .mine .bubble--Admin { background: var(--green-600); border-color: var(--green-600); }
    .meta { display: flex; gap: 10px; align-items: baseline; font-size: 11.5px; margin-bottom: 3px; opacity: .75; }
    .meta strong { font-weight: 600; }
    .text { white-space: pre-wrap; word-break: break-word; line-height: 1.55; font-size: 14.5px; }
    .text :is(code) { background: rgb(0 0 0 / .07); padding: 1px 5px; border-radius: 4px; font-size: 13px; }
    .system { text-align: center; }
    .system span { display: inline-block; font-size: 12px; color: var(--gray-500); background: var(--gray-100); padding: 4px 12px; border-radius: 999px; }
    .typing { display: flex; gap: 4px; padding: 14px 16px; }
    .typing span { width: 7px; height: 7px; border-radius: 50%; background: var(--gray-400); animation: blink 1.2s infinite; }
    .typing span:nth-child(2) { animation-delay: .2s; }
    .typing span:nth-child(3) { animation-delay: .4s; }
    @media (max-width: 600px) {
      .thread { padding: 14px 12px; gap: 12px; }
      .row { max-width: 90%; gap: 8px; }
      .avatar { width: 28px; height: 28px; font-size: 10px; }
      .bubble { padding: 9px 12px; }
      .text { font-size: 14.5px; }
    }
    @keyframes blink { 0%, 80%, 100% { opacity: .25; transform: translateY(0); } 40% { opacity: 1; transform: translateY(-3px); } }
  `,
})
export class MessageThread {
  readonly messages = input.required<Message[]>();
  readonly perspective = input<'customer' | 'support'>('customer');
  readonly typing = input(false);

  private readonly scroller = viewChild.required<ElementRef<HTMLDivElement>>('scroller');

  constructor() {
    // Auto-scroll to the newest message whenever messages or typing change.
    effect(() => {
      this.messages();
      this.typing();
      queueMicrotask(() => {
        const el = this.scroller().nativeElement;
        el.scrollTop = el.scrollHeight;
      });
    });
  }

  isMine(m: Message): boolean {
    return this.perspective() === 'customer' ? m.senderType === 'Customer' : m.senderType !== 'Customer';
  }

  senderLabel(m: Message): string {
    switch (m.senderType) {
      case 'Ai': return 'Support Assistant';
      case 'Admin': return m.senderName ? `${m.senderName} · Support` : 'Support agent';
      default: return this.perspective() === 'customer' ? 'You' : (m.senderName ?? 'Customer');
    }
  }
}
