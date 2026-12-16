import { Component, ElementRef, input, output, signal, viewChild } from '@angular/core';

/** Message input: Enter sends, Shift+Enter = new line, grows with the text. */
@Component({
  selector: 'app-composer',
  template: `
    <form class="composer" (submit)="submit($event)">
      <textarea
        #box
        rows="1"
        dir="auto"
        [placeholder]="placeholder()"
        [disabled]="disabled()"
        [value]="text()"
        (input)="onInput(box)"
        (keydown.enter)="onEnter($any($event))"
        maxlength="4000"
      ></textarea>
      <button type="submit" class="btn btn-primary send" [disabled]="disabled() || busy() || !text().trim()" aria-label="Send">
        @if (busy()) { <span class="spinner"></span> } @else {
          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M22 2 11 13"/><path d="M22 2 15 22l-4-9-9-4 20-7z"/></svg>
        }
      </button>
    </form>
  `,
  styles: `
    .composer { display: flex; gap: 10px; align-items: flex-end; padding: 14px 18px; border-top: 1px solid var(--gray-200); background: #fff; }
    textarea {
      flex: 1; resize: none; max-height: 160px; min-height: 44px;
      padding: 11px 14px; border-radius: 12px; border: 1px solid var(--gray-300);
      font: inherit; font-size: 14.5px; line-height: 1.45; background: var(--gray-50); transition: border .15s, background .15s;
    }
    textarea:focus { outline: none; border-color: var(--brand-500); background: #fff; box-shadow: 0 0 0 3px var(--brand-100); }
    textarea:disabled { opacity: .6; cursor: not-allowed; }
    .send { height: 44px; width: 44px; padding: 0; border-radius: 12px; flex: none; }
    @media (max-width: 600px) {
      .composer { padding: 10px 12px; padding-bottom: max(10px, env(safe-area-inset-bottom)); gap: 8px; }
      textarea { font-size: 16px; } /* 16px stops iOS from zooming in on focus */
    }
  `,
})
export class Composer {
  readonly placeholder = input('Type your message…');
  readonly disabled = input(false);
  readonly busy = input(false);
  readonly send = output<string>();

  protected readonly text = signal('');
  private readonly box = viewChild.required<ElementRef<HTMLTextAreaElement>>('box');

  onInput(el: HTMLTextAreaElement) {
    this.text.set(el.value);
    el.style.height = 'auto';
    el.style.height = `${el.scrollHeight}px`;
  }

  onEnter(event: KeyboardEvent) {
    if (event.shiftKey) return;
    event.preventDefault();
    this.submit();
  }

  submit(event?: Event) {
    event?.preventDefault();
    const value = this.text().trim();
    if (!value || this.disabled() || this.busy()) return;
    this.send.emit(value);
    this.clear();
  }

  clear() {
    this.text.set('');
    const el = this.box().nativeElement;
    el.value = '';
    el.style.height = 'auto';
    el.focus();
  }

  focus() {
    this.box().nativeElement.focus();
  }
}
