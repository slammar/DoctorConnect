import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  NotificationPreferencesDto,
  UserNotificationsService,
} from '../../core/services/user-notifications.service';
import { NotificationService } from '../../core/services/notification.service';

@Component({
  selector: 'app-notification-preferences',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="prefs-page">
      <h1>Préférences de notification</h1>

      @if (loading()) {
        <div class="loading">Chargement…</div>
      } @else if (prefs()) {
        <form (ngSubmit)="save()">

          <!-- Channels -->
          <section class="prefs-section">
            <h2>Canaux de notification</h2>

            <div class="pref-row">
              <div class="pref-info">
                <i class="bi bi-phone"></i>
                <div>
                  <div class="pref-label">SMS</div>
                  <div class="pref-desc">Recevoir les notifications par SMS</div>
                </div>
              </div>
              <label class="toggle">
                <input type="checkbox" [(ngModel)]="prefs()!.smsEnabled" name="smsEnabled" />
                <span class="slider"></span>
              </label>
            </div>

            <div class="pref-row">
              <div class="pref-info">
                <i class="bi bi-envelope"></i>
                <div>
                  <div class="pref-label">Email</div>
                  <div class="pref-desc">Recevoir les notifications par email</div>
                </div>
              </div>
              <label class="toggle">
                <input type="checkbox" [(ngModel)]="prefs()!.emailEnabled" name="emailEnabled" />
                <span class="slider"></span>
              </label>
            </div>

            <div class="pref-row">
              <div class="pref-info">
                <i class="bi bi-bell"></i>
                <div>
                  <div class="pref-label">Notifications in-app</div>
                  <div class="pref-desc">Afficher les notifications dans l'application</div>
                </div>
              </div>
              <label class="toggle">
                <input type="checkbox" [(ngModel)]="prefs()!.inAppEnabled" name="inAppEnabled" />
                <span class="slider"></span>
              </label>
            </div>

            <div class="pref-row">
              <div class="pref-info">
                <i class="bi bi-volume-mute"></i>
                <div>
                  <div class="pref-label">Mode silencieux</div>
                  <div class="pref-desc">Désactiver le son de notification</div>
                </div>
              </div>
              <label class="toggle">
                <input type="checkbox" [(ngModel)]="prefs()!.muteSound" name="muteSound" />
                <span class="slider"></span>
              </label>
            </div>
          </section>

          <!-- Language -->
          <section class="prefs-section">
            <h2>Langue des notifications</h2>
            <div class="lang-options">
              <label class="lang-option" [class.selected]="prefs()!.language === 0">
                <input type="radio" name="language" [value]="0" [(ngModel)]="prefs()!.language" />
                <span>🇫🇷 Français</span>
              </label>
              <label class="lang-option" [class.selected]="prefs()!.language === 1">
                <input type="radio" name="language" [value]="1" [(ngModel)]="prefs()!.language" />
                <span>🇹🇳 العربية</span>
              </label>
            </div>
          </section>

          <button type="submit" class="btn-save" [disabled]="saving()">
            @if (saving()) { Enregistrement… } @else { Enregistrer les préférences }
          </button>
        </form>
      }
    </div>
  `,
  styles: [`
    .prefs-page {
      max-width: 560px;
      margin: 0 auto;
      padding: 24px 16px;

      h1 { font-size: 1.4rem; font-weight: 700; margin: 0 0 24px; }
    }

    .loading { color: #9ca3af; font-size: 14px; }

    .prefs-section {
      background: #fff;
      border: 1px solid #e5e7eb;
      border-radius: 12px;
      padding: 20px;
      margin-bottom: 20px;

      h2 {
        font-size: 14px;
        font-weight: 600;
        color: #6b7280;
        text-transform: uppercase;
        letter-spacing: .04em;
        margin: 0 0 16px;
      }
    }

    .pref-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 10px 0;
      border-bottom: 1px solid #f3f4f6;
      &:last-child { border-bottom: none; }
    }

    .pref-info {
      display: flex;
      align-items: center;
      gap: 12px;

      i { font-size: 1.1rem; color: var(--dc-primary, #0e9f8e); }

      .pref-label { font-size: 14px; font-weight: 500; }
      .pref-desc  { font-size: 12px; color: #9ca3af; margin-top: 1px; }
    }

    /* Toggle switch */
    .toggle {
      position: relative;
      display: inline-block;
      width: 44px;
      height: 24px;
      cursor: pointer;

      input { opacity: 0; width: 0; height: 0; }

      .slider {
        position: absolute;
        inset: 0;
        background: #d1d5db;
        border-radius: 24px;
        transition: background 0.2s;

        &::before {
          content: '';
          position: absolute;
          width: 18px;
          height: 18px;
          left: 3px;
          top: 3px;
          background: #fff;
          border-radius: 50%;
          transition: transform 0.2s;
        }
      }

      input:checked + .slider { background: var(--dc-primary, #0e9f8e); }
      input:checked + .slider::before { transform: translateX(20px); }
    }

    .lang-options {
      display: flex;
      gap: 12px;
    }

    .lang-option {
      flex: 1;
      border: 2px solid #e5e7eb;
      border-radius: 10px;
      padding: 12px 16px;
      cursor: pointer;
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 14px;
      transition: border-color 0.15s;

      input { display: none; }
      &.selected { border-color: var(--dc-primary, #0e9f8e); background: #f0fdf9; }
      &:hover:not(.selected) { border-color: #9ca3af; }
    }

    .btn-save {
      width: 100%;
      background: var(--dc-primary, #0e9f8e);
      color: #fff;
      border: none;
      border-radius: 10px;
      padding: 12px;
      font-size: 15px;
      font-weight: 600;
      cursor: pointer;
      transition: opacity 0.15s;

      &:disabled { opacity: 0.6; cursor: not-allowed; }
      &:not(:disabled):hover { opacity: 0.88; }
    }
  `],
})
export class NotificationPreferencesComponent implements OnInit {
  private readonly _svc   = inject(UserNotificationsService);
  private readonly _toast = inject(NotificationService);

  readonly loading = signal(true);
  readonly saving  = signal(false);
  readonly prefs   = signal<NotificationPreferencesDto | null>(null);

  ngOnInit(): void {
    this._svc.getPreferences().subscribe({
      next: (res) => {
        if (res.success && res.data) this.prefs.set({ ...res.data });
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  save(): void {
    const p = this.prefs();
    if (!p) return;

    this.saving.set(true);
    this._svc.savePreferences(p).subscribe({
      next: () => {
        this._toast.success('Préférences enregistrées.');
        this.saving.set(false);
      },
      error: () => {
        this._toast.error('Échec de la sauvegarde.');
        this.saving.set(false);
      },
    });
  }
}
