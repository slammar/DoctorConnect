import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule, DatePipe } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { switchMap } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { AppointmentService } from '../../core/services/appointment.service';
import { DoctorService } from '../../core/services/doctor.service';
import { AppointmentSummary } from '../../core/models/appointment.model';
import { DoctorStatistics } from '../../core/models/doctor.model';
import { AppointmentStatusPipe } from '../../shared/pipes/appointment-status.pipe';

@Component({
  selector: 'dc-dashboard',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, DatePipe, AppointmentStatusPipe],
  styles: [`
    /* ── Page header ──────────────────────────────────────────────────────── */
    .page-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      margin-bottom: 1.75rem;
      gap: 1rem;
      flex-wrap: wrap;
    }
    .greeting {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 1.625rem;
      font-weight: 800;
      color: #0F172A;
      margin: 0 0 0.375rem;
      letter-spacing: -0.03em;
      line-height: 1.2;
    }
    .date-pill {
      display: inline-flex;
      align-items: center;
      gap: 0.375rem;
      padding: 0.3rem 0.75rem;
      background: #F1F5F9;
      border-radius: 20px;
      font-size: 0.8rem;
      color: #64748B;
      font-weight: 500;
    }
    .header-cta {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.6875rem 1.25rem;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      color: #fff !important;
      border-radius: 10px;
      font-size: 0.875rem;
      font-weight: 600;
      text-decoration: none;
      white-space: nowrap;
      transition: all 0.2s ease;
      flex-shrink: 0;
      align-self: flex-start;
      border: none;
      cursor: pointer;
      &:hover { opacity: 0.9; transform: translateY(-1px); box-shadow: 0 4px 16px rgba(15,118,110,0.3); color: #fff !important; }
    }

    /* ── Stat cards ───────────────────────────────────────────────────────── */
    .stats-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 1rem;
      margin-bottom: 1.5rem;
    }
    .stat-card {
      border-radius: 16px;
      padding: 1.375rem 1.5rem;
      display: flex;
      align-items: center;
      gap: 1.25rem;
      color: #fff;
      position: relative;
      overflow: hidden;
      &::before {
        content: '';
        position: absolute; right: -16px; top: -16px;
        width: 90px; height: 90px; border-radius: 50%;
        background: rgba(255,255,255,0.08);
      }
      &::after {
        content: '';
        position: absolute; right: 20px; bottom: -28px;
        width: 64px; height: 64px; border-radius: 50%;
        background: rgba(255,255,255,0.05);
      }
      &.primary { background: linear-gradient(135deg, #0F766E 0%, #14B8A6 100%); }
      &.success { background: linear-gradient(135deg, #059669 0%, #10B981 100%); }
      &.info    { background: linear-gradient(135deg, #1D4ED8 0%, #60A5FA 100%); }
      &.warning { background: linear-gradient(135deg, #B45309 0%, #F59E0B 100%); }
    }
    .stat-card-skeleton {
      background: #F8FAFC;
      border: 1.5px solid #E2E8F0;
      border-radius: 16px;
      padding: 1.375rem 1.5rem;
      display: flex;
      align-items: center;
      gap: 1.25rem;
    }
    .stat-icon {
      width: 50px; height: 50px; border-radius: 12px;
      background: rgba(255,255,255,0.22);
      display: flex; align-items: center; justify-content: center;
      font-size: 1.375rem; flex-shrink: 0;
      position: relative; z-index: 1;
    }
    .stat-body { flex: 1; min-width: 0; position: relative; z-index: 1; }
    .stat-value {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 2rem; font-weight: 800;
      color: #fff; line-height: 1;
      margin-bottom: 0.3rem; letter-spacing: -0.04em;
    }
    .stat-label { font-size: 0.8125rem; color: rgba(255,255,255,0.80); font-weight: 500; }

    /* ── Content grid ─────────────────────────────────────────────────────── */
    .content-grid {
      display: grid;
      grid-template-columns: 1fr 340px;
      gap: 1.25rem;
      @media (max-width: 1100px) { grid-template-columns: 1fr; }
    }

    /* ── Section card ─────────────────────────────────────────────────────── */
    .section-card {
      background: #fff;
      border: 1px solid #E2E8F0;
      border-radius: 16px;
      overflow: hidden;
      box-shadow: 0 1px 4px rgba(0,0,0,0.04);
    }
    .section-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 1rem 1.25rem;
      border-bottom: 1px solid #F1F5F9;
      gap: 0.75rem;
      .header-left {
        display: flex; align-items: center; gap: 0.625rem;
      }
      .header-icon {
        width: 32px; height: 32px; border-radius: 8px;
        background: #F0FDFA;
        display: flex; align-items: center; justify-content: center;
        color: #0F766E; font-size: 0.9375rem; flex-shrink: 0;
      }
      h2 { font-size: 0.9375rem; font-weight: 700; margin: 0; color: #0F172A; }
      .see-all {
        font-size: 0.8125rem; color: #0F766E; font-weight: 500;
        text-decoration: none; display: flex; align-items: center; gap: 0.25rem;
        white-space: nowrap; flex-shrink: 0;
        &:hover { color: #115E59; }
      }
    }
    .hi-blue { background: #EFF6FF !important; color: #1D4ED8 !important; }
    .hi-rose { background: #FFF1F2 !important; color: #E11D48 !important; }

    /* ── Appointment rows ─────────────────────────────────────────────────── */
    .appt-list { list-style: none; margin: 0; padding: 0; }
    .appt-item {
      display: flex; align-items: center; gap: 1rem;
      padding: 1rem 1.25rem;
      border-bottom: 1px solid #F1F5F9;
      transition: background 0.15s ease;
      text-decoration: none; color: inherit;
      &:last-child { border-bottom: none; }
      &:hover { background: #F8FAFC; }
    }
    .appt-avatar {
      width: 42px; height: 42px; border-radius: 50%;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      display: flex; align-items: center; justify-content: center;
      font-size: 0.9375rem; font-weight: 700; color: #fff; flex-shrink: 0;
    }
    .appt-body { flex: 1; min-width: 0; }
    .appt-name {
      font-size: 0.9375rem; font-weight: 600; color: #0F172A;
      margin-bottom: 0.2rem;
      white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
    }
    .appt-meta {
      font-size: 0.8rem; color: #64748B;
      display: flex; align-items: center; gap: 0.375rem; flex-wrap: wrap;
    }
    .appt-badge {
      font-size: 0.73rem; font-weight: 600;
      padding: 0.275em 0.75em; border-radius: 20px;
      white-space: nowrap; flex-shrink: 0;
    }

    /* ── Quick action tiles ───────────────────────────────────────────────── */
    .quick-actions {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.75rem;
      padding: 1rem;
    }
    .qa-btn {
      display: flex; flex-direction: column;
      align-items: center; gap: 0.5rem;
      padding: 1.125rem 0.75rem;
      background: #F8FAFC;
      border: 1.5px solid #E2E8F0;
      border-radius: 12px;
      text-decoration: none; color: #334155;
      font-size: 0.8rem; font-weight: 500; text-align: center;
      transition: all 0.2s ease; cursor: pointer; line-height: 1.35;
      .qa-icon {
        width: 42px; height: 42px; border-radius: 10px;
        display: flex; align-items: center; justify-content: center;
        font-size: 1.25rem;
        transition: transform 0.2s ease; flex-shrink: 0;
      }
      &:hover {
        background: #F0FDFA; border-color: #2DD4BF;
        color: #0F766E;
        transform: translateY(-2px);
        box-shadow: 0 4px 12px rgba(15,118,110,0.12);
        .qa-icon { transform: scale(1.1); }
      }
    }
    .qa-teal   .qa-icon { background: #CCFBF1; color: #0D9488; }
    .qa-green  .qa-icon { background: #D1FAE5; color: #059669; }
    .qa-blue   .qa-icon { background: #DBEAFE; color: #1D4ED8; }
    .qa-amber  .qa-icon { background: #FEF3C7; color: #D97706; }
    .qa-purple .qa-icon { background: #EDE9FE; color: #7C3AED; }
    .qa-rose   .qa-icon { background: #FFE4E6; color: #E11D48; }
    .qa-slate  .qa-icon { background: #F1F5F9; color: #475569; }

    /* ── Empty state ──────────────────────────────────────────────────────── */
    .empty-state {
      padding: 2.5rem 1.25rem; text-align: center;
      .empty-icon {
        width: 56px; height: 56px; border-radius: 14px;
        background: #F1F5F9;
        display: flex; align-items: center; justify-content: center;
        font-size: 1.5rem; color: #94A3B8;
        margin: 0 auto 1rem;
      }
      strong { display: block; font-size: 0.9375rem; color: #334155; margin-bottom: 0.375rem; }
      p { font-size: 0.8125rem; color: #64748B; margin: 0 0 1.25rem; }
    }

    /* ── Skeleton ─────────────────────────────────────────────────────────── */
    .skeleton {
      background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
      background-size: 200% 100%;
      animation: shimmer 1.5s infinite;
      border-radius: 6px; display: block;
    }
    @keyframes shimmer {
      0%   { background-position: 200% 0; }
      100% { background-position: -200% 0; }
    }

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      .greeting { color: var(--dc-text); }
      .date-pill { background: var(--dc-surface-raised); color: var(--dc-text-muted); }
      .section-card { background: var(--dc-surface); border-color: var(--dc-border); }
      .section-header { border-bottom-color: var(--dc-border); h2 { color: var(--dc-text); } }
      .header-icon { background: rgba(20,184,166,0.15); color: var(--dc-primary-light); }
      .hi-blue { background: rgba(59,130,246,0.15) !important; color: #93C5FD !important; }
      .hi-rose { background: rgba(239,68,68,0.15) !important; color: #F87171 !important; }
      .appt-item { border-bottom-color: var(--dc-border); &:hover { background: var(--dc-surface-alt); } }
      .appt-name { color: var(--dc-text); }
      .appt-meta { color: var(--dc-text-muted); }
      .qa-btn {
        background: var(--dc-surface-alt); border-color: var(--dc-border); color: var(--dc-text-secondary);
        &:hover { background: var(--dc-surface-raised); border-color: var(--dc-primary-light); color: var(--dc-primary-light); }
      }
      .qa-teal   .qa-icon { background: rgba(20,184,166,0.15);  color: #5EEAD4; }
      .qa-green  .qa-icon { background: rgba(16,185,129,0.15);  color: #6EE7B7; }
      .qa-blue   .qa-icon { background: rgba(59,130,246,0.15);  color: #93C5FD; }
      .qa-amber  .qa-icon { background: rgba(245,158,11,0.15);  color: #FCD34D; }
      .qa-purple .qa-icon { background: rgba(139,92,246,0.15);  color: #C4B5FD; }
      .qa-rose   .qa-icon { background: rgba(239,68,68,0.15);   color: #FDA4AF; }
      .qa-slate  .qa-icon { background: var(--dc-surface-raised); color: var(--dc-text-secondary); }
      .stat-card-skeleton { background: var(--dc-surface-alt); border-color: var(--dc-border); }
      .skeleton {
        background: linear-gradient(90deg, var(--dc-surface-alt) 25%, var(--dc-surface-raised) 50%, var(--dc-surface-alt) 75%);
      }
      .empty-state {
        .empty-icon { background: var(--dc-surface-alt); color: var(--dc-text-disabled); }
        strong { color: var(--dc-text); }
        p { color: var(--dc-text-muted); }
      }
    }
  `],
  template: `
    <!-- ── Page header ── -->
    <div class="page-header fade-in-up">
      <div>
        <h1 class="greeting">Bonjour, {{ firstName() }} 👋</h1>
        <div class="date-pill"><i class="bi bi-calendar3"></i> {{ today }}</div>
      </div>
      @if (isPatient()) {
        <a class="header-cta" routerLink="/appointments/new">
          <i class="bi bi-plus-lg"></i>Nouvelle consultation
        </a>
      }
    </div>

    <!-- ══════════════ PATIENT DASHBOARD ══════════════ -->
    @if (isPatient()) {

      <!-- Stat cards -->
      <div class="stats-grid fade-in-up">
        <div class="stat-card primary">
          <div class="stat-icon"><i class="bi bi-calendar-check-fill"></i></div>
          <div class="stat-body">
            <div class="stat-value">{{ upcomingCount() }}</div>
            <div class="stat-label">Rendez-vous à venir</div>
          </div>
        </div>
        <div class="stat-card success">
          <div class="stat-icon"><i class="bi bi-check-circle-fill"></i></div>
          <div class="stat-body">
            <div class="stat-value">{{ completedCount() }}</div>
            <div class="stat-label">Consultations terminées</div>
          </div>
        </div>
        <div class="stat-card info">
          <div class="stat-icon"><i class="bi bi-hourglass-split"></i></div>
          <div class="stat-body">
            <div class="stat-value">{{ pendingCount() }}</div>
            <div class="stat-label">En attente de confirmation</div>
          </div>
        </div>
      </div>

      <!-- Content grid -->
      <div class="content-grid">

        <!-- Upcoming appointments -->
        <div class="section-card fade-in-up">
          <div class="section-header">
            <div class="header-left">
              <div class="header-icon"><i class="bi bi-calendar2-week"></i></div>
              <h2>Prochains rendez-vous</h2>
            </div>
            <a routerLink="/patient/appointments" class="see-all">Voir tout <i class="bi bi-arrow-right"></i></a>
          </div>

          @if (loading()) {
            @for (_ of [1,2,3]; track $index) {
              <div class="appt-item">
                <span class="skeleton" style="width:42px;height:42px;border-radius:50%;flex-shrink:0"></span>
                <div style="flex:1">
                  <span class="skeleton" style="width:55%;height:14px;margin-bottom:7px"></span>
                  <span class="skeleton" style="width:38%;height:12px"></span>
                </div>
              </div>
            }
          } @else if (!upcomingAppointments().length) {
            <div class="empty-state">
              <div class="empty-icon"><i class="bi bi-calendar-plus"></i></div>
              <strong>Aucun rendez-vous à venir</strong>
              <p>Prenez rendez-vous avec un de nos médecins.</p>
              <a class="btn btn-primary btn-sm" routerLink="/appointments/new">
                <i class="bi bi-plus-lg me-1"></i>Nouvelle consultation
              </a>
            </div>
          } @else {
            <ul class="appt-list">
              @for (appt of upcomingAppointments(); track appt.id) {
                <li>
                  <a class="appt-item" [routerLink]="['/appointments', appt.id]">
                    <div class="appt-avatar">{{ appt.doctor.fullName[0] }}</div>
                    <div class="appt-body">
                      <div class="appt-name">Dr. {{ appt.doctor.fullName }}</div>
                      <div class="appt-meta">
                        <i class="bi bi-clock"></i>
                        {{ appt.scheduledAt | date:'EEE d MMM · HH:mm':'':'fr' }}
                        @if (appt.doctor.clinicName) {
                          · {{ appt.doctor.clinicName }}
                        }
                      </div>
                    </div>
                    <span class="appt-badge" [class]="'status-' + appt.status.toLowerCase()">
                      {{ appt.status | appointmentStatus }}
                    </span>
                  </a>
                </li>
              }
            </ul>
          }
        </div>

        <!-- Right column -->
        <div class="d-flex flex-column gap-3">

          <!-- Quick actions -->
          <div class="section-card fade-in-up">
            <div class="section-header">
              <div class="header-left">
                <div class="header-icon hi-blue"><i class="bi bi-lightning-charge-fill"></i></div>
                <h2>Actions rapides</h2>
              </div>
            </div>
            <div class="quick-actions">
              <a class="qa-btn qa-teal" routerLink="/appointments/new">
                <div class="qa-icon"><i class="bi bi-plus-circle-fill"></i></div>
                Nouvelle consultation
              </a>
              <a class="qa-btn qa-blue" routerLink="/doctors">
                <div class="qa-icon"><i class="bi bi-search-heart"></i></div>
                Trouver un médecin
              </a>
              <a class="qa-btn qa-green" routerLink="/patient/appointments">
                <div class="qa-icon"><i class="bi bi-calendar2-check"></i></div>
                Mes rendez-vous
              </a>
              <a class="qa-btn qa-slate" routerLink="/appointments?status=Completed">
                <div class="qa-icon"><i class="bi bi-file-medical"></i></div>
                Historique
              </a>
            </div>
          </div>

          <!-- Health space -->
          <div class="section-card fade-in-up">
            <div class="section-header">
              <div class="header-left">
                <div class="header-icon hi-rose"><i class="bi bi-heart-pulse-fill"></i></div>
                <h2>Mon espace santé</h2>
              </div>
            </div>
            <div class="quick-actions">
              <a class="qa-btn qa-purple" routerLink="/patient/profile">
                <div class="qa-icon"><i class="bi bi-person-badge"></i></div>
                Mon profil
              </a>
              <a class="qa-btn qa-green" routerLink="/patient/medical-history">
                <div class="qa-icon"><i class="bi bi-clipboard2-pulse"></i></div>
                Historique médical
              </a>
              <a class="qa-btn qa-amber" routerLink="/patient/documents">
                <div class="qa-icon"><i class="bi bi-folder2-open"></i></div>
                Mes documents
              </a>
            </div>
          </div>

        </div>
      </div>
    }

    <!-- ══════════════ DOCTOR DASHBOARD ══════════════ -->
    @if (isDoctor()) {

      @if (stats()) {
        <div class="stats-grid fade-in-up">
          <div class="stat-card primary">
            <div class="stat-icon"><i class="bi bi-calendar-check-fill"></i></div>
            <div class="stat-body">
              <div class="stat-value">{{ stats()!.upcomingAppointments }}</div>
              <div class="stat-label">Rendez-vous à venir</div>
            </div>
          </div>
          <div class="stat-card success">
            <div class="stat-icon"><i class="bi bi-check-circle-fill"></i></div>
            <div class="stat-body">
              <div class="stat-value">{{ stats()!.completedAppointments }}</div>
              <div class="stat-label">Consultations terminées</div>
            </div>
          </div>
          <div class="stat-card warning">
            <div class="stat-icon"><i class="bi bi-star-fill"></i></div>
            <div class="stat-body">
              <div class="stat-value">{{ stats()!.averageRating | number:'1.1-1' }}</div>
              <div class="stat-label">Note moyenne</div>
            </div>
          </div>
          <div class="stat-card info">
            <div class="stat-icon"><i class="bi bi-cash-coin"></i></div>
            <div class="stat-body">
              <div class="stat-value">{{ stats()!.totalRevenue | number:'1.0-0' }}</div>
              <div class="stat-label">Revenus (TND)</div>
            </div>
          </div>
        </div>
      } @else if (statsLoading()) {
        <div class="stats-grid fade-in-up">
          @for (_ of [1,2,3,4]; track $index) {
            <div class="stat-card-skeleton">
              <span class="skeleton" style="width:50px;height:50px;border-radius:12px;flex-shrink:0"></span>
              <div style="flex:1">
                <span class="skeleton" style="width:60px;height:32px;margin-bottom:8px;display:block"></span>
                <span class="skeleton" style="width:110px;height:13px;display:block"></span>
              </div>
            </div>
          }
        </div>
      }

      <div class="content-grid">

        <!-- Upcoming appointments -->
        <div class="section-card fade-in-up">
          <div class="section-header">
            <div class="header-left">
              <div class="header-icon"><i class="bi bi-calendar2-week"></i></div>
              <h2>Prochains rendez-vous</h2>
            </div>
            <a routerLink="/doctor/appointments" class="see-all">Voir tout <i class="bi bi-arrow-right"></i></a>
          </div>

          @if (loading()) {
            @for (_ of [1,2,3]; track $index) {
              <div class="appt-item">
                <span class="skeleton" style="width:42px;height:42px;border-radius:50%;flex-shrink:0"></span>
                <div style="flex:1">
                  <span class="skeleton" style="width:55%;height:14px;margin-bottom:7px"></span>
                  <span class="skeleton" style="width:38%;height:12px"></span>
                </div>
              </div>
            }
          } @else if (!upcomingAppointments().length) {
            <div class="empty-state">
              <div class="empty-icon"><i class="bi bi-calendar-x"></i></div>
              <strong>Aucun rendez-vous à venir</strong>
              <p>Votre agenda est libre pour le moment.</p>
            </div>
          } @else {
            <ul class="appt-list">
              @for (appt of upcomingAppointments(); track appt.id) {
                <li>
                  <a class="appt-item" [routerLink]="['/appointments', appt.id]">
                    <div class="appt-avatar">P</div>
                    <div class="appt-body">
                      <div class="appt-name">{{ appt.reason ?? 'Consultation' }}</div>
                      <div class="appt-meta">
                        <i class="bi bi-clock"></i>
                        {{ appt.scheduledAt | date:'EEE d MMM · HH:mm':'':'fr' }}
                      </div>
                    </div>
                    <span class="appt-badge" [class]="'status-' + appt.status.toLowerCase()">
                      {{ appt.status | appointmentStatus }}
                    </span>
                  </a>
                </li>
              }
            </ul>
          }
        </div>

        <!-- Right column -->
        <div class="d-flex flex-column gap-3">
          <div class="section-card fade-in-up">
            <div class="section-header">
              <div class="header-left">
                <div class="header-icon hi-blue"><i class="bi bi-lightning-charge-fill"></i></div>
                <h2>Actions rapides</h2>
              </div>
            </div>
            <div class="quick-actions">
              <a class="qa-btn qa-teal" routerLink="/doctor/appointments">
                <div class="qa-icon"><i class="bi bi-calendar2-check"></i></div>
                Rendez-vous
              </a>
              <button class="qa-btn qa-blue" (click)="goToMyProfile()">
                <div class="qa-icon"><i class="bi bi-person-badge"></i></div>
                Mon profil
              </button>
              <a class="qa-btn qa-green" routerLink="/doctor/schedule">
                <div class="qa-icon"><i class="bi bi-calendar-week"></i></div>
                Mes horaires
              </a>
              <a class="qa-btn qa-amber" routerLink="/appointments?status=Pending">
                <div class="qa-icon"><i class="bi bi-hourglass-split"></i></div>
                En attente
              </a>
            </div>
          </div>
        </div>

      </div>
    }
  `,
})
export class DashboardComponent implements OnInit {
  readonly auth              = inject(AuthService);
  private readonly _apptSvc   = inject(AppointmentService);
  private readonly _doctorSvc = inject(DoctorService);
  private readonly _router    = inject(Router);
  private readonly _destroyRef = inject(DestroyRef);

  readonly loading      = signal(true);
  readonly statsLoading = signal(false);
  readonly appointments = signal<AppointmentSummary[]>([]);
  readonly stats        = signal<DoctorStatistics | null>(null);
  private readonly _doctorProfileId = signal<string | null>(null);

  readonly isPatient = computed(() => this.auth.currentUser()?.role === 'Patient');
  readonly isDoctor  = computed(() => this.auth.currentUser()?.role === 'Doctor');
  readonly isAdmin   = computed(() => {
    const r = this.auth.currentUser()?.role;
    return r === 'Admin' || r === 'Staff';
  });

  readonly firstName = computed(() => this.auth.currentUser()?.firstName ?? '');

  readonly today = new Intl.DateTimeFormat('fr-TN', {
    weekday: 'long', year: 'numeric', month: 'long', day: 'numeric',
  }).format(new Date());

  private readonly _apptCounts = computed(() => {
    let upcoming = 0, completed = 0, pending = 0;
    const upcomingList: AppointmentSummary[] = [];
    for (const a of this.appointments()) {
      if (a.status === 'Pending' || a.status === 'Confirmed') {
        upcoming++;
        if (upcomingList.length < 5) upcomingList.push(a);
      }
      if (a.status === 'Completed') completed++;
      if (a.status === 'Pending')   pending++;
    }
    return { upcoming, completed, pending, upcomingList };
  });

  readonly upcomingAppointments = computed(() => this._apptCounts().upcomingList);
  readonly upcomingCount        = computed(() => this._apptCounts().upcoming);
  readonly completedCount       = computed(() => this._apptCounts().completed);
  readonly pendingCount         = computed(() => this._apptCounts().pending);

  ngOnInit(): void {
    if (this.isAdmin()) {
      this._router.navigate(['/admin'], { replaceUrl: true });
      return;
    }

    this._apptSvc.getMyAppointments({ pageSize: 20 })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next:  (res) => { this.appointments.set(res.result.items); this.loading.set(false); },
        error: () => this.loading.set(false),
      });

    if (this.isDoctor()) {
      this.statsLoading.set(true);
      this._doctorSvc.getMyProfile(true).pipe(
        takeUntilDestroyed(this._destroyRef),
        switchMap((profile) => {
          this._doctorProfileId.set(profile.id);
          return this._doctorSvc.getStatistics(profile.id, true);
        }),
      ).subscribe({
        next:  (s) => { this.stats.set(s); this.statsLoading.set(false); },
        error: () => this.statsLoading.set(false),
      });
    }
  }

  goToMyProfile(): void {
    const id = this._doctorProfileId();
    if (id) this._router.navigate(['/doctors', id]);
  }
}
