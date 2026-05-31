import { Injectable, signal } from '@angular/core';
import { jwtDecode } from 'jwt-decode';
import { JwtPayload, UserInfo } from '../models/auth.model';

/**
 * Manages JWT token storage and parsing.
 *
 * Storage strategy:
 *   - Access token: memory only (signal). Lost on page refresh — intentional.
 *     Refresh token is used to silently restore the session on next load.
 *   - Refresh token: localStorage.
 *     In a hardened production setup, move to an httpOnly cookie to prevent
 *     XSS theft; this requires backend `/auth/refresh` to read from cookie.
 */
@Injectable({ providedIn: 'root' })
export class TokenService {
  private static readonly REFRESH_TOKEN_KEY = 'dc_refresh_token';

  /** In-memory access token (not persisted — lost on refresh). */
  private readonly _accessToken = signal<string | null>(null);

  // ── Access token ──────────────────────────────────────────────────────────  AuthService.refreshToken()

  getAccessToken(): string | null {
    return this._accessToken();
  }

  setAccessToken(token: string): void {
    this._accessToken.set(token);
  }

  // ── Refresh token ─────────────────────────────────────────────────────────

  getRefreshToken(): string | null {
    try {
      return localStorage.getItem(TokenService.REFRESH_TOKEN_KEY);
    } catch {
      return null; // localStorage blocked (private browsing, storage quota)
    }
  }

  setRefreshToken(token: string): void {
    try {
      localStorage.setItem(TokenService.REFRESH_TOKEN_KEY, token);
    } catch {
      console.warn('[TokenService] Could not persist refresh token.');
    }
  }

  clearTokens(): void {
    this._accessToken.set(null);
    try {
      localStorage.removeItem(TokenService.REFRESH_TOKEN_KEY);
    } catch { /* ignore */ }
  }

  // ── JWT utilities ─────────────────────────────────────────────────────────

  /**
   * Decodes the current access token into a UserInfo object.
   * Returns null if no token is present or if the token is malformed.
   */
  decodeUserInfo(): UserInfo | null {
    const token = this.getAccessToken();
    if (!token) return null;

    try {
      const payload = jwtDecode<JwtPayload>(token);
      return {
        id:              payload.sub,
        email:           payload.email,
        firstName:       payload.given_name,
        lastName:        payload.family_name,
        fullName:        `${payload.given_name} ${payload.family_name}`.trim(),
        role:            payload.role,
        isActive:        payload.is_active         === 'True' || payload.is_active         === 'true',
        isEmailVerified: payload.is_email_verified === 'True' || payload.is_email_verified === 'true',
      };
    } catch {
      return null;
    }
  }

  /** Returns true if the access token exists and has not expired. */
  isTokenValid(): boolean {
    const token = this.getAccessToken();
    if (!token) return false;

    try {
      const { exp } = jwtDecode<JwtPayload>(token);
      // Add 30-second buffer to handle clock skew
      return Date.now() / 1000 < exp - 30;
    } catch {
      return false;
    }
  }

  /** Returns how many seconds until the access token expires (negative if expired). */
  getTokenTtlSeconds(): number {
    const token = this.getAccessToken();
    if (!token) return -1;

    try {
      const { exp } = jwtDecode<JwtPayload>(token);
      return exp - Date.now() / 1000;
    } catch {
      return -1;
    }
  }
}
