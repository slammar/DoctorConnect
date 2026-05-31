import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';

type BannerState = 'idle' | 'sending' | 'verifying' | 'sent';

/**
 * Displays a dismissible alert when the current user's account is not yet verified.
 * Allows requesting and submitting an SMS OTP inline — no navigation required.
 *
 * Usage: place once in the authenticated layout shell.
 * ```html
 * <dc-verification-banner />
 * ```
 */
@Component({
  selector: 'dc-verification-banner',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  styles: [`
    .banner-enter {
      animation: slideDown 0.25s ease-out;
    }
    @keyframes slideDown {
      from { opacity: 0; transform: translateY(-8px); }
      to   { opacity: 1; transform: translateY(0); }
    }
    .otp-input {
      width: 130px;
      letter-spacing: 0.3em;
      text-align: center;
      font-variant-numeric: tabular-nums;
    }
  `],
  template: `
    @if (show()) {
      <div class="alert alert-warning alert-dismissible mb-3 banner-enter d-flex flex-wrap align-items-center gap-2"
           role="alert">

        <i class="bi bi-shield-exclamation fs-5 flex-shrink-0"></i>

        <span class="flex-grow-1">
          <strong>Compte non vérifié.</strong>
          Vérifiez votre numéro de téléphone pour accéder à toutes les fonctionnalités.
        </span>

        @if (state() === 'idle') {
          <button
            class="btn btn-warning btn-sm"
            [disabled]="state() === 'sending'"
            (click)="requestOtp()">
            Envoyer un code par SMS
          </button>

        } @else if (state() === 'sending') {
          <button class="btn btn-warning btn-sm" disabled>
            <span class="spinner-border spinner-border-sm me-1"></span>
            Envoi…
          </button>

        } @else if (state() === 'sent') {
          <div class="d-flex align-items-center gap-2 flex-wrap">
            <input
              id="otp"
              name="otp"
              class="form-control form-control-sm otp-input"
              type="text"
              inputmode="numeric"
              maxlength="6"
              placeholder="000000"
              [(ngModel)]="otp"
              (keyup.enter)="submitOtp()"
              aria-label="Code OTP" />
            <button
              class="btn btn-success btn-sm"
              [disabled]="otp.length !== 6 || state() === 'verifying'"
              (click)="submitOtp()">
              @if (state() === 'verifying') {
                <span class="spinner-border spinner-border-sm me-1"></span>
              }
              Vérifier
            </button>
            <button
              class="btn btn-link btn-sm p-0 text-muted"
              [disabled]="resendCooldown() > 0"
              (click)="requestOtp()">
              @if (resendCooldown() > 0) {
                Renvoyer ({{ resendCooldown() }}s)
              } @else {
                Renvoyer le code
              }
            </button>
          </div>
        }

        <button type="button" class="btn-close ms-2" aria-label="Fermer" (click)="dismiss()"></button>
      </div>
    }
  `,
})
export class VerificationBannerComponent {
  private readonly _auth          = inject(AuthService);
  private readonly _notifications = inject(NotificationService);

  readonly show  = computed(() => this._auth.isUnverified() && !this._dismissed());
  readonly state = signal<BannerState>('idle');

  otp = '';

  private readonly _dismissed      = signal(false);
  readonly resendCooldown           = signal(0);
  private _cooldownInterval?: ReturnType<typeof setInterval>;

  requestOtp(): void {
    if (this.resendCooldown() > 0) return;

    this.state.set('sending');
    this._auth.sendVerification().subscribe({
      next: () => {
        this.state.set('sent');
        this.otp = '';
        this._startCooldown(60);
      },
      error: () => {
        this.state.set('idle');
        this._notifications.error('Impossible d\'envoyer le code. Réessayez dans un instant.');
      },
    });
  }

  submitOtp(): void {
    if (this.otp.length !== 6) return;

    this.state.set('verifying');
    this._auth.verifyPhone({ otp: this.otp }).subscribe({
      next: () => {
        this._notifications.success('Compte vérifié avec succès !');
        // currentUser signal is updated by _handleAuthResponse — banner disappears via show computed
      },
      error: (err) => {
        this.state.set('sent');
        const msg = err?.error?.message ?? 'Code incorrect ou expiré. Réessayez.';
        this._notifications.error(msg);
      },
    });
  }

  dismiss(): void {
    this._dismissed.set(true);
    this._clearCooldown();
  }

  private _startCooldown(seconds: number): void {
    this._clearCooldown();
    this.resendCooldown.set(seconds);
    this._cooldownInterval = setInterval(() => {
      this.resendCooldown.update((n) => {
        if (n <= 1) { this._clearCooldown(); return 0; }
        return n - 1;
      });
    }, 1000);
  }

  private _clearCooldown(): void {
    if (this._cooldownInterval) {
      clearInterval(this._cooldownInterval);
      this._cooldownInterval = undefined;
    }
  }
}
