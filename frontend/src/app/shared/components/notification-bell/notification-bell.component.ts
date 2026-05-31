import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import {
  NotificationDto,
  UserNotificationsService,
} from '../../../core/services/user-notifications.service';

@Component({
  selector: 'dc-notification-bell',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, DatePipe],
  template: `
    <!-- Bell trigger -->
    <div class="notif-wrapper" (click)="toggleDropdown($event)">
      <button class="action-btn" title="Notifications" [attr.aria-expanded]="open()">
        <i class="bi bi-bell"></i>
        @if (svc.hasUnread()) {
          <span class="notif-badge">{{ svc.badgeLabel() }}</span>
        }
      </button>

      <!-- Dropdown -->
      @if (open()) {
        <div class="notif-dropdown" (click)="$event.stopPropagation()">
          <div class="notif-header">
            <span class="notif-title">Notifications</span>
            @if (svc.hasUnread()) {
              <button class="notif-read-all" (click)="markAllRead()">Tout marquer lu</button>
            }
          </div>

          <div class="notif-list">
            @if (svc.isLoading()) {
              <div class="notif-empty">Chargement…</div>
            } @else if (preview().length === 0) {
              <div class="notif-empty">Aucune notification</div>
            } @else {
              @for (n of preview(); track n.id) {
                <div
                  class="notif-item"
                  [class.unread]="!n.isRead"
                  (click)="onItemClick(n)"
                >
                  <i class="bi {{ iconFor(n) }} notif-icon"></i>
                  <div class="notif-body">
                    <div class="notif-msg">{{ n.message }}</div>
                    <div class="notif-time">{{ n.createdAt | date: 'dd/MM HH:mm' }}</div>
                  </div>
                  @if (!n.isRead) {
                    <span class="unread-dot"></span>
                  }
                </div>
              }
            }
          </div>

          <div class="notif-footer">
            <a routerLink="/notifications" (click)="open.set(false)">Voir toutes les notifications</a>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .notif-wrapper {
      position: relative;
      display: inline-block;
    }

    .action-btn {
      position: relative;
      background: none;
      border: none;
      padding: 8px;
      cursor: pointer;
      border-radius: 8px;
      color: var(--dc-text-muted, #6b7280);
      font-size: 1.1rem;
      transition: background 0.15s;

      &:hover { background: var(--dc-gray-100, #f3f4f6); color: var(--dc-text, #111); }
    }

    .notif-badge {
      position: absolute;
      top: 4px;
      right: 4px;
      background: #ef4444;
      color: #fff;
      font-size: 10px;
      font-weight: 700;
      min-width: 16px;
      height: 16px;
      border-radius: 8px;
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 0 3px;
      line-height: 1;
    }

    .notif-dropdown {
      position: absolute;
      top: calc(100% + 8px);
      right: 0;
      width: 340px;
      background: #fff;
      border: 1px solid #e5e7eb;
      border-radius: 12px;
      box-shadow: 0 8px 30px rgba(0,0,0,.12);
      z-index: 9999;
      overflow: hidden;
    }

    .notif-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 12px 16px;
      border-bottom: 1px solid #f3f4f6;

      .notif-title { font-weight: 600; font-size: 14px; }

      .notif-read-all {
        background: none;
        border: none;
        cursor: pointer;
        font-size: 12px;
        color: var(--dc-primary, #0e9f8e);
        &:hover { text-decoration: underline; }
      }
    }

    .notif-list { max-height: 320px; overflow-y: auto; }

    .notif-item {
      display: flex;
      align-items: flex-start;
      gap: 10px;
      padding: 10px 16px;
      cursor: pointer;
      transition: background 0.1s;
      position: relative;

      &:hover { background: #f9fafb; }
      &.unread { background: #f0fdf9; }
    }

    .notif-icon {
      font-size: 1rem;
      color: var(--dc-primary, #0e9f8e);
      margin-top: 2px;
      flex-shrink: 0;
    }

    .notif-body {
      flex: 1;
      min-width: 0;

      .notif-msg {
        font-size: 13px;
        line-height: 1.4;
        color: #111;
        white-space: normal;
        word-break: break-word;
      }
      .notif-time { font-size: 11px; color: #9ca3af; margin-top: 2px; }
    }

    .unread-dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: var(--dc-primary, #0e9f8e);
      flex-shrink: 0;
      margin-top: 5px;
    }

    .notif-empty {
      padding: 24px;
      text-align: center;
      color: #9ca3af;
      font-size: 13px;
    }

    .notif-footer {
      padding: 10px 16px;
      border-top: 1px solid #f3f4f6;
      text-align: center;

      a {
        font-size: 13px;
        color: var(--dc-primary, #0e9f8e);
        text-decoration: none;
        &:hover { text-decoration: underline; }
      }
    }

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      .notif-dropdown { background: var(--dc-surface-raised); border-color: var(--dc-border); }
      .notif-header { border-bottom-color: var(--dc-border); .notif-title { color: var(--dc-text); } }
      .notif-item { &:hover { background: var(--dc-surface-alt); } &.unread { background: rgba(20,184,166,0.08); } }
      .notif-body { .notif-msg { color: var(--dc-text); } .notif-time { color: var(--dc-text-disabled); } }
      .notif-footer { border-top-color: var(--dc-border); }
      .notif-empty { color: var(--dc-text-disabled); }
    }
  `],
})
export class NotificationBellComponent implements OnInit {
  readonly svc    = inject(UserNotificationsService);
  private readonly _el = inject(ElementRef);

  readonly open   = signal(false);

  readonly preview = computed(() => this.svc.notifications().slice(0, 5));

  ngOnInit(): void {
    this.svc.loadNotifications(1);
  }

  toggleDropdown(event: Event): void {
    event.stopPropagation();
    this.open.update((v) => !v);
    if (this.open()) this.svc.loadNotifications(1);
  }

  markAllRead(): void {
    this.svc.markAllAsRead();
  }

  onItemClick(notif: NotificationDto): void {
    this.svc.navigateFromNotification(notif);
    this.open.set(false);
  }

  iconFor(n: NotificationDto): string {
    switch (n.type) {
      case 0: return 'bi-calendar-plus';
      case 1: return 'bi-alarm';
      case 2: return 'bi-calendar-x';
      case 3: return 'bi-calendar-event';
      case 4: return 'bi-check-circle';
      case 5: return 'bi-calendar-check';
      case 6: return 'bi-person-check';
      default: return 'bi-bell';
    }
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: Event): void {
    if (this.open() && !this._el.nativeElement.contains(event.target))
      this.open.set(false);
  }
}
