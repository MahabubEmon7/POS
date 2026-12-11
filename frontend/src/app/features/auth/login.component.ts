import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly mode = signal<'password' | 'pin'>('password');
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly showPassword = signal(false);

  readonly passwordForm = this.fb.nonNullable.group({
    identifier: ['', [Validators.required]],
    password: ['', [Validators.required]],
  });

  readonly pinForm = this.fb.nonNullable.group({
    identifier: ['', [Validators.required]],
    pin: ['', [Validators.required, Validators.minLength(4)]],
  });

  switchMode(next: 'password' | 'pin'): void {
    this.mode.set(next);
    this.errorMessage.set(null);
  }

  submit(): void {
    this.errorMessage.set(null);

    if (this.mode() === 'password') {
      if (this.passwordForm.invalid) {
        this.passwordForm.markAllAsTouched();
        return;
      }

      this.isLoading.set(true);
      this.authService.login(this.passwordForm.getRawValue()).subscribe({
        next: () => {
          this.isLoading.set(false);
          this.router.navigate(['/dashboard']);
        },
        error: (err) => {
          this.isLoading.set(false);
          this.errorMessage.set(
            err?.error?.message ?? 'Login failed. Please check your credentials.'
          );
        },
      });
      return;
    }

    if (this.pinForm.invalid) {
      this.pinForm.markAllAsTouched();
      return;
    }

    this.isLoading.set(true);
    this.authService.pinLogin(this.pinForm.getRawValue()).subscribe({
      next: () => {
        this.isLoading.set(false);
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.errorMessage.set(err?.error?.message ?? 'Invalid PIN.');
      },
    });
  }
}
