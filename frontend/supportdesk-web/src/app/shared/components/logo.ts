import { Component, input } from '@angular/core';

/** Acme mark: a river wave inside a rounded square. */
@Component({
  selector: 'app-logo',
  template: `
    <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 40 40" aria-hidden="true">
      <defs>
        <linearGradient [attr.id]="gradientId" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0" stop-color="#1592c4" />
          <stop offset="1" stop-color="#0b5c85" />
        </linearGradient>
      </defs>
      <rect width="40" height="40" rx="11" [attr.fill]="'url(#' + gradientId + ')'" />
      <path d="M8 24c4-6 8-6 12 0s8 6 12 0" fill="none" stroke="#fff" stroke-width="3" stroke-linecap="round" />
      <path d="M8 16c4-6 8-6 12 0s8 6 12 0" fill="none" stroke="#fff" stroke-opacity=".55" stroke-width="3" stroke-linecap="round" />
    </svg>
  `,
  styles: `:host { display: inline-flex; }`,
})
export class Logo {
  private static nextId = 0;
  readonly size = input(34);
  /** Unique per instance: a hidden logo on the same page must not take the gradient with it. */
  protected readonly gradientId = `nt-logo-gradient-${Logo.nextId++}`;
}
