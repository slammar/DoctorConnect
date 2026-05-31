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
  AuditLogDto,
  AuditLogQuery,
} from '../../../core/services/admin.service';
import { NotificationService } from '../../../core/services/notification.service';

@Component({
  selector: 'dc-audit-logs',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  styles: [`
    .page-header { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 1rem; margin-bottom: 1.5rem; }
    .page-header h1 { font-size: 1.5rem; font-weight: 700; margin: 0; letter-spacing: -0.02em; }
    .page-header p  { color: var(--dc-text-muted); font-size: 0.875rem; margin: 0.25rem 0 0; }

    .filters-bar { display: flex; flex-wrap: wrap; gap: 0.75rem; margin-bottom: 1.25rem; }

    .table-card {
      background: var(--dc-surface);
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius-lg);
      overflow: hidden;
    }

    table { margin: 0; font-size: 0.8125rem; }
    th { font-size: 0.72rem; font-weight: 600; text-transform: uppercase; letter-spacing: 0.05em; color: var(--dc-text-muted); border-bottom: 1px solid var(--dc-border); background: var(--dc-gray-50); }
    td { vertical-align: middle; }

    .badge-success { background: var(--dc-success-light); color: var(--dc-success); padding: 0.2em 0.6em; border-radius: var(--dc-radius-full); font-size: 0.72rem; font-weight: 600; }
    .badge-fail    { background: var(--dc-danger-light);  color: var(--dc-danger);  padding: 0.2em 0.6em; border-radius: var(--dc-radius-full); font-size: 0.72rem; font-weight: 600; }

    .action-pill { background: var(--dc-primary-50); color: var(--dc-primary); padding: 0.15em 0.55em; border-radius: var(--dc-radius-full); font-size: 0.72rem; font-weight: 600; }

    .pagination { display: flex; gap: 0.25rem; justify-content: center; padding: 1rem; border-top: 1px solid var(--dc-border); }

    .detail-modal .json-pre { background: var(--dc-gray-50); border: 1px solid var(--dc-border); border-radius: var(--dc-radius-sm); padding: 0.75rem; font-size: 0.78rem; max-height: 200px; overflow: auto; white-space: pre-wrap; word-break: break-all; }

    .modal-overlay { position: fixed; inset: 0; background: rgba(15,23,42,.55); backdrop-filter: blur(4px); z-index: var(--dc-z-modal); display: flex; align-items: center; justify-content: center; padding: 1rem; }
    .modal-card    { background: var(--dc-surface); border-radius: var(--dc-radius-lg); padding: 1.75rem; max-width: 640px; width: 100%; box-shadow: var(--dc-shadow-lg); max-height: 90vh; overflow-y: auto; }
  `],
  template: `
    <div class="page-header fade-in-up">
      <div>
        <h1>Journal d'audit</h1>
        <p>{{ totalCount() }} entrée(s)</p>
      </div>
    </div>

    <!-- Filters -->
    <div class="filters-bar">
      <input class="form-control form-control-sm" type="text" placeholder="Type d'entité…" [(ngModel)]="entityTypeFilter" (ngModelChange)="onFilter()" style="max-width: 180px">
      <input class="form-control form-control-sm" type="text" placeholder="Action…" [(ngModel)]="actionFilter" (ngModelChange)="onFilter()" style="max-width: 180px">
      <input class="form-control form-control-sm" type="datetime-local" [(ngModel)]="fromFilter" (ngModelChange)="onFilter()" style="max-width: 210px">
      <input class="form-control form-control-sm" type="datetime-local" [(ngModel)]="toFilter" (ngModelChange)="onFilter()" style="max-width: 210px">
      <button class="btn btn-outline-secondary btn-sm" (click)="resetFilters()">
        <i class="bi bi-x-lg me-1"></i>Réinitialiser
      </button>
    </div>

    <div class="table-card fade-in-up">
      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border" style="color: var(--dc-primary)"></div>
        </div>
      } @else if (!logs().length) {
        <div class="text-center py-5 text-muted">
          <i class="bi bi-journal-x fs-2 d-block mb-2"></i>
          Aucune entrée d'audit trouvée.
        </div>
      } @else {
        <div class="table-responsive">
          <table class="table table-hover">
            <thead>
              <tr>
                <th>Horodatage</th>
                <th>Utilisateur</th>
                <th>Action</th>
                <th>Entité</th>
                <th>IP</th>
                <th>Statut</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (log of logs(); track log.id) {
                <tr>
                  <td class="text-nowrap">{{ log.timestamp | date:'dd/MM/yy HH:mm:ss' }}</td>
                  <td>
                    <div>{{ log.userEmail ?? '—' }}</div>
                    @if (log.userRole) { <div class="text-muted small">{{ log.userRole }}</div> }
                  </td>
                  <td><span class="action-pill">{{ log.action }}</span></td>
                  <td>
                    <div>{{ log.entityType }}</div>
                    @if (log.entityId) { <div class="text-muted small">{{ log.entityId | slice:0:20 }}</div> }
                  </td>
                  <td class="text-muted small">{{ log.ipAddress ?? '—' }}</td>
                  <td>
                    @if (log.isSuccess) {
                      <span class="badge-success"><i class="bi bi-check-lg me-1"></i>OK</span>
                    } @else {
                      <span class="badge-fail"><i class="bi bi-x-lg me-1"></i>Échec</span>
                    }
                  </td>
                  <td>
                    <button class="btn btn-outline-secondary btn-sm" (click)="viewDetail(log)" title="Détails">
                      <i class="bi bi-eye"></i>
                    </button>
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

    <!-- Detail modal -->
    @if (selectedLog()) {
      <div class="modal-overlay" (click)="closeDetail()">
        <div class="modal-card detail-modal" (click)="$event.stopPropagation()">
          <div class="d-flex justify-content-between align-items-start mb-3">
            <div>
              <span class="action-pill">{{ selectedLog()!.action }}</span>
              <span class="ms-2 text-muted small">{{ selectedLog()!.entityType }} / {{ selectedLog()!.entityId ?? '—' }}</span>
            </div>
            <button class="btn btn-sm btn-outline-secondary" (click)="closeDetail()"><i class="bi bi-x-lg"></i></button>
          </div>

          <dl class="row mb-0" style="font-size: 0.8125rem">
            <dt class="col-4 text-muted">Horodatage</dt>
            <dd class="col-8">{{ selectedLog()!.timestamp | date:'dd/MM/yyyy HH:mm:ss' }}</dd>
            <dt class="col-4 text-muted">Utilisateur</dt>
            <dd class="col-8">{{ selectedLog()!.userEmail ?? '—' }} <small class="text-muted">({{ selectedLog()!.userRole ?? '—' }})</small></dd>
            <dt class="col-4 text-muted">IP</dt>
            <dd class="col-8">{{ selectedLog()!.ipAddress ?? '—' }}</dd>
            <dt class="col-4 text-muted">Correlation ID</dt>
            <dd class="col-8">{{ selectedLog()!.correlationId ?? '—' }}</dd>
            <dt class="col-4 text-muted">Statut</dt>
            <dd class="col-8">
              @if (selectedLog()!.isSuccess) {
                <span class="badge-success">Succès</span>
              } @else {
                <span class="badge-fail">Échec — {{ selectedLog()!.errorMessage }}</span>
              }
            </dd>
          </dl>

          @if (selectedLog()!.oldValue) {
            <div class="mt-3">
              <div class="fw-600 small mb-1">Ancienne valeur</div>
              <pre class="json-pre">{{ selectedLog()!.oldValue }}</pre>
            </div>
          }
          @if (selectedLog()!.newValue) {
            <div class="mt-2">
              <div class="fw-600 small mb-1">Nouvelle valeur</div>
              <pre class="json-pre">{{ selectedLog()!.newValue }}</pre>
            </div>
          }
        </div>
      </div>
    }
  `,
})
export class AuditLogsComponent implements OnInit {
  private readonly _admin  = inject(AdminService);
  private readonly _notify = inject(NotificationService);

  readonly loading     = signal(false);
  readonly logs        = signal<AuditLogDto[]>([]);
  readonly totalCount  = signal(0);
  readonly totalPages  = signal(0);
  readonly page        = signal(1);
  readonly selectedLog = signal<AuditLogDto | null>(null);

  entityTypeFilter = '';
  actionFilter     = '';
  fromFilter       = '';
  toFilter         = '';

  private _filterTimer: ReturnType<typeof setTimeout> | null = null;

  ngOnInit(): void { this._load(); }

  onFilter(): void {
    if (this._filterTimer) clearTimeout(this._filterTimer);
    this._filterTimer = setTimeout(() => { this.page.set(1); this._load(); }, 350);
  }

  resetFilters(): void {
    this.entityTypeFilter = '';
    this.actionFilter     = '';
    this.fromFilter       = '';
    this.toFilter         = '';
    this.page.set(1);
    this._load();
  }

  goPage(p: number): void { this.page.set(p); this._load(); }

  pageRange(): number[] {
    const total = this.totalPages();
    const cur   = this.page();
    const start = Math.max(1, cur - 2);
    const end   = Math.min(total, cur + 2);
    return Array.from({ length: end - start + 1 }, (_, i) => start + i);
  }

  viewDetail(log: AuditLogDto): void { this.selectedLog.set(log); }
  closeDetail(): void { this.selectedLog.set(null); }

  private _load(): void {
    this.loading.set(true);
    const query: AuditLogQuery = { page: this.page(), pageSize: 50 };
    if (this.entityTypeFilter) query.entityType = this.entityTypeFilter;
    if (this.actionFilter)     query.action     = this.actionFilter;
    if (this.fromFilter)       query.from        = new Date(this.fromFilter).toISOString();
    if (this.toFilter)         query.to          = new Date(this.toFilter).toISOString();

    this._admin.searchAuditLogs(query).subscribe({
      next: ({ result, meta }) => {
        this.logs.set(result.items);
        this.totalCount.set(meta.totalCount);
        this.totalPages.set(meta.totalPages);
        this.loading.set(false);
      },
      error: () => { this._notify.error('Impossible de charger le journal d\'audit.'); this.loading.set(false); },
    });
  }
}
