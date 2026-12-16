import { Routes } from '@angular/router';
import { guestGuard, homeRedirectGuard, roleGuard } from './core/guards/guards';
import { Shell } from './layout/shell/shell';

export const routes: Routes = [
  { path: '', pathMatch: 'full', canActivate: [homeRedirectGuard], children: [] },

  // Public pages
  { path: 'login', canActivate: [guestGuard], title: 'Sign in · Acme Support',
    loadComponent: () => import('./features/auth/login/login').then(m => m.Login) },
  { path: 'register', canActivate: [guestGuard], title: 'Create account · Acme Support',
    loadComponent: () => import('./features/auth/register/register').then(m => m.Register) },

  // Logged-in pages (inside the top-bar shell)
  {
    path: '',
    component: Shell,
    children: [
      {
        path: 'chat',
        canActivate: [roleGuard('Customer')],
        title: 'Support chat · Acme',
        loadComponent: () => import('./features/customer/customer-chat/customer-chat').then(m => m.CustomerChat),
      },
      {
        path: 'chat/:id',
        canActivate: [roleGuard('Customer')],
        title: 'Support chat · Acme',
        loadComponent: () => import('./features/customer/customer-chat/customer-chat').then(m => m.CustomerChat),
      },
      {
        path: 'admin',
        canActivate: [roleGuard('Admin')],
        title: 'Dashboard · Acme Support',
        loadComponent: () => import('./features/admin/admin-dashboard/admin-dashboard').then(m => m.AdminDashboard),
      },
      {
        path: 'admin/:id',
        canActivate: [roleGuard('Admin')],
        title: 'Dashboard · Acme Support',
        loadComponent: () => import('./features/admin/admin-dashboard/admin-dashboard').then(m => m.AdminDashboard),
      },
    ],
  },

  { path: '**', redirectTo: '' },
];
