import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { AuthService } from './auth.service';
import { TokenService } from './token.service';
import { NotificationService } from './notification.service';
import { environment } from '../../../environments/environment';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;
  let notificationSpy: jasmine.SpyObj<NotificationService>;

  beforeEach(() => {
    notificationSpy = jasmine.createSpyObj('NotificationService', ['success', 'error']);

    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule, RouterTestingModule],
      providers: [
        AuthService,
        TokenService,
        { provide: NotificationService, useValue: notificationSpy },
      ],
    });
    service = TestBed.inject(AuthService);
    http    = TestBed.inject(HttpTestingController);

    // Flush the silent session-restore call made on construction
    const pending = http.match((r) => r.url.includes('refresh-token'));
    pending.forEach((r) => r.flush({ success: false }, { status: 401, statusText: 'Unauthorized' }));
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('isAuthenticated should be false initially', () => {
    expect(service.isAuthenticated()).toBeFalse();
  });

  describe('login', () => {
    it('should POST credentials and update currentUser on success', () => {
      const mockUser = { id: 'u1', email: 'test@test.tn', fullName: 'Test User', role: 'Patient' };
      const stub = {
        success: true,
        data: {
          accessToken:          'test.access.token',
          refreshToken:         'test.refresh.token',
          accessTokenExpiresAt: new Date(Date.now() + 900_000).toISOString(),
          user:                 mockUser,
        },
        message: null, traceId: null,
      };

      service.login({ email: 'test@test.tn', password: 'pass' }).subscribe((res) => {
        expect(res.user.email).toBe('test@test.tn');
      });

      const req = http.expectOne(`${environment.apiBaseUrl}/auth/login`);
      expect(req.request.method).toBe('POST');
      req.flush(stub);

      expect(service.isAuthenticated()).toBeTrue();
      expect(service.currentUser()?.email).toBe('test@test.tn');
    });

    it('should leave isAuthenticated false on 401', () => {
      service.login({ email: 'wrong@test.tn', password: 'bad' }).subscribe({
        error: () => {/* expected */},
      });

      const req = http.expectOne(`${environment.apiBaseUrl}/auth/login`);
      req.flush({ success: false, message: 'Invalid credentials' }, { status: 401, statusText: 'Unauthorized' });

      expect(service.isAuthenticated()).toBeFalse();
    });
  });

  describe('logout', () => {
    it('should clear currentUser and navigate to login', () => {
      // Manually set a user
      (service as any)._token.setAccessToken('tok');
      service['currentUser'].set({ id: 'u1', email: 'test@test.tn', fullName: 'T', role: 'Patient', isActive: true, isEmailVerified: true });

      service.logout();

      expect(service.isAuthenticated()).toBeFalse();
      expect(service.currentUser()).toBeNull();
    });
  });
});
