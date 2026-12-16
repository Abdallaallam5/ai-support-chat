import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { RealtimeService } from './core/services/realtime.service';
import { ToastContainer } from './shared/components/toast-container';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, ToastContainer],
  template: `<router-outlet /><app-toast-container />`,
})
export class App {
  // Created once at startup: connects to SignalR automatically after login.
  private readonly realtime = inject(RealtimeService);
}
