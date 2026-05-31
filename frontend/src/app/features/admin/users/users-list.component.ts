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
  AdminService,
  AdminUserDto,
  UserSearchQuery,
} from '../../../core/services/admin.service';
import { NotificationService } from '../../../core/services/notification.service';

@Component({
  selector: 'dc-users-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  styles: [`
    .page-header { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 1rem; margin-bottom: 1.5rem; }
    .page-header h1 { font-size: 1.5rem; font-weight: 700; margin: 0; letter-spacing: -0.02em; }
    .page-header p  { color: var(--dc-text-muted); font-size: 0.875rem; margin: 0.25rem 0 0; }
    .temp-pwd { font-family: monospace; font-size: 1.125rem; font-weight: 700; letter-spacing: 0.1em; padding: 0.5rem 1rem; background: var(--dc-gray-50); border: 1px dashed var(--dc-border); border-radius: var(--dc-radius); display: block; text-align: center; margin: 0.75rem 0; }

    .filters-bar {
      display: flex; flex-wrap: wrap; gap: 0.75rem; margin-bottom: 1.25rem;
      .form-control, .form-select { max-width: 200px; }
    }

    .table-card {
      background: var(--dc-surface);
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius-lg);
      overflow: hidden;
    }

    table { margin: 0; font-size: 0.875rem; }
    th { font-size: 0.75rem; font-weight: 600; text-transform: uppercase; letter-spacing: 0.05em; color: var(--dc-text-muted); border-bottom: 1px solid var(--dc-border); background: var(--dc-gray-50); }
    td { vertical-align: middle; }

    .badge-role { padding: 0.2em 0.65em; border-radius: var(--dc-radius-full); font-size: 0.72rem; font-weight: 600; }
    .role-Patient { background: var(--dc-primary-50); color: var(--dc-primary); }
    .role-Doctor  { background: #e0f2f1; color: #00796b; }
    .role-Admin   { background: #fce4ec; color: #c62828; }
    .role-Staff   { background: #f3e5f5; color: #7b1fa2; }

    .status-dot { display: inline-block; width: 8px; height: 8px; border-radius: 50%; margin-right: 5px; }
    .dot-active   { background: var(--dc-success); }
    .dot-inactive { background: var(--dc-danger); }

    .pagination { display: flex; gap: 0.25rem; justify-content: center; padding: 1rem; border-top: 1px solid var(--dc-border); }

    .modal-overlay { position: fixed; inset: 0; background: rgba(15,23,42,.55); backdrop-filter: blur(4px); z-index: var(--dc-z-modal); display: flex; align-items: center; justify-content: center; padding: 1rem; }
    .modal-card    { background: var(--dc-surface); border-radius: var(--dc-radius-lg); padding: 1.75rem; max-width: 420px; width: 100%; box-shadow: var(--dc-shadow-lg); }
  `],
  template: `
    <div class="page-header fade-in-up">
      <div>
        <h1>Gestion des utilisateurs</h1>
        <p>{{ totalCount() }} utilisateur(s) trouvé(s)</p>
      </div>
      <button class="btn btn-outline-secondary btn-sm" (click)="exportCsv()" title="Exporter en CSV">
        <i class="bi bi-download me-1"></i>Export CSV
      </button>
    </div>

    <!-- Filters -->
    <div class="filters-bar">
      <input
        class="form-control form-control-sm"
        type="search"
        placeholder="Nom, email, téléphone…"
        [(ngModel)]="search"
        (ngModelChange)="onSearch()"
        style="max-width: 280px">
      <select class="form-select form-select-sm" [(ngModel)]="roleFilter" (ngModelChange)="onSearch()">
        <option value="">Tous les rôles</option>
        <option value="Patient">Patient</option>
        <option value="Doctor">Médecin</option>
        <option value="Admin">Admin</option>
        <option value="Staff">Staff</option>
      </select>
      <select class="form-select form-select-sm" [(ngModel)]="activeFilter" (ngModelChange)="onSearch()">
        <option value="">Tous les statuts</option>
        <option value="true">Actif</option>
        <option value="false">Inactif</option>
      </select>
    </div>

    <div class="table-card fade-in-up">
      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border" style="color: var(--dc-primary)"></div>
        </div>
      } @else if (!users().length) {
        <div class="text-center py-5 text-muted">
          <i class="bi bi-people fs-2 d-block mb-2"></i>
          Aucun utilisateur trouvé.
        </div>
      } @else {
        <div class="table-responsive">
          <table class="table table-hover">
            <thead>
              <tr>
                <th>Utilisateur</th>
                <th>Rôle</th>
                <th>Statut</th>
                <th>RDV</th>
                <th>Inscrit le</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (u of users(); track u.id) {
                <tr>
                  <td>
                    <div class="fw-600">{{ u.fullName }}</div>
                    <div class="text-muted small">{{ u.email ?? u.phoneNumber }}</div>
                  </td>
                  <td>
                    <span class="badge-role role-{{ u.role }}">{{ u.role }}</span>
                  </td>
                  <td>
                    <span class="status-dot" [class.dot-active]="u.isActive" [class.dot-inactive]="!u.isActive"></span>
                    {{ u.isActive ? 'Actif' : 'Inactif' }}
                  </td>
                  <td>{{ u.appointmentCount }}</td>
                  <td>{{ u.createdAt | date:'dd/MM/yyyy' }}</td>
                  <td class="text-end">
                    <div class="d-flex gap-1 justify-content-end">
                      @if (!u.isActive) {
                        <button class="btn btn-success btn-sm" (click)="activate(u)" title="Activer">
                          <i class="bi bi-check-lg"></i>
                        </button>
                      } @else {
                        <button class="btn btn-outline-warning btn-sm" (click)="openDeactivate(u)" title="Désactiver">
                          <i class="bi bi-pause"></i>
                        </button>
                      }
                      <button class="btn btn-outline-secondary btn-sm" (click)="resetPassword(u)" title="Réinitialiser le mot de passe">
                        <i class="bi bi-key"></i>
                      </button>
                      <button class="btn btn-outline-danger btn-sm" (click)="openDelete(u)" title="Supprimer">
                        <i class="bi bi-trash"></i>
                      </button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        @if (totalPages() > 1) {
          <div class="pagination">
            <button class="btn btn-outline-secondary btn-sm" [disabled]="page() === 1" (click)="goPage(page() - 1)">
              <i class="bi bi-chevron-left"></i>
            </button>
            @for (p of pageRange(); track p) {
              <button class="btn btn-sm" [class.btn-primary]="p === page()" [class.btn-outline-secondary]="p !== page()" (click)="goPage(p)">
                {{ p }}
              </button>
            }
            <button class="btn btn-outline-secondary btn-sm" [disabled]="page() === totalPages()" (click)="goPage(page() + 1)">
              <i class="bi bi-chevron-right"></i>
            </button>
          </div>
        }
      }
    </div>

    <!-- Deactivate modal -->
    @if (deactivateTarget()) {
      <div class="modal-overlay" (click)="closeModals()">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <h5 class="fw-700 mb-1">Désactiver le compte</h5>
          <p class="text-muted small mb-3">{{ deactivateTarget()!.fullName }}</p>
          <label class="form-label">Motif <span class="text-danger">*</span></label>
          <textarea class="form-control mb-3" rows="3" [(ngModel)]="deactivateReason" placeholder="Raison de la désactivation…"></textarea>
          <div class="d-flex gap-2 justify-content-end">
            <button class="btn btn-outline-secondary btn-sm" (click)="closeModals()">Annuler</button>
            <button class="btn btn-warning btn-sm" [disabled]="deactivateReason.trim().length < 5 || actionLoading()" (click)="confirmDeactivate()">
              @if (actionLoading()) { <span class="spinner-border spinner-border-sm me-1"></span> }
              Désactiver
            </button>
          </div>
        </div>
      </div>
    }

    <!-- Delete modal -->
    @if (deleteTarget()) {
      <div class="modal-overlay" (click)="closeModals()">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <h5 class="fw-700 mb-1">Supprimer le compte</h5>
          <p class="text-muted small mb-3">
            Cette action est <strong>irréversible</strong>. Les données personnelles de
            <strong>{{ deleteTarget()!.fullName }}</strong> seront anonymisées.
          </p>
          <div class="d-flex gap-2 justify-content-end">
            <button class="btn btn-outline-secondary btn-sm" (click)="closeModals()">Annuler</button>
            <button class="btn btn-danger btn-sm" [disabled]="actionLoading()" (click)="confirmDelete()">
              @if (actionLoading()) { <span class="spinner-border spinner-border-sm me-1"></span> }
              Supprimer définitivement
            </button>
          </div>
        </div>
      </div>
    }

    <!-- Temp password modal -->
    @if (tempPassword()) {
      <div class="modal-overlay" (click)="tempPassword.set(null)">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <h5 class="fw-700 mb-1">Mot de passe temporaire</h5>
          <p class="text-muted small mb-2">Communiquez ce mot de passe à l'utilisateur. Il ne sera plus affiché.</p>
          <span class="temp-pwd">{{ tempPassword() }}</span>
          <div class="d-flex justify-content-end mt-3">
            <button class="btn btn-primary btn-sm" (click)="copyTempPwd()">
              <i class="bi bi-clipboard me-1"></i>Copier
            </button>
            <button class="btn btn-outline-secondary btn-sm ms-2" (click)="tempPassword.set(null)">Fermer</button>
          </div>
        </div>
      </div>
    }
  `,
})
export class UsersListComponent implements OnInit {
  private readonly _admin   = inject(AdminService);
  private readonly _notify  = inject(NotificationService);

  readonly loading          = signal(false);
  readonly actionLoading    = signal(false);
  readonly users            = signal<AdminUserDto[]>([]);
  readonly totalCount       = signal(0);
  readonly totalPages       = signal(0);
  readonly page             = signal(1);
  readonly deactivateTarget = signal<AdminUserDto | null>(null);
  readonly deleteTarget     = signal<AdminUserDto | null>(null);
  readonly tempPassword     = signal<string | null>(null);

  search          = '';
  roleFilter      = '';
  activeFilter    = '';
  deactivateReason = '';

  private _searchTimer: ReturnType<typeof setTimeout> | null = null;

  ngOnInit(): void { this._load(); }

  onSearch(): void {
    if (this._searchTimer) clearTimeout(this._searchTimer);
    this._searchTimer = setTimeout(() => { this.page.set(1); this._load(); }, 350);
  }

  goPage(p: number): void { this.page.set(p); this._load(); }

  pageRange(): number[] {
    const total = this.totalPages();
    const cur   = this.page();
    const start = Math.max(1, cur - 2);
    const end   = Math.min(total, cur + 2);
    return Array.from({ length: end - start + 1 }, (_, i) => start + i);
  }

  activate(u: AdminUserDto): void {
    this._admin.activateUser(u.id).subscribe({
      next: (updated) => {
        this._notify.success(`${updated.fullName} activé.`);
        this.users.update((list) => list.map((x) => x.id === updated.id ? updated : x));
      },
      error: () => this._notify.error('Impossible d\'activer ce compte.'),
    });
  }

  openDeactivate(u: AdminUserDto): void { this.deactivateTarget.set(u); this.deactivateReason = ''; }

  confirmDeactivate(): void {
    const u = this.deactivateTarget();
    if (!u) return;
    this.actionLoading.set(true);
    this._admin.deactivateUser(u.id, { reason: this.deactivateReason }).subscribe({
      next: (updated) => {
        this._notify.success(`${updated.fullName} désactivé.`);
        this.users.update((list) => list.map((x) => x.id === updated.id ? updated : x));
        this.deactivateTarget.set(null);
        this.actionLoading.set(false);
      },
      error: () => { this._notify.error('Impossible de désactiver ce compte.'); this.actionLoading.set(false); },
    });
  }

  openDelete(u: AdminUserDto): void { this.deleteTarget.set(u); }

  confirmDelete(): void {
    const u = this.deleteTarget();
    if (!u) return;
    this.actionLoading.set(true);
    this._admin.deleteUser(u.id).subscribe({
      next: () => {
        this._notify.success('Compte supprimé et anonymisé.');
        this.users.update((list) => list.filter((x) => x.id !== u.id));
        this.totalCount.update((c) => c - 1);
        this.deleteTarget.set(null);
        this.actionLoading.set(false);
      },
      error: () => { this._notify.error('Impossible de supprimer ce compte.'); this.actionLoading.set(false); },
    });
  }

  closeModals(): void {
    if (this.actionLoading()) return;
    this.deactivateTarget.set(null);
    this.deleteTarget.set(null);
  }

  resetPassword(u: AdminUserDto): void {
    this._admin.resetUserPassword(u.id).subscribe({
      next: (res) => this.tempPassword.set(res.temporaryPassword),
      error: () => this._notify.error('Impossible de réinitialiser le mot de passe.'),
    });
  }

  copyTempPwd(): void {
    const pwd = this.tempPassword();
    if (pwd) navigator.clipboard.writeText(pwd).catch(() => {});
  }

  exportCsv(): void {
    this._admin.exportUsersCsv(this.roleFilter || undefined);
  }

  private _load(): void {
    this.loading.set(true);
    const query: UserSearchQuery = { page: this.page(), pageSize: 20 };
    if (this.search)      query.search   = this.search;
    if (this.roleFilter)  query.role     = this.roleFilter;
    if (this.activeFilter !== '') query.isActive = this.activeFilter === 'true';

    this._admin.searchUsers(query).subscribe({
      next: ({ result, meta }) => {
        this.users.set(result.items);
        this.totalCount.set(meta.totalCount);
        this.totalPages.set(meta.totalPages);
        this.loading.set(false);
      },
      error: () => { this._notify.error('Impossible de charger les utilisateurs.'); this.loading.set(false); },
    });
  }
}
