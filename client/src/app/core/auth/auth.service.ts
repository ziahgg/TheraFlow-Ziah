import { HttpClient } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';
import { Observable, catchError, of, switchMap, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, LoginRequest, MeResponse } from '../models/auth.model';
import { CurrentUser } from '../models/user.model';
import { Role } from '../models/user.model';

/**
 * Token lives primarily in memory (this service's private field) — never read from storage on
 * every request the way a naive localStorage-per-call approach would. sessionStorage holds a
 * *copy* solely so a page reload (which wipes memory) has something to restore from; it is never
 * trusted blindly. On every app start, `restoreSession()` re-validates whatever was persisted by
 * calling GET /auth/me — an expired or tampered token is rejected there, not assumed valid from a
 * client-side JWT decode. Login itself also finishes with a /me call, so there is exactly one
 * code path that turns a token into a CurrentUser.
 *
 * This is a deliberate middle ground given TheraFlow's Api issues a bearer token in the response
 * body rather than an httpOnly refresh cookie (see client/README.md for the tradeoff this
 * implies) — the sessionStorage copy is exactly as exposed to XSS as any token an interceptor
 * attaches to requests already is.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private static readonly STORAGE_KEY = 'theraflow.token';

  private token: string | null = null;
  private readonly currentUserSignal = signal<CurrentUser | null>(null);

  readonly currentUser = this.currentUserSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.currentUserSignal() !== null);

  constructor(private readonly http: HttpClient) {}

  getToken(): string | null {
    return this.token;
  }

  hasRole(role: Role): boolean {
    return this.currentUserSignal()?.roles.includes(role) ?? false;
  }

  login(request: LoginRequest): Observable<CurrentUser> {
    return this.http.post<AuthResponse>(`${environment.apiBaseUrl}/auth/login`, request).pipe(
      tap((response) => this.setToken(response.token)),
      switchMap(() => this.fetchCurrentUser()),
    );
  }

  logout(): void {
    this.token = null;
    sessionStorage.removeItem(AuthService.STORAGE_KEY);
    this.currentUserSignal.set(null);
  }

  /** Called once at app startup. Restores the in-memory token from sessionStorage (if any) and
   * re-validates it against the Api rather than trusting the persisted copy. Never throws —
   * a missing/expired/invalid token just leaves the user logged out. */
  restoreSession(): Observable<void> {
    const persisted = sessionStorage.getItem(AuthService.STORAGE_KEY);
    if (!persisted) {
      return of(void 0);
    }

    this.token = persisted;

    return this.fetchCurrentUser().pipe(
      switchMap(() => of(void 0)),
      catchError(() => {
        this.logout();
        return of(void 0);
      }),
    );
  }

  private fetchCurrentUser(): Observable<CurrentUser> {
    return this.http.get<MeResponse>(`${environment.apiBaseUrl}/auth/me`).pipe(
      tap((me) => this.currentUserSignal.set(me)),
    );
  }

  private setToken(token: string): void {
    this.token = token;
    sessionStorage.setItem(AuthService.STORAGE_KEY, token);
  }
}
