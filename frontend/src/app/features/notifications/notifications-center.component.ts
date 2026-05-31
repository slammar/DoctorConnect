import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  NotificationDto,
  UserNotificationsService,
} from '../../core/services/user-notifications.service';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../../core/models/api-response.model';

interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

@Component({
  selector: 'app-notifications-center',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, DatePipe, FormsModule],
  template: `
    <div class="notifications-page">
      <div class="page-header">
        <h1>Notifications</h1>
        @if (svc.hasUnread()) {
          <button class="btn-read-all" (click)="markAllRead()">
            <i class="bi bi-check2-all"></i> Tout marquer comme lu
          </button>
        }
      </div>

      <!-- Filters -->
      <div class="filters">
        <button
          class="filter-btn"
          [class.active]="filter() === 'all'"
          (click)="setFilter('all')"
        >Toutes</button>
        <button
          class="filter-btn"
          [class.active]="filter() === 'unread'"
          (click)="setFilter('unread')"
        >Non lues <span class="count-badge">{{ svc.unreadCount() }}</span></button>
        <select class="type-filter" [(ngModel)]="selectedType" (ngModelChange)="applyTypeFilter()">
          <option value="">Tous les types</option>
          <option value="0">Rendez-vous créé</option>
          <option value="1">Rappel</option>
          <option value="2">Annulé</option>
          <option value="3">Reprogrammé</option>
          <option value="4">Terminé</option>
          <option value="5">Confirmé</option>
        </select>
      </div>

      <!-- List -->
      <div class="notif-list">
        @if (svc.isLoading()) {
          <div class="loading">Chargement…</div>
        } @else if (items().length === 0) {
          <div class="empty-state">
            <i class="bi bi-bell-slash empty-icon"></i>
            <p>Aucune notification</p>
          </div>
        } @else {
          @for (n of items(); track n.id) {
            <div class="notif-item" [class.unread]="!n.isRead" (click)="onItemClick(n)">
              <i class="bi {{ iconFor(n) }} notif-type-icon"></i>
              <div class="notif-content">
                <div class="notif-message">{{ n.message }}</div>
                <div class="notif-meta">
                  <span class="notif-type-label">{{ n.typeLabel }}</span>
                  <span class="dot">·</span>
                  <span class="notif-date">{{ n.createdAt | date: 'dd MMM yyyy, HH:mm' }}</span>
                </div>
              </div>
              @if (!n.isRead) {
                <span class="unread-indicator"></span>
              }
            </div>
          }
        }
      </div>

      <!-- Pagination -->
      @if (totalPages() > 1) {
        <div class="pagination">
          <button [disabled]="page() === 1" (click)="changePage(page() - 1)">
            <i class="bi bi-chevron-left"></i>
          </button>
          <span>{{ page() }} / {{ totalPages() }}</span>
          <button [disabled]="page() === totalPages()" (click)="changePage(page() + 1)">
            <i class="bi bi-chevron-right"></i>
          </button>
        </div>
      }
    </div>
  `,
  styles: [`
    .notifications-page {
      max-width: 720px;
      margin: 0 auto;
      padding: 24px 16px;
    }

    .page-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 20px;

      h1 { font-size: 1.4rem; font-weight: 700; margin: 0; }
    }

    .btn-read-all {
      background: none;
      border: 1px solid var(--dc-primary, #0e9f8e);
      color: var(--dc-primary, #0e9f8e);
      padding: 6px 14px;
      border-radius: 8px;
      cursor: pointer;
      font-size: 13px;
      &:hover { background: #f0fdf9; }
    }

    .filters {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 16px;
      flex-wrap: wrap;
    }

    .filter-btn {
      background: none;
      border: 1px solid #e5e7eb;
      padding: 5px 14px;
      border-radius: 20px;
      cursor: pointer;
      font-size: 13px;
      color: #6b7280;
      display: flex;
      align-items: center;
      gap: 6px;
      transition: all 0.15s;

      &.active {
        background: var(--dc-primary, #0e9f8e);
        border-color: var(--dc-primary, #0e9f8e);
        color: #fff;
      }

      &:not(.active):hover { border-color: var(--dc-primary, #0e9f8e); color: var(--dc-primary, #0e9f8e); }
    }

    .count-badge {
      background: #ef4444;
      color: #fff;
      font-size: 10px;
      padding: 1px 5px;
      border-radius: 10px;
    }

    .type-filter {
      margin-left: auto;
      border: 1px solid #e5e7eb;
      border-radius: 8px;
      padding: 5px 10px;
      font-size: 13px;
      cursor: pointer;
    }

    .notif-list { display: flex; flex-direction: column; gap: 2px; }

    .notif-item {
      display: flex;
      align-items: flex-start;
      gap: 12px;
      padding: 14px 16px;
      border-radius: 10px;
      cursor: pointer;
      transition: background 0.1s;
      position: relative;

      &:hover { background: #f9fafb; }
      &.unread { background: #f0fdf9; }
    }

    .notif-type-icon {
      font-size: 1.1rem;
      color: var(--dc-primary, #0e9f8e);
      margin-top: 2px;
      flex-shrink: 0;
    }

    .notif-content { flex: 1; min-width: 0; }

    .notif-message {
      font-size: 14px;
      color: #111;
      line-height: 1.45;
      word-break: break-word;
    }

    .notif-meta {
      display: flex;
      align-items: center;
      gap: 6px;
      margin-top: 4px;
      font-size: 12px;
      color: #9ca3af;

      .notif-type-label { color: var(--dc-primary, #0e9f8e); }
    }

    .dot { color: #d1d5db; }

    .unread-indicator {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: var(--dc-primary, #0e9f8e);
      flex-shrink: 0;
      margin-top: 5px;
    }

    .empty-state {
      text-align: center;
      padding: 48px 16px;
      color: #9ca3af;

      .empty-icon { font-size: 2.5rem; display: block; margin-bottom: 12px; }
      p { font-size: 14px; margin: 0; }
    }

    .loading { text-align: center; padding: 32px; color: #9ca3af; font-size: 14px; }

    .pagination {
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 16px;
      margin-top: 24px;

      button {
        background: none;
        border: 1px solid #e5e7eb;
        border-radius: 8px;
        padding: 6px 12px;
        cursor: pointer;
        &:disabled { opacity: 0.4; cursor: not-allowed; }
        &:not(:disabled):hover { border-color: var(--dc-primary, #0e9f8e); }
      }

      span { font-size: 13px; color: #6b7280; }
    }
  `],
})
export class NotificationsCenterComponent implements OnInit {
  readonly svc  = inject(UserNotificationsService);
  private readonly _http = inject(HttpClient);

  readonly filter      = signal<'all' | 'unread'>('all');
  readonly items       = signal<NotificationDto[]>([]);
  readonly page        = signal(1);
  readonly totalPages  = signal(1);
  selectedType         = '';

  private readonly _baseUrl = `${environment.apiBaseUrl}/notifications`;

  ngOnInit(): void {
    this._load();
  }

  setFilter(f: 'all' | 'unread'): void {
    this.filter.set(f);
    this.page.set(1);
    this._load();
  }

  applyTypeFilter(): void {
    this.page.set(1);
    this._load();
  }

  changePage(p: number): void {
    this.page.set(p);
    this._load();
  }

  markAllRead(): void {
    this.svc.markAllAsRead();
    this.items.update((list) => list.map((n) => ({ ...n, isRead: true })));
  }

  onItemClick(n: NotificationDto): void {
    this.svc.navigateFromNotification(n);
    this.items.update((list) =>
      list.map((item) => (item.id === n.id ? { ...item, isRead: true } : item)),
    );
  }

  iconFor(n: NotificationDto): string {
    switch (n.type) {
      case 0: return 'bi-calendar-plus';
      case 1: return 'bi-alarm';
      case 2: return 'bi-calendar-x';
      case 3: return 'bi-calendar-event';
      case 4: return 'bi-check-circle';
      case 5: return 'bi-calendar-check';
      default: return 'bi-bell';
    }
  }

  private _load(): void {
    this.svc.isLoading.set(true);
    const params: Record<string, string> = {
      page:     String(this.page()),
      pageSize: '20',
    };
    if (this.filter() === 'unread') params['unreadOnly'] = 'true';
    if (this.selectedType)          params['type']        = this.selectedType;

    this._http
      .get<ApiResponse<{ items: NotificationDto[]; totalCount: number; totalPages: number }>>(
        this._baseUrl,
        { params },
      )
      .subscribe({
        next: (res) => {
          if (res.success && res.data) {
            this.items.set(res.data.items ?? []);
            this.totalPages.set(res.data.totalPages ?? 1);
          }
          this.svc.isLoading.set(false);
        },
        error: () => this.svc.isLoading.set(false),
      });
  }
}
