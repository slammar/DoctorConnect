import { HttpClient } from '@angular/common/http';
import {
  Injectable,
  OnDestroy,
  computed,
  inject,
  signal
} from '@angular/core';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, filter, take, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  AuthResponse,
  ForgotPasswordRequest,
  LoginRequest,
  RefreshTokenRequest,
  RegisterDoctorRequest,
  RegisterPatientRequest,
  RegisterRequest,
  ResetPasswordRequest,
  UserInfo,
  VerifyPhoneRequest,
} from '../models/auth.model';
import { TokenService } from './token.service';
import { NotificationService } from './notification.service';

@Injectable({ providedIn: 'root' })
export class AuthService implements OnDestroy {
  private readonly _http          = inject(HttpClient);
  private readonly _token         = inject(TokenService);
  private readonly _router        = inject(Router);
  private readonly _notifications = inject(NotificationService);

  private readonly _baseUrl = `${environment.apiBaseUrl}/auth`;

  readonly currentUser = signal<UserInfo | null>(null);
  readonly isAuthenticated = computed(() => this.currentUser() !== null);
  readonly userRole = computed(() => this.currentUser()?.role ?? null);

  private readonly _sessionRestored = new BehaviorSubject<boolean>(false);

  /**
   * FIX 1: make it replay-safe for guards (prevents race condition on refresh)
   */
  readonly sessionReady$ = this._sessionRestored.asObservable();

  private _refreshTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    this._restoreSession();
  }

  ngOnDestroy(): void {
    this._clearRefreshTimer();
  }

  // ── Public API ────────────────────────────────────────────────────────────

  login(request: LoginRequest): Observable<ApiResponse<AuthResponse>> {
    return this._http
      .post<ApiResponse<AuthResponse>>(`${this._baseUrl}/login`, request)
      .pipe(tap((res) => this._handleAuthResponse(res)));
  }

  register(request: RegisterRequest): Observable<ApiResponse<AuthResponse>> {
    return this._http
      .post<ApiResponse<AuthResponse>>(`${this._baseUrl}/register`, request)
      .pipe(tap((res) => this._handleAuthResponse(res)));
  }

  registerPatient(request: RegisterPatientRequest): Observable<ApiResponse<AuthResponse>> {
    return this._http
      .post<ApiResponse<AuthResponse>>(`${this._baseUrl}/register/patient`, request)
      .pipe(tap((res) => this._handleAuthResponse(res)));
  }

  forgotPassword(request: ForgotPasswordRequest): Observable<ApiResponse<null>> {
    return this._http.post<ApiResponse<null>>(`${this._baseUrl}/forgot-password`, request);
  }

  resetPassword(request: ResetPasswordRequest): Observable<ApiResponse<null>> {
    return this._http.post<ApiResponse<null>>(`${this._baseUrl}/reset-password`, request);
  }

  registerDoctor(request: RegisterDoctorRequest): Observable<ApiResponse<AuthResponse>> {
    return this._http
      .post<ApiResponse<AuthResponse>>(`${this._baseUrl}/register/doctor`, request)
      .pipe(tap((res) => this._handleAuthResponse(res)));
  }

  refreshToken(): Observable<ApiResponse<AuthResponse>> {
    const refreshToken = this._token.getRefreshToken();
    const body: RefreshTokenRequest = { refreshToken: refreshToken ?? '' };

    return this._http
      .post<ApiResponse<AuthResponse>>(`${this._baseUrl}/refresh-token`, body, {
        headers: { 'X-Skip-Loading': 'true' },
      })
      .pipe(
        tap((res) => {
          //alert('7. refreshToken() RESPONSE RECEIVED');
          if (!res.success || !res.data) return;
          alert('8. RESPONSE SUCCESS');
          this._token.setAccessToken(res.data.accessToken);
          this._token.setRefreshToken(res.data.refreshToken);

          this.currentUser.set(this._token.decodeUserInfo());

          this._scheduleProactiveRefresh();
        }),
      );
  }

  logout(reason?: string): void {
    alert('11. LOGOUT CALLED');
    this._clearRefreshTimer();
    const refreshToken = this._token.getRefreshToken();

    if (refreshToken) {
      this._http
        .post(`${this._baseUrl}/logout`, { refreshToken }, {
          headers: { 'X-Skip-Loading': 'true' },
        })
        .subscribe({ error: () => {} });
    }

    this._token.clearTokens();
    this.currentUser.set(null);

    this._router.navigate(['/auth/login'], { queryParams: reason ? { reason } : {} });
  }

  readonly isUnverified = computed(() => {
    const user = this.currentUser();
    return user !== null && !user.isEmailVerified;
  });

  sendVerification(): Observable<ApiResponse<null>> {
    return this._http.post<ApiResponse<null>>(`${this._baseUrl}/send-verification`, {});
  }

  verifyPhone(request: VerifyPhoneRequest): Observable<ApiResponse<AuthResponse>> {
    return this._http
      .post<ApiResponse<AuthResponse>>(`${this._baseUrl}/verify-phone`, request)
      .pipe(tap((res) => this._handleAuthResponse(res)));
  }

  changePassword(currentPassword: string, newPassword: string, confirmPassword: string): Observable<ApiResponse<null>> {
    return this._http.post<ApiResponse<null>>(`${this._baseUrl}/change-password`, {
      currentPassword,
      newPassword,
      confirmPassword,
    });
  }

  verifyEmail(token: string): Observable<ApiResponse<null>> {
    return this._http.get<ApiResponse<null>>(`${this._baseUrl}/verify-email`, {
      params: { token },
    });
  }

  hasRole(...roles: string[]): boolean {
    const role = this.userRole();
    return role !== null && roles.includes(role);
  }

  // ── PRIVATE ───────────────────────────────────────────────────────────────

  private _handleAuthResponse(res: ApiResponse<AuthResponse>): void {
    if (!res.success || !res.data) return;

    this._token.setAccessToken(res.data.accessToken);
    this._token.setRefreshToken(res.data.refreshToken);

    this.currentUser.set(this._token.decodeUserInfo());

    this._scheduleProactiveRefresh();
  }

  private _restoreSession(): void {

  //alert('1. _restoreSession START');

  const refreshToken = this._token.getRefreshToken();

  //alert('2. Refresh token exists: ' + !!refreshToken);

  if (!refreshToken) {
   // alert('3. NO REFRESH TOKEN');
    this._sessionRestored.next(true);
    return;
  }

  //alert('4. Calling refreshToken API');

  this.refreshToken().subscribe({
    next: () => {
    //  alert('5. REFRESH SUCCESS');
      this._sessionRestored.next(true);
    },
    error: (err) => {
     // alert('6. REFRESH FAILED');

      //console.log(err);

      this._token.clearTokens();
      this._sessionRestored.next(true);
    },
  });
}

  private _scheduleProactiveRefresh(): void {
    this._clearRefreshTimer();

    const ttlSeconds = this._token.getTokenTtlSeconds();
    const refreshInMs = Math.max(0, (ttlSeconds - 300) * 1000);

    if (ttlSeconds <= 0) return;

    this._refreshTimer = setTimeout(() => {
      this.refreshToken().subscribe({
        error: () => {
          this._notifications.warning('Votre session a expiré. Veuillez vous reconnecter.');
          this.logout('session_expired');
        },
      });
    }, refreshInMs);
  }

  private _clearRefreshTimer(): void {
    if (this._refreshTimer) {
      clearTimeout(this._refreshTimer);
      this._refreshTimer = undefined;
    }
  }
}