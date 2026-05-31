import { HttpClient } from '@angular/common/http';
import {
  Injectable,
  OnDestroy,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { environment } from '../../../environments/environment';
import { NotificationService } from './notification.service';
import { TokenService } from './token.service';
import { ApiResponse } from '../models/api-response.model';

export interface NotificationDto {
  id: string;
  type: number;
  typeLabel: string;
  channel: number;
  channelLabel: string;
  message: string;
  isRead: boolean;
  readAt: string | null;
  isSent: boolean;
  sentAt: string | null;
  createdAt: string;
  appointmentId: string | null;
}

export interface NotificationPreferencesDto {
  smsEnabled: boolean;
  emailEnabled: boolean;
  inAppEnabled: boolean;
  muteSound: boolean;
  language: number; // 0=French, 1=Arabic
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

@Injectable({ providedIn: 'root' })
export class UserNotificationsService implements OnDestroy {
  private readonly _http    = inject(HttpClient);
  private readonly _token   = inject(TokenService);
  private readonly _toast   = inject(NotificationService);
  private readonly _router  = inject(Router);

  private readonly _baseUrl = `${environment.apiBaseUrl}/notifications`;

  // ── Reactive state ────────────────────────────────────────────────────────
  readonly notifications  = signal<NotificationDto[]>([]);
  readonly unreadCount    = signal<number>(0);
  readonly isLoading      = signal<boolean>(false);

  readonly hasUnread = computed(() => this.unreadCount() > 0);
  readonly badgeLabel = computed(() => {
    const count = this.unreadCount();
    return count > 9 ? '9+' : count > 0 ? String(count) : '';
  });

  // ── SignalR connection ─────────────────────────────────────────────────────
  private _hubConnection: any = null;
  private _audio: HTMLAudioElement | null = null;

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  ngOnDestroy(): void {
    this.disconnect();
  }

  // ── API calls ─────────────────────────────────────────────────────────────

  loadNotifications(page = 1, unreadOnly?: boolean): void {
    this.isLoading.set(true);
    const params: Record<string, string> = { page: String(page), pageSize: '20' };
    if (unreadOnly) params['unreadOnly'] = 'true';

    this._http
      .get<ApiResponse<PagedResult<NotificationDto>>>(this._baseUrl, {
        params,
        headers: { 'X-Skip-Loading': 'true' },
        observe: 'response',
      })
      .subscribe({
        next: (res) => {
          if (res.body?.success && res.body.data) {
            this.notifications.set(res.body.data.items ?? []);
            const serverUnread = parseInt(res.headers.get('X-Unread-Count') ?? '-1', 10);
            this.unreadCount.set(
              serverUnread >= 0
                ? serverUnread
                : (res.body.data.items ?? []).filter((n) => !n.isRead).length,
            );
          }
          this.isLoading.set(false);
        },
        error: () => this.isLoading.set(false),
      });
  }

  loadUnreadCount(): void {
    this._http
      .get<ApiResponse<PagedResult<NotificationDto>>>(this._baseUrl, {
        params: { page: '1', pageSize: '1', unreadOnly: 'true' },
        headers: { 'X-Skip-Loading': 'true' },
      })
      .subscribe({
        next: (res) => {
          if (res.success && res.data)
            this.unreadCount.set(res.data.totalCount ?? 0);
        },
        error: () => {},
      });
  }

  markAsRead(id: string): void {
    this._http
      .put<ApiResponse<null>>(`${this._baseUrl}/${id}/read`, {})
      .subscribe({
        next: () => {
          this.notifications.update((list) =>
            list.map((n) => (n.id === id ? { ...n, isRead: true } : n)),
          );
          this.unreadCount.update((c) => Math.max(0, c - 1));
        },
        error: () => {},
      });
  }

  markAllAsRead(): void {
    this._http.put<ApiResponse<null>>(`${this._baseUrl}/read-all`, {}).subscribe({
      next: () => {
        this.notifications.update((list) => list.map((n) => ({ ...n, isRead: true })));
        this.unreadCount.set(0);
      },
      error: () => {},
    });
  }

  getPreferences() {
    return this._http.get<ApiResponse<NotificationPreferencesDto>>(
      `${this._baseUrl}/preferences`,
    );
  }

  savePreferences(prefs: NotificationPreferencesDto) {
    return this._http.put<ApiResponse<null>>(`${this._baseUrl}/preferences`, prefs);
  }

  navigateFromNotification(notif: NotificationDto): void {
    this.markAsRead(notif.id);
    if (notif.appointmentId) {
      this._router.navigate(['/appointments', notif.appointmentId]);
    }
  }

  // ── SignalR ───────────────────────────────────────────────────────────────

  async connect(): Promise<void> {
    try {
      // Dynamic import — avoids build error when @microsoft/signalr is not yet installed.
      // Run: npm install @microsoft/signalr
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      const signalR: any = await import(/* @vite-ignore */ '@microsoft/signalr').catch(() => null);
      if (!signalR) {
        console.warn('[UserNotificationsService] @microsoft/signalr not installed — real-time disabled.');
        return;
      }

      this._hubConnection = new signalR.HubConnectionBuilder()
        .withUrl(`${getHubBaseUrl()}/hubs/notifications`, {
          accessTokenFactory: () => this._token.getAccessToken() ?? '',
          withCredentials: true,
        })
        .withAutomaticReconnect([0, 2000, 10000, 30000])
        .build();

      this._hubConnection.on('NewNotification', (notif: NotificationDto) => {
        this.notifications.update((list) => [notif, ...list]);
        this.unreadCount.update((c) => c + 1);
        this._toast.info(notif.message);
        this._playSound();
        this._showBrowserNotification(notif);
      });

      await this._hubConnection.start();
    } catch (err) {
      console.warn('[UserNotificationsService] SignalR connect failed:', err);
    }
  }

  async disconnect(): Promise<void> {
    if (this._hubConnection) {
      try { await this._hubConnection.stop(); } catch { /* ignore */ }
      this._hubConnection = null;
    }
  }

  // ── Sound ─────────────────────────────────────────────────────────────────

  private _playSound(): void {
    try {
      if (!this._audio)
        this._audio = new Audio('/assets/sounds/notification.mp3');
      this._audio.currentTime = 0;
      this._audio.play().catch(() => {});
    } catch { /* ignore */ }
  }

  // ── Browser notification ──────────────────────────────────────────────────

  requestBrowserPermission(): void {
    if ('Notification' in window && Notification.permission === 'default')
      Notification.requestPermission();
  }

  private _showBrowserNotification(notif: NotificationDto): void {
    if (
      'Notification' in window &&
      Notification.permission === 'granted' &&
      document.visibilityState === 'hidden'
    ) {
      new Notification('DoctorConnect', { body: notif.message, icon: '/favicon.ico' });
    }
  }
}

function getHubBaseUrl(): string {
  // Remove /api/v1 suffix — SignalR hub is at the API root
  return environment.apiBaseUrl.replace(/\/api\/v1$/, '');
}
