import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { readError } from '../../../core/interceptors/interceptors';
import { AuthLayout } from '../auth-layout';

type Field = 'fullName' | 'email' | 'password';

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink, AuthLayout],
  template: `
    <app-auth-layout heading="Create your account" subheading="Start a conversation with Acme Support.">
      @if (error()) { <div class="alert alert-error">{{ error() }}</div> }

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="field">
          <label for="fullName">Full name</label>
          <input id="fullName" class="input" formControlName="fullName" autocomplete="name"
                 placeholder="Ahmed Mohamed" [class.invalid]="invalid('fullName')" />
          @if (invalid('fullName')) { <span class="field-error">Name must be 2–100 characters.</span> }
        </div>

        <div class="field">
          <label for="email">Work email</label>
          <input id="email" class="input" type="email" formControlName="email" autocomplete="email"
                 placeholder="you@company.com" [class.invalid]="invalid('email')" />
          @if (invalid('email')) { <span class="field-error">Enter a valid email address.</span> }
        </div>

        <div class="field">
          <label for="password">Password</label>
          <input id="password" class="input" type="password" formControlName="password" autocomplete="new-password"
                 placeholder="At least 8 characters" [class.invalid]="invalid('password')" />
          @if (invalid('password')) { <span class="field-error">Password must be at least 8 characters.</span> }
        </div>

        <button class="btn btn-primary btn-block" type="submit" [disabled]="loading()">
          @if (loading()) { <span class="spinner"></span> } Create account
        </button>
      </form>

      <p class="switch muted">Already have an account? <a routerLink="/login">Sign in</a></p>
    </app-auth-layout>
  `,
  styles: `.switch { margin-top: 22px; text-align: center; }`,
})
export class Register {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  // Same rules as the API (RegisterRequest) so the user sees errors before sending.
  protected readonly form = inject(FormBuilder).nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(200)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(100)]],
  });

  invalid(name: Field): boolean {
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

    this.auth.register(this.form.getRawValue()).subscribe({
      next: () => this.router.navigateByUrl(this.auth.homeUrl()),
      error: (e: HttpErrorResponse) => {
        this.error.set(readError(e));
        this.loading.set(false);
      },
    });
  }
}
