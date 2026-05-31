import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AdminService, AdminDashboardStats } from '../../../core/services/admin.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PendingDoctor } from '../../../core/models/admin.model';

interface RejectModal {
  doctor: PendingDoctor;
  note: string;
  submitting: boolean;
}

@Component({
  selector: 'dc-admin-dashboard',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  styles: [`
    .page-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: 1rem;
      margin-bottom: 1.5rem;

      h1 { font-size: 1.5rem; font-weight: 700; margin: 0; letter-spacing: -0.02em; }
      p  { color: var(--dc-text-muted); font-size: 0.875rem; margin: 0.25rem 0 0; }
    }

    /* ── Stat cards ───────────────────────────────────────────────────────── */
    .stats-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
      gap: 1rem;
      margin-bottom: 1.5rem;
    }

    .stat-card {
      background: var(--dc-surface);
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius-lg);
      padding: 1.25rem;
      display: flex;
      align-items: flex-start;
      gap: 1rem;

      .stat-icon {
        width: 44px;
        height: 44px;
        border-radius: var(--dc-radius);
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 1.25rem;
        flex-shrink: 0;
      }

      .stat-value { font-size: 1.75rem; font-weight: 700; letter-spacing: -0.03em; line-height: 1; margin-bottom: 0.25rem; }
      .stat-label { font-size: 0.8125rem; color: var(--dc-text-muted); font-weight: 500; }

      &.warning .stat-icon { background: var(--dc-warning-light); color: var(--dc-warning); }
      &.success .stat-icon { background: var(--dc-success-light); color: var(--dc-success); }
      &.primary .stat-icon { background: var(--dc-primary-50);    color: var(--dc-primary); }
      &.danger  .stat-icon { background: var(--dc-danger-light);  color: var(--dc-danger); }
    }

    /* ── Section card ─────────────────────────────────────────────────────── */
    .section-card {
      background: var(--dc-surface);
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius-lg);
      overflow: hidden;
      margin-bottom: 1rem;
    }

    .section-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: 0.75rem;
      padding: 1rem 1.25rem;
      border-bottom: 1px solid var(--dc-border);

      h2 { font-size: 0.9375rem; font-weight: 600; margin: 0; }
    }

    /* ── Doctor verification cards ────────────────────────────────────────── */
    .doctor-list { padding: 1rem; display: flex; flex-direction: column; gap: 0.75rem; }

    .doctor-card {
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius);
      padding: 1.25rem;
      background: var(--dc-gray-50);
      transition: var(--dc-transition-fast);

      &:hover { border-color: var(--dc-primary-200); background: var(--dc-surface); box-shadow: var(--dc-shadow-sm); }
    }

    .doctor-card-header {
      display: flex;
      align-items: flex-start;
      gap: 1rem;
      flex-wrap: wrap;
      margin-bottom: 0.75rem;
    }

    .doc-avatar {
      width: 48px;
      height: 48px;
      border-radius: var(--dc-radius-full);
      background: linear-gradient(135deg, var(--dc-primary-light), var(--dc-primary));
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1.125rem;
      font-weight: 700;
      color: #fff;
      flex-shrink: 0;
    }

    .doc-info { flex: 1; min-width: 0; }
    .doc-name { font-size: 1rem; font-weight: 600; color: var(--dc-text); margin-bottom: 0.25rem; }

    .doc-meta {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem 1rem;
      font-size: 0.8125rem;
      color: var(--dc-text-muted);

      span { display: flex; align-items: center; gap: 0.25rem; }
    }

    .doc-bio {
      font-size: 0.8125rem;
      color: var(--dc-text-muted);
      font-style: italic;
      margin: 0.75rem 0 0;
      padding: 0.625rem;
      background: var(--dc-surface);
      border-radius: var(--dc-radius-sm);
      border-left: 3px solid var(--dc-primary-200);
    }

    .doc-actions {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
      margin-top: 1rem;
    }

    /* ── Empty / loading ──────────────────────────────────────────────────── */
    .empty-state {
      padding: 3rem 1.5rem;
      text-align: center;
      color: var(--dc-text-muted);

      i { font-size: 2.5rem; margin-bottom: 0.75rem; display: block; }
      p { font-size: 0.875rem; margin: 0.25rem 0 0; }
    }

    /* ── Modal overlay ────────────────────────────────────────────────────── */
    .modal-overlay {
      position: fixed;
      inset: 0;
      background: rgba(15,23,42,0.55);
      backdrop-filter: blur(4px);
      z-index: var(--dc-z-modal);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 1rem;
    }

    .modal-card {
      background: var(--dc-surface);
      border-radius: var(--dc-radius-lg);
      padding: 1.75rem;
      max-width: 500px;
      width: 100%;
      box-shadow: var(--dc-shadow-lg);
      animation: fadeInUp 0.2s ease-out;
    }

    .modal-title { font-size: 1.125rem; font-weight: 700; margin: 0 0 0.375rem; letter-spacing: -0.01em; }
    .modal-sub   { color: var(--dc-text-muted); font-size: 0.875rem; margin: 0 0 1.25rem; }

    /* ── Rates ───────────────────────────────────────────────────────────── */
    .rate-card { background: var(--dc-surface); border: 1px solid var(--dc-border); border-radius: var(--dc-radius-lg); padding: 1rem 1.25rem; }
    .rate-label { font-size: 0.8125rem; color: var(--dc-text-muted); font-weight: 500; margin-bottom: 0.5rem; }
    .rate-value { font-size: 1.125rem; font-weight: 700; margin-top: 0.5rem; }
    .rate-bar { height: 6px; background: var(--dc-gray-100); border-radius: 9999px; overflow: hidden; }
    .rate-fill { height: 100%; border-radius: 9999px; transition: width .4s ease; }
    .rate-fill.success { background: var(--dc-success); }
    .rate-fill.danger  { background: var(--dc-danger); }
    .rate-fill.warning { background: var(--dc-warning); }
    .rate-fill.primary { background: var(--dc-primary); }

    /* ── Two-column grid ─────────────────────────────────────────────────── */
    .two-col-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1rem; }
    @media (max-width: 768px) { .two-col-grid { grid-template-columns: 1fr; } }

    /* ── Stat change indicator ───────────────────────────────────────────── */
    .stat-change { font-size: 0.75rem; font-weight: 600; margin-top: 0.25rem; }
    .stat-change.positive { color: var(--dc-success); }
    .stat-change.negative { color: var(--dc-danger); }

    /* ── Badge ────────────────────────────────────────────────────────────── */
    .badge-pending {
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      padding: 0.25em 0.75em;
      background: var(--dc-warning-light);
      color: var(--dc-warning-text);
      border-radius: var(--dc-radius-full);
      font-size: 0.75rem;
      font-weight: 600;
    }
  `],
  template: `
    <!-- Page header -->
    <div class="page-header fade-in-up">
      <div>
        <h1>Administration</h1>
        <p>Tableau de bord de la plateforme.</p>
      </div>
      <button class="btn btn-outline-secondary btn-sm" (click)="exportAppointments()" title="Exporter les RDV du mois">
        <i class="bi bi-download me-1"></i>Export CSV
      </button>
    </div>

    <!-- Stat cards — row 1 -->
    <div class="stats-grid fade-in-up">
      <div class="stat-card warning">
        <div class="stat-icon"><i class="bi bi-hourglass-split"></i></div>
        <div>
          <div class="stat-value">{{ pending().length }}</div>
          <div class="stat-label">En attente validation</div>
        </div>
      </div>
      <div class="stat-card primary">
        <div class="stat-icon"><i class="bi bi-hospital"></i></div>
        <div>
          <div class="stat-value">{{ stats()?.verifiedDoctors?.value ?? '—' }}</div>
          <div class="stat-label">Médecins vérifiés</div>
          <ng-container *ngIf="stats()?.verifiedDoctors as c">
            <div class="stat-change" [class.positive]="c.change >= 0" [class.negative]="c.change < 0">
              <i class="bi" [class.bi-arrow-up-short]="c.change >= 0" [class.bi-arrow-down-short]="c.change < 0"></i>
              {{ c.changePercent | number:'1.0-1' }}%
            </div>
          </ng-container>
        </div>
      </div>
      <div class="stat-card success">
        <div class="stat-icon"><i class="bi bi-calendar-check"></i></div>
        <div>
          <div class="stat-value">{{ stats()?.appointmentsThisMonth?.value ?? '—' }}</div>
          <div class="stat-label">Consultations ce mois</div>
          <ng-container *ngIf="stats()?.appointmentsThisMonth as c">
            <div class="stat-change" [class.positive]="c.change >= 0" [class.negative]="c.change < 0">
              <i class="bi" [class.bi-arrow-up-short]="c.change >= 0" [class.bi-arrow-down-short]="c.change < 0"></i>
              {{ c.changePercent | number:'1.0-1' }}% vs mois préc.
            </div>
          </ng-container>
        </div>
      </div>
      <div class="stat-card danger">
        <div class="stat-icon"><i class="bi bi-people"></i></div>
        <div>
          <div class="stat-value">{{ stats()?.totalPatients?.value ?? '—' }}</div>
          <div class="stat-label">Patients inscrits</div>
        </div>
      </div>
      <div class="stat-card" style="border-color:var(--dc-primary-200)">
        <div class="stat-icon" style="background:var(--dc-primary-50);color:var(--dc-primary)"><i class="bi bi-cash-coin"></i></div>
        <div>
          <div class="stat-value">{{ stats()?.revenueThisMonth?.value | number:'1.0-0' }} TND</div>
          <div class="stat-label">Revenu ce mois</div>
        </div>
      </div>
    </div>

    <!-- Rates row -->
    @if (stats()) {
      <div class="stats-grid fade-in-up" style="grid-template-columns:repeat(3,1fr); margin-bottom:1.5rem">
        <div class="rate-card">
          <div class="rate-label">Taux de confirmation</div>
          <div class="rate-bar"><div class="rate-fill success" [style.width.%]="stats()!.confirmationRate"></div></div>
          <div class="rate-value text-success">{{ stats()!.confirmationRate | number:'1.0-1' }}%</div>
        </div>
        <div class="rate-card">
          <div class="rate-label">Taux d'annulation</div>
          <div class="rate-bar"><div class="rate-fill danger" [style.width.%]="stats()!.cancellationRate"></div></div>
          <div class="rate-value text-danger">{{ stats()!.cancellationRate | number:'1.0-1' }}%</div>
        </div>
        <div class="rate-card">
          <div class="rate-label">Taux de no-show</div>
          <div class="rate-bar"><div class="rate-fill warning" [style.width.%]="stats()!.noShowRate"></div></div>
          <div class="rate-value text-warning">{{ stats()!.noShowRate | number:'1.0-1' }}%</div>
        </div>
      </div>
    }

    <!-- Top doctors & specialties -->
    @if (stats()?.topDoctors?.length || stats()?.topSpecialties?.length) {
      <div class="two-col-grid fade-in-up">
        <!-- Top 5 doctors -->
        <div class="section-card">
          <div class="section-header"><h2><i class="bi bi-trophy me-2 text-warning"></i>Top 5 médecins</h2></div>
          <div class="table-responsive">
            <table class="table table-sm mb-0" style="font-size:.8125rem">
              <thead><tr><th>Médecin</th><th>RDV</th><th>Note</th><th>Revenu</th></tr></thead>
              <tbody>
                @for (d of stats()!.topDoctors; track d.doctorId) {
                  <tr>
                    <td><div class="fw-600">{{ d.fullName }}</div><div class="text-muted small">{{ d.specialty }}</div></td>
                    <td>{{ d.appointmentCount }}</td>
                    <td>{{ d.averageRating | number:'1.1-1' }} ★</td>
                    <td>{{ d.revenue | number:'1.0-0' }} TND</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>

        <!-- Top specialties -->
        <div class="section-card">
          <div class="section-header"><h2><i class="bi bi-bar-chart me-2 text-primary"></i>Top spécialités</h2></div>
          <div class="p-3">
            @for (s of stats()!.topSpecialties; track s.specialtyName) {
              <div class="mb-3">
                <div class="d-flex justify-content-between mb-1" style="font-size:.8125rem">
                  <span class="fw-600">{{ s.specialtyName }}</span>
                  <span class="text-muted">{{ s.appointmentCount }} RDV · {{ s.averageFee | number:'1.0-0' }} TND moy.</span>
                </div>
                <div class="rate-bar">
                  <div class="rate-fill primary" [style.width.%]="specialtyPct(s.appointmentCount)"></div>
                </div>
              </div>
            }
          </div>
        </div>
      </div>
    }

    <!-- Verification queue -->
    <div class="section-card fade-in-up">
      <div class="section-header">
        <h2>
          <i class="bi bi-person-check me-2 text-warning"></i>
          File de vérification
        </h2>
        @if (pending().length) {
          <span class="badge-pending">
            <i class="bi bi-clock"></i>
            {{ pending().length }} en attente
          </span>
        }
      </div>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border" style="color: var(--dc-primary)"></div>
          <p class="text-muted mt-3 mb-0 small">Chargement des demandes…</p>
        </div>
      } @else if (!pending().length) {
        <div class="empty-state">
          <i class="bi bi-check-all text-success"></i>
          <strong>File vide</strong>
          <p>Aucune demande de vérification en attente.</p>
        </div>
      } @else {
        <div class="doctor-list">
          @for (doc of pending(); track doc.doctorId) {
            <div class="doctor-card">
              <div class="doctor-card-header">
                <div class="doc-avatar">{{ doc.fullName[0] }}</div>
                <div class="doc-info">
                  <div class="doc-name">Dr. {{ doc.fullName }}</div>
                  <div class="doc-meta">
                    <span><i class="bi bi-hospital"></i>{{ doc.specialtyFr }}</span>
                    <span><i class="bi bi-card-text"></i>N° {{ doc.licenseNumber }}</span>
                    @if (doc.city) {
                      <span><i class="bi bi-geo-alt"></i>{{ doc.city }}</span>
                    }
                    <span><i class="bi bi-building"></i>{{ doc.clinicName }}</span>
                    <span><i class="bi bi-envelope"></i>{{ doc.email }}</span>
                    @if (doc.phoneNumber) {
                      <span><i class="bi bi-telephone"></i>{{ doc.phoneNumber }}</span>
                    }
                    <span class="text-muted">
                      <i class="bi bi-clock-history"></i>
                      {{ doc.registeredAt | date:'dd/MM/yyyy · HH:mm' }}
                    </span>
                  </div>
                </div>
              </div>

              @if (doc.biography) {
                <div class="doc-bio">
                  {{ doc.biography | slice:0:250 }}{{ doc.biography.length > 250 ? '…' : '' }}
                </div>
              }

              <div class="doc-actions">
                <button
                  class="btn btn-success btn-sm"
                  [disabled]="processing().has(doc.doctorId)"
                  (click)="approve(doc)">
                  @if (processing().has(doc.doctorId)) {
                    <span class="spinner-border spinner-border-sm me-1"></span>
                  } @else {
                    <i class="bi bi-check-lg me-1"></i>
                  }
                  Approuver
                </button>
                <button
                  class="btn btn-outline-danger btn-sm"
                  [disabled]="processing().has(doc.doctorId)"
                  (click)="openRejectModal(doc)">
                  <i class="bi bi-x-lg me-1"></i>Rejeter
                </button>
              </div>
            </div>
          }
        </div>
      }
    </div>

    <!-- Rejection modal -->
    @if (rejectModal()) {
      <div class="modal-overlay" (click)="closeRejectModal()">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <h5 class="modal-title">Rejeter la demande</h5>
          <p class="modal-sub">Dr. {{ rejectModal()!.doctor.fullName }}</p>

          <label class="form-label" for="rejectNote">
            Motif du rejet <span class="text-danger">*</span>
          </label>
          <textarea
            id="rejectNote"
            class="form-control mb-1"
            rows="4"
            maxlength="500"
            placeholder="Décrivez la raison du refus (min 10 caractères). Ce message sera communiqué au médecin."
            [(ngModel)]="rejectModal()!.note"
            (ngModelChange)="updateRejectNote($event)">
          </textarea>
          <div class="d-flex justify-content-between align-items-center mb-4">
            <small class="text-danger"
                   [class.invisible]="rejectModal()!.note.length === 0 || rejectModal()!.note.length >= 10">
              Minimum 10 caractères requis.
            </small>
            <small class="text-muted">{{ rejectModal()!.note.length }}/500</small>
          </div>

          <div class="d-flex justify-content-end gap-2">
            <button class="btn btn-outline-secondary btn-sm" (click)="closeRejectModal()">
              Annuler
            </button>
            <button
              class="btn btn-danger btn-sm"
              [disabled]="rejectModal()!.note.trim().length < 10 || rejectModal()!.submitting"
              (click)="confirmReject()">
              @if (rejectModal()!.submitting) {
                <span class="spinner-border spinner-border-sm me-1"></span>
              }
              Confirmer le rejet
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class AdminDashboardComponent implements OnInit {
  private readonly _admin         = inject(AdminService);
  private readonly _notifications = inject(NotificationService);

  readonly loading     = signal(false);
  readonly pending     = signal<PendingDoctor[]>([]);
  readonly processing  = signal<Set<string>>(new Set());
  readonly rejectModal = signal<RejectModal | null>(null);
  readonly stats       = signal<AdminDashboardStats | null>(null);

  readonly tab = signal<'pending'>('pending');

  ngOnInit(): void {
    this._loadPending();
    this._loadStats();
  }

  private _loadStats(): void {
    this._admin.getDashboardStats().subscribe({
      next:  (s) => this.stats.set(s),
      error: () => {},
    });
  }

  approve(doc: PendingDoctor): void {
    this._setProcessing(doc.doctorId, true);
    this._admin.verifyDoctor(doc.doctorId, { approve: true }).subscribe({
      next: () => {
        this._notifications.success(`Dr. ${doc.fullName} approuvé avec succès.`);
        this.pending.update((list) => list.filter((d) => d.doctorId !== doc.doctorId));
        this._setProcessing(doc.doctorId, false);
      },
      error: () => {
        this._notifications.error('Impossible d\'approuver ce médecin.');
        this._setProcessing(doc.doctorId, false);
      },
    });
  }

  openRejectModal(doc: PendingDoctor): void {
    this.rejectModal.set({ doctor: doc, note: '', submitting: false });
  }

  updateRejectNote(note: string): void {
    const modal = this.rejectModal();
    if (modal) this.rejectModal.set({ ...modal, note });
  }

  closeRejectModal(): void {
    const modal = this.rejectModal();
    if (modal?.submitting) return;
    this.rejectModal.set(null);
  }

  confirmReject(): void {
    const modal = this.rejectModal();
    if (!modal || modal.note.trim().length < 10) return;

    this.rejectModal.set({ ...modal, submitting: true });
    this._setProcessing(modal.doctor.doctorId, true);

    this._admin.verifyDoctor(modal.doctor.doctorId, { approve: false, note: modal.note.trim() }).subscribe({
      next: () => {
        this._notifications.success(`Dr. ${modal.doctor.fullName} rejeté.`);
        this.pending.update((list) => list.filter((d) => d.doctorId !== modal.doctor.doctorId));
        this._setProcessing(modal.doctor.doctorId, false);
        this.rejectModal.set(null);
      },
      error: () => {
        this._notifications.error('Impossible de rejeter ce médecin.');
        this._setProcessing(modal.doctor.doctorId, false);
        this.rejectModal.set({ ...modal, submitting: false });
      },
    });
  }

  private _loadPending(): void {
    this.loading.set(true);
    this._admin.getPendingDoctors().subscribe({
      next:  (res) => { this.pending.set(res.items); this.loading.set(false); },
      error: () => { this._notifications.error('Impossible de charger les médecins en attente.'); this.loading.set(false); },
    });
  }

  exportAppointments(): void {
    const to   = new Date();
    const from = new Date();
    from.setDate(from.getDate() - 30);
    this._admin.exportAppointmentsCsv(from.toISOString(), to.toISOString()).subscribe({
      error: () => this._notifications.error('Impossible d\'exporter le CSV.'),
    });
  }

  specialtyPct(count: number): number {
    const max = this.stats()?.topSpecialties[0]?.appointmentCount ?? 1;
    return max > 0 ? Math.round((count / max) * 100) : 0;
  }

  private _setProcessing(id: string, active: boolean): void {
    this.processing.update((set) => {
      const next = new Set(set);
      active ? next.add(id) : next.delete(id);
      return next;
    });
  }
}
