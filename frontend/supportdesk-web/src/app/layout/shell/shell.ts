import { Component, computed, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { RealtimeService } from '../../core/services/realtime.service';
import { InitialsPipe } from '../../shared/pipes/pipes';
import { Logo } from '../../shared/components/logo';

/** Top bar (logo, live connection status, user menu) + the page below it. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, InitialsPipe, Logo],
  template: `
    <header class="topbar">
      <div class="brand">
        <app-logo />
        <div>
          <strong>Acme</strong>
          <span>{{ auth.isAdmin() ? 'Support Dashboard' : 'Customer Support' }}</span>
        </div>
      </div>

      <div class="right">
        <span class="conn" [class]="'conn conn--' + realtime.state()" [title]="'Real-time: ' + realtime.state()">
          <i></i>{{ connectionLabel() }}
        </span>
        <div class="user">
          <div class="avatar">{{ auth.user()?.fullName | initials }}</div>
          <div class="who">
            <strong>{{ auth.user()?.fullName }}</strong>
            <span>{{ auth.user()?.role }}</span>
          </div>
        </div>
        <button class="btn btn-ghost" (click)="auth.logout()">Sign out</button>
      </div>
    </header>
    <main><router-outlet /></main>
  `,
  styles: `
    :host { display: flex; flex-direction: column; height: 100vh; height: 100dvh; }
    .topbar {
      height: 60px; flex: none; display: flex; align-items: center; justify-content: space-between;
      padding: 0 20px; background: #fff; border-bottom: 1px solid var(--gray-200);
    }
    .brand { display: flex; align-items: center; gap: 10px; }
    .brand div { display: flex; flex-direction: column; line-height: 1.2; }
    .brand strong { font-size: 15px; color: var(--gray-900); }
    .brand span { font-size: 12px; color: var(--gray-500); }
    .right { display: flex; align-items: center; gap: 16px; }
    .conn { display: inline-flex; align-items: center; gap: 6px; font-size: 12px; color: var(--gray-500); }
    .conn i { width: 8px; height: 8px; border-radius: 50%; background: var(--gray-400); }
    .conn--connected i { background: var(--green-600); box-shadow: 0 0 0 3px var(--green-50); }
    .conn--reconnecting i, .conn--connecting i { background: #f59e0b; }
    .conn--disconnected { color: var(--red-600); }
    .conn--disconnected i { background: var(--red-600); }
    .user { display: flex; align-items: center; gap: 10px; padding-left: 16px; border-left: 1px solid var(--gray-200); }
    .avatar { width: 34px; height: 34px; border-radius: 50%; background: var(--brand-100); color: var(--brand-700); display: grid; place-items: center; font-weight: 700; font-size: 12px; }
    .who { display: flex; flex-direction: column; line-height: 1.25; }
    .who strong { font-size: 13px; }
    .who span { font-size: 11.5px; color: var(--gray-500); }
    main { flex: 1; min-height: 0; }
    @media (max-width: 720px) { .who { display: none; } .conn { font-size: 0; gap: 0; } }
    @media (max-width: 600px) {
      .topbar { height: 56px; padding: 0 12px; }
      .right { gap: 10px; }
      .user { padding-left: 10px; }
      .avatar { width: 30px; height: 30px; font-size: 11px; }
      .btn { padding: 0 8px; }
    }
    @media (max-width: 360px) { .brand span { display: none; } }
  `,
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly realtime = inject(RealtimeService);

  protected readonly connectionLabel = computed(() => {
    switch (this.realtime.state()) {
      case 'connected': return 'Live';
      case 'connecting': return 'Connecting…';
      case 'reconnecting': return 'Reconnecting…';
      default: return 'Offline';
    }
  });
}
