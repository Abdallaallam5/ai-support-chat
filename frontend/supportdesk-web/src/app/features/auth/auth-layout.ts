import { Component, input } from '@angular/core';
import { Logo } from '../../shared/components/logo';

/** Two-column layout shared by the login and register pages. */
@Component({
  selector: 'app-auth-layout',
  imports: [Logo],
  template: `
    <div class="page">
      <aside class="hero">
        <div class="hero-brand"><app-logo [size]="40" /><span>Acme</span></div>
        <div class="hero-copy">
          <h1>Support that answers in seconds.</h1>
          <p>Get help with the Acme ERP, printers and technical issues from our AI assistant, and reach a support specialist whenever you need one.</p>
          <ul>
            <li><b>24/7</b> AI assistant for ERP & printing issues</li>
            <li><b>Human handoff</b> to a support specialist when needed</li>
            <li><b>Live</b> replies, no page refresh</li>
          </ul>
        </div>
        <small>© Acme</small>
      </aside>

      <section class="form-side">
        <div class="form-card">
          <div class="mobile-brand"><app-logo [size]="34" /><span>Acme Support</span></div>
          <h2>{{ heading() }}</h2>
          <p class="muted sub">{{ subheading() }}</p>
          <ng-content />
        </div>
      </section>
    </div>
  `,
  styles: `
    .page { display: grid; grid-template-columns: 1.05fr 1fr; min-height: 100vh; }
    .hero {
      background: radial-gradient(1200px 600px at -10% 110%, #1592c4 0%, transparent 60%), linear-gradient(160deg, #0a2e45, #0b5c85);
      color: #fff; padding: 40px 56px; display: flex; flex-direction: column; justify-content: space-between;
    }
    .hero-brand { display: flex; align-items: center; gap: 12px; font-size: 18px; font-weight: 700; }
    .hero-copy h1 { color: #fff; font-size: 38px; line-height: 1.15; max-width: 460px; letter-spacing: -.5px; }
    .hero-copy p { color: rgb(255 255 255 / .78); font-size: 16px; line-height: 1.6; max-width: 460px; margin: 18px 0 26px; }
    .hero-copy ul { list-style: none; padding: 0; margin: 0; display: grid; gap: 12px; }
    .hero-copy li { color: rgb(255 255 255 / .85); padding-left: 26px; position: relative; }
    .hero-copy li::before { content: '✓'; position: absolute; left: 0; color: #7dd3fc; font-weight: 700; }
    .hero-copy b { color: #fff; }
    .hero small { color: rgb(255 255 255 / .5); }
    .form-side { display: grid; place-items: center; padding: 32px; background: #fff; }
    .form-card { width: 100%; max-width: 380px; }
    .form-card h2 { font-size: 26px; letter-spacing: -.3px; }
    .sub { margin: 6px 0 28px; }
    .mobile-brand { display: none; }
    @media (max-width: 900px) {
      .page { grid-template-columns: 1fr; }
      .hero { display: none; }
      .form-side { place-items: start center; padding: 40px 20px; }
      .mobile-brand { display: flex; align-items: center; gap: 10px; font-weight: 700; font-size: 17px; margin-bottom: 28px; }
    }
  `,
})
export class AuthLayout {
  readonly heading = input.required<string>();
  readonly subheading = input('');
}
