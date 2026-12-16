import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { readError } from '../../../core/interceptors/interceptors';
import { AuthLayout } from '../auth-layout';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink, AuthLayout],
  template: `
    <app-auth-layout heading="Welcome back" subheading="Sign in to continue to Acme Support.">
      @if (error()) { <div class="alert alert-error">{{ error() }}</div> }

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="field">
          <label for="email">Email</label>
          <input id="email" class="input" type="email" formControlName="email" autocomplete="email"
                 placeholder="you@company.com" [class.invalid]="invalid('email')" />
          @if (invalid('email')) { <span class="field-error">Enter a valid email address.</span> }
        </div>

        <div class="field">
          <label for="password">Password</label>
          <input id="password" class="input" type="password" formControlName="password" autocomplete="current-password"
                 placeholder="••••••••" [class.invalid]="invalid('password')" />
          @if (invalid('password')) { <span class="field-error">Password is required.</span> }
        </div>

        <button class="btn btn-primary btn-block" type="submit" [disabled]="loading()">
          @if (loading()) { <span class="spinner"></span> } Sign in
        </button>
      </form>

      <p class="switch muted">New to Acme Support? <a routerLink="/register">Create an account</a></p>
    </app-auth-layout>
  `,
  styles: `.switch { margin-top: 22px; text-align: center; }`,
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  invalid(name: 'email' | 'password'): boolean {
    const c = this.form.controls[name];
    return c.invalid && c.touched;
  }

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    this.error.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => this.router.navigateByUrl(this.auth.homeUrl()),
      error: (e: HttpErrorResponse) => {
        this.error.set(readError(e));
        this.loading.set(false);
      },
    });
  }
}
