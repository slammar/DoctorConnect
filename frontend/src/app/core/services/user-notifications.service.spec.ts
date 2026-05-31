import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { UserNotificationsService, NotificationDto } from './user-notifications.service';
import { TokenService } from './token.service';
import { NotificationService } from './notification.service';
import { environment } from '../../../../environments/environment';

const STUB_NOTIFICATION: NotificationDto = {
  id:            'notif-1',
  type:          0,
  typeLabel:     'AppointmentCreated',
  channel:       2,
  channelLabel:  'InApp',
  message:       'Votre rendez-vous a été créé.',
  isRead:        false,
  readAt:        null,
  isSent:        true,
  sentAt:        null,
  createdAt:     '2026-04-20T09:00:00Z',
  appointmentId: 'appt-1',
};

describe('UserNotificationsService', () => {
  let service: UserNotificationsService;
  let http: HttpTestingController;
  let tokenSpy: jasmine.SpyObj<TokenService>;

  beforeEach(() => {
    tokenSpy = jasmine.createSpyObj('TokenService', ['getAccessToken']);
    tokenSpy.getAccessToken.and.returnValue('fake-token');

    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule, RouterTestingModule],
      providers: [
        UserNotificationsService,
        { provide: TokenService, useValue: tokenSpy },
        NotificationService,
      ],
    });
    service = TestBed.inject(UserNotificationsService);
    http    = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    service.ngOnDestroy();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('loadNotifications', () => {
    it('should GET /notifications and update notifications signal', () => {
      const stub = {
        success: true,
        data: {
          items: [STUB_NOTIFICATION],
          totalCount: 1, page: 1, pageSize: 20, totalPages: 1,
        },
        message: null, traceId: null,
      };

      service.loadNotifications(1);

      const req = http.expectOne((r) => r.url.includes('/notifications'));
      expect(req.request.method).toBe('GET');
      expect(req.request.headers.get('X-Skip-Loading')).toBe('true');
      req.flush(stub);

      expect(service.notifications()).toEqual([STUB_NOTIFICATION]);
    });
  });

  describe('hasUnread / badgeLabel', () => {
    it('hasUnread should be false when no notifications', () => {
      expect(service.hasUnread()).toBeFalse();
    });

    it('hasUnread should be true when unread notifications exist', () => {
      // Seed internal state through loadNotifications
      const stub = {
        success: true,
        data: {
          items: [STUB_NOTIFICATION], // isRead: false
          totalCount: 1, page: 1, pageSize: 20, totalPages: 1,
        },
        message: null, traceId: null,
      };

      service.loadNotifications(1);
      const req = http.expectOne((r) => r.url.includes('/notifications'));
      req.flush(stub);

      expect(service.hasUnread()).toBeTrue();
    });

    it('badgeLabel returns "9+" when unread count exceeds 9', () => {
      // Stub loadUnreadCount
      service['_unreadCount'].set(10);
      expect(service.badgeLabel()).toBe('9+');
    });

    it('badgeLabel returns the count as string when ≤ 9', () => {
      service['_unreadCount'].set(5);
      expect(service.badgeLabel()).toBe('5');
    });
  });
});
