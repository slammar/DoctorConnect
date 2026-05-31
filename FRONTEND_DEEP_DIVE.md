# DoctorConnect — Frontend Deep Dive

> **Stack** : Angular 17 · Standalone Components · Bootstrap 5.3 · RxJS 7.8 · Angular Signals  
> **Dernière mise à jour** : 2026-05-09

---

## Table des matières

1. [Vue d'ensemble de l'architecture](#1-vue-densemble-de-larchitecture)
2. [Structure des fichiers](#2-structure-des-fichiers)
3. [Système de routing](#3-système-de-routing)
4. [Modèles de données TypeScript](#4-modèles-de-données-typescript)
5. [Services core](#5-services-core)
6. [Intercepteurs HTTP](#6-intercepteurs-http)
7. [Guards de navigation](#7-guards-de-navigation)
8. [Pages et composants features](#8-pages-et-composants-features)
9. [Composants partagés (Shared)](#9-composants-partagés-shared)
10. [Flux de données complets](#10-flux-de-données-complets)
11. [Patterns et concepts clés](#11-patterns-et-concepts-clés)

---

## 1. Vue d'ensemble de l'architecture

### Principe général

Le frontend est une **SPA Angular 17** qui communique avec le backend ASP.NET Core via des appels HTTP REST. L'application utilise les **Signals** (système réactif natif Angular 17) pour gérer l'état, et l'**architecture standalone** (pas de NgModules classiques).

### Rôles utilisateur supportés

| Rôle | Accès |
|------|-------|
| **Patient** | Chercher des médecins, prendre des rendez-vous, gérer son dossier médical |
| **Médecin** | Gérer son planning, confirmer/terminer des rendez-vous, voir ses stats |
| **Admin** | Gérer les utilisateurs, modérer les avis, voir les logs d'audit |
| **Staff** | Sous-ensemble admin (modération uniquement) |

### Technologies clés

- **Angular Signals** : état réactif sans Zone.js polling (`signal()`, `computed()`, `effect()`)
- **Standalone components** : chaque composant déclare ses propres imports
- **RxJS** : pour les flux HTTP et la gestion de la file d'attente du refresh token
- **ChangeDetectionStrategy.OnPush** : re-rendu minimal sur tous les composants
- **Lazy loading** : chaque feature module est chargé à la demande

---

## 2. Structure des fichiers

```
frontend/src/app/
│
├── app.config.ts              ← Configuration globale (interceptors, providers)
├── app.routes.ts              ← Routes principales (lazy-loaded)
│
├── core/
│   ├── guards/                ← Protection des routes
│   │   ├── auth.guard.ts      ← Requiert une authentification
│   │   ├── guest.guard.ts     ← Bloque les utilisateurs déjà connectés
│   │   ├── role.guard.ts      ← Vérifie le rôle de l'utilisateur
│   │   ├── doctor.guard.ts    ← Raccourci : auth + rôle Doctor
│   │   └── patient.guard.ts   ← Raccourci : auth + rôle Patient
│   │
│   ├── interceptors/          ← Middleware HTTP (s'exécutent sur chaque requête)
│   │   ├── auth.interceptor.ts        ← Ajoute le Bearer token + gère le 401
│   │   ├── correlation-id.interceptor.ts ← Ajoute X-Correlation-ID
│   │   ├── loading.interceptor.ts     ← Active/désactive le spinner
│   │   └── error.interceptor.ts       ← Gestion globale des erreurs HTTP
│   │
│   ├── models/                ← Interfaces TypeScript (types des données)
│   │   ├── api-response.model.ts  ← ApiResponse<T>, PagedResult<T>
│   │   ├── auth.model.ts          ← LoginRequest, AuthResponse, UserInfo
│   │   ├── appointment.model.ts   ← AppointmentSummary, AppointmentDetail
│   │   ├── doctor.model.ts        ← Doctor, DoctorDetail, TimeSlot, Specialty
│   │   ├── admin.model.ts         ← AdminStats, AuditLog, PendingDoctor
│   │   └── upload.model.ts        ← UploadResult, UploadState
│   │
│   ├── services/              ← Logique métier et appels API
│   │   ├── auth.service.ts              ← Session, login, register, tokens
│   │   ├── token.service.ts             ← Stockage JWT (mémoire + localStorage)
│   │   ├── token-refresh.service.ts     ← File d'attente 401
│   │   ├── appointment.service.ts       ← CRUD rendez-vous
│   │   ├── doctor.service.ts            ← Recherche, planning, créneaux
│   │   ├── patient.service.ts           ← Profil, historique médical, documents
│   │   ├── admin.service.ts             ← Administration
│   │   ├── review.service.ts            ← Avis patients
│   │   ├── upload.service.ts            ← Upload avatar avec progression
│   │   ├── loading.service.ts           ← État global du spinner
│   │   ├── notification.service.ts      ← Toasts (messages flash)
│   │   ├── user-notifications.service.ts ← Notifications in-app + SignalR
│   │   └── theme.service.ts             ← Thème dark/light/auto
│   │
│   └── utils/
│       └── api.utils.ts       ← unwrap<T>(), buildParams()
│
├── features/                  ← Pages de l'application (lazy-loaded)
│   ├── auth/                  ← Login, register, mot de passe oublié
│   ├── dashboard/             ← Tableau de bord role-aware
│   ├── doctors/               ← Annuaire et profil médecin
│   ├── appointments/          ← Gestion des rendez-vous
│   ├── patient/               ← Profil patient, historique, documents
│   ├── reviews/               ← Formulaire d'avis
│   ├── notifications/         ← Centre de notifications
│   ├── settings/              ← Préférences notifications
│   ├── admin/                 ← Panel d'administration
│   ├── home/                  ← Landing page publique
│   └── errors/                ← Pages 403, 404, maintenance
│
└── shared/                    ← Composants/pipes/validators réutilisables
    ├── components/
    │   ├── app-shell/         ← Layout principal (sidebar + topbar)
    │   ├── notification-bell/ ← Cloche avec badge non-lu
    │   ├── doctor-card/       ← Carte médecin réutilisable
    │   ├── rating-stars/      ← Affichage d'étoiles
    │   ├── avatar-upload/     ← Upload photo de profil
    │   └── loading-spinner/   ← Spinner global
    ├── pipes/
    │   ├── appointment-status.pipe.ts  ← Status enum → texte FR + classe CSS
    │   └── api-url.pipe.ts             ← Chemin relatif → URL absolue API
    └── validators/
        └── custom.validators.ts        ← emailOrPhone, getMessage()
```

---

## 3. Système de routing

**Fichier** : `app.routes.ts`

### Deux grandes zones

```typescript
// ─── ZONE PUBLIQUE (sans AppShell) ─────────────────────────────────────────
{ path: '',              component: LandingComponent }            // Page d'accueil
{ path: 'auth',         loadChildren: () => authRoutes }         // Login, register
{ path: 'doctors',      loadChildren: () => doctorPublicRoutes } // Annuaire public
{ path: 'forbidden',    component: ForbiddenComponent }          // 403
{ path: 'maintenance',  component: MaintenanceComponent }        // 503
{ path: '**',           component: NotFoundComponent }           // 404

// ─── ZONE PROTÉGÉE (avec AppShell) ─────────────────────────────────────────
{
  path: '',
  component: AppShellComponent,   // Le layout avec sidebar et topbar
  canActivate: [authGuard],       // Doit être connecté
  children: [
    { path: 'dashboard',      canActivate: [authGuard] }
    { path: 'appointments',   canActivate: [authGuard] }
    { path: 'patient',        canActivate: [patientGuard] }  // Patient seulement
    { path: 'doctor',         canActivate: [doctorGuard] }   // Médecin seulement
    { path: 'notifications',  canActivate: [authGuard] }
    { path: 'admin',          canActivate: [roleGuard], data: { roles: ['Admin'] } }
  ]
}
```

### Comment le lazy loading fonctionne

Quand l'utilisateur navigue vers `/appointments`, Angular charge dynamiquement le bundle JavaScript correspondant. Cela réduit le temps de chargement initial de l'application.

```typescript
// Angular ne charge le code QUE quand l'utilisateur navigue vers cette route
{ 
  path: 'appointments', 
  loadChildren: () => import('./features/appointments/appointments.routes')
                      .then(m => m.appointmentRoutes)
}
```

---

## 4. Modèles de données TypeScript

### 4.1 Réponse API universelle

**Fichier** : `core/models/api-response.model.ts`

Chaque appel au backend retourne ce format :

```typescript
interface ApiResponse<T> {
  success: boolean;
  data: T;
  message: string;
  traceId: string;
  errors?: Record<string, string[]>; // Erreurs de validation (champ → messages)
}

interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;  // Vient du header X-Total-Count
  totalPages: number;  // Vient du header X-Total-Pages
}
```

La fonction `unwrap<T>()` extrait le `.data` ou lance une erreur :

```typescript
// core/utils/api.utils.ts
function unwrap<T>(response: ApiResponse<T>): T {
  if (!response.success) throw new Error(response.message);
  return response.data;
}
```

### 4.2 Authentification

**Fichier** : `core/models/auth.model.ts`

```typescript
interface AuthResponse {
  accessToken: string;    // JWT 15 min
  refreshToken: string;   // Opaque 7 jours
  expiresAt: string;      // ISO 8601
  user: UserInfo;
}

interface UserInfo {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  role: 'Patient' | 'Doctor' | 'Admin' | 'Staff';
  isActive: boolean;
  isEmailVerified: boolean;
}

// Claims bruts extraits du JWT
interface JwtPayload {
  sub: string;               // userId
  email: string;
  given_name: string;        // firstName
  family_name: string;       // lastName
  role: string;              // "Doctor", "Patient", etc.
  is_active: string;         // "true" ou "false" (string dans le JWT)
  is_email_verified: string;
  exp: number;               // Expiry (Unix timestamp)
}
```

### 4.3 Rendez-vous

**Fichier** : `core/models/appointment.model.ts`

```typescript
// Status stocké comme nombre en DB, mais retourné comme string par l'API
type AppointmentStatus = 'Pending' | 'Confirmed' | 'Cancelled' | 'Completed' | 'NoShow' | 'Rescheduled';

interface AppointmentSummary {
  id: string;
  doctor: DoctorSummary;
  patient: PatientSummary;
  appointmentDate: string;  // "2026-05-20"
  startTime: string;        // "14:30:00"
  endTime: string;          // "15:00:00"
  status: AppointmentStatus;
  reasonForVisit: string;
  isVirtual: boolean;
}

interface CreateAppointmentRequest {
  doctorId: string;
  scheduledAt: string;   // ISO 8601 : "2026-05-20T14:30:00"
  reasonForVisit: string;
  isVirtual: boolean;
  isFirstVisit: boolean;
  notes?: string;
}
```

### 4.4 Médecin

**Fichier** : `core/models/doctor.model.ts`

```typescript
interface DoctorDetail {
  id: string;
  user: UserInfo;
  specialty: Specialty;
  licenseNumber: string;
  biography: string;
  yearsOfExperience: number;
  consultationFee: number;
  clinicName: string;
  city: string;
  isAvailable: boolean;
  isVerified: boolean;
  rating: number;
  totalReviews: number;
  consultationDurationMinutes: number;  // 15, 30, 45 ou 60
  workingHours: DoctorAvailability[];   // Planning hebdomadaire
  todayAvailableSlots: TimeSlot[];      // Créneaux du jour
}

interface TimeSlot {
  startTime: string;   // "09:00"
  endTime: string;     // "09:30"
  isAvailable: boolean;
  isBooked: boolean;   // Déjà réservé
  isBlocked: boolean;  // Plage bloquée (vacances, urgence...)
  isPast: boolean;     // Créneau dans le passé (aujourd'hui)
}
```

---

## 5. Services core

### 5.1 AuthService — La session utilisateur

**Fichier** : `core/services/auth.service.ts`

C'est le service le plus important de l'application. Il gère toute la session de l'utilisateur.

#### État réactif (Signals)

```typescript
// Ces valeurs sont accessibles partout dans l'application
readonly currentUser = signal<UserInfo | null>(null);
readonly isAuthenticated = computed(() => this.currentUser() !== null);
readonly userRole = computed(() => this.currentUser()?.role ?? null);

// BehaviorSubject qui émet une fois quand la session est restaurée au démarrage
readonly sessionReady$: Observable<void>;
```

#### Pourquoi deux types de stockage ?

| Token | Stockage | Raison |
|-------|----------|--------|
| **Access token** | Mémoire (Signal) | Protection XSS : un script malveillant ne peut pas le lire depuis le localStorage |
| **Refresh token** | localStorage (clé `dc_refresh_token`) | Doit survivre à un rechargement de page pour restaurer la session |

#### Méthodes clés

```typescript
// LOGIN : appel POST /auth/login, met à jour les signals
login(request: LoginRequest): Observable<AuthResponse>
// → stocke les tokens, met à jour currentUser, planifie le refresh proactif

// REGISTER
registerPatient(request: RegisterPatientRequest): Observable<AuthResponse>
registerDoctor(request: RegisterDoctorRequest): Observable<AuthResponse>

// REFRESH : appel POST /auth/refresh-token (rotation du token)
refreshToken(): Observable<AuthResponse>

// LOGOUT : révocation server-side, vidage des tokens locaux
logout(reason?: string): void

// VÉRIFICATION TÉLÉPHONE
sendVerification(): Observable<void>
verifyPhone(otp: string): Observable<AuthResponse>

// UTILITAIRE
hasRole(...roles: UserRole[]): boolean
```

#### Refresh proactif (évite les 401)

```typescript
// Appelé après chaque login/refresh
private _scheduleProactiveRefresh(expiresAt: string): void {
  const expiresAtMs = new Date(expiresAt).getTime();
  const refreshAt = expiresAtMs - Date.now() - 5 * 60 * 1000; // 5 min avant
  
  if (refreshAt > 0) {
    setTimeout(() => this.refreshToken().subscribe(), refreshAt);
  }
}
```

#### Restauration de session au démarrage

```typescript
// Appelé dans app.config.ts via APP_INITIALIZER
private _restoreSession(): void {
  const refreshToken = this._tokenService.getRefreshToken();
  
  if (!refreshToken) {
    this._sessionReady$.next(); // Pas de session → on continue
    return;
  }
  
  // Tente de renouveler silencieusement
  this.refreshToken().subscribe({
    next: () => this._sessionReady$.next(),
    error: () => {
      this._tokenService.clearTokens(); // Token expiré → nettoyer
      this._sessionReady$.next();
    }
  });
}
```

---

### 5.2 TokenService — Stockage des JWT

**Fichier** : `core/services/token.service.ts`

```typescript
// Accès token en mémoire (Signal)
private _accessToken = signal<string | null>(null);
getAccessToken(): string | null { return this._accessToken(); }
setAccessToken(token: string): void { this._accessToken.set(token); }

// Refresh token dans localStorage
getRefreshToken(): string | null {
  return localStorage.getItem('dc_refresh_token'); // try-catch pour mode privé
}
setRefreshToken(token: string): void {
  localStorage.setItem('dc_refresh_token', token);
}

clearTokens(): void {
  this._accessToken.set(null);
  localStorage.removeItem('dc_refresh_token');
}

// Décode le JWT pour extraire les claims (sans vérifier la signature)
decodeUserInfo(): UserInfo | null {
  const token = this._accessToken();
  if (!token) return null;
  const payload = jwtDecode<JwtPayload>(token);
  return { id: payload.sub, role: payload.role, ... };
}

// Durée de vie restante en secondes
getTokenTtlSeconds(): number {
  const token = this._accessToken();
  if (!token) return 0;
  const payload = jwtDecode<JwtPayload>(token);
  return payload.exp - Math.floor(Date.now() / 1000);
}
```

---

### 5.3 TokenRefreshService — Gestion des 401 concurrents

**Fichier** : `core/services/token-refresh.service.ts`

**Problème résolu** : Si 5 requêtes échouent avec 401 simultanément, on ne doit pas lancer 5 refresh en parallèle.

```
Requête A → 401 → Démarre le refresh
Requête B → 401 → Rejoint la file d'attente
Requête C → 401 → Rejoint la file d'attente

Refresh réussi →
  A reçoit le nouveau token, réessaie
  B reçoit le nouveau token, réessaie
  C reçoit le nouveau token, réessaie
```

```typescript
private _isRefreshing = false;
private _newToken$ = new Subject<string>(); // Broadcast du nouveau token

handleUnauthorized(failedReq, next, authService): Observable<HttpEvent<any>> {
  if (this._isRefreshing) {
    // Déjà en train de rafraîchir → attendre le résultat
    return this._newToken$.pipe(
      first(),
      switchMap(token => next(failedReq.clone({ setHeaders: { Authorization: `Bearer ${token}` } })))
    );
  }
  
  this._isRefreshing = true;
  
  return authService.refreshToken().pipe(
    switchMap(response => {
      const newToken = response.accessToken;
      this._newToken$.next(newToken);  // Notifie toutes les requêtes en attente
      this._isRefreshing = false;
      return next(failedReq.clone({ setHeaders: { Authorization: `Bearer ${newToken}` } }));
    }),
    catchError(err => {
      this._newToken$.error(err);    // Toutes les requêtes en attente reçoivent l'erreur
      this._newToken$ = new Subject<string>(); // Reset pour le prochain cycle
      this._isRefreshing = false;
      authService.logout('session_expired');
      return throwError(() => err);
    })
  );
}
```

---

### 5.4 DoctorService — Médecins et plannings

**Fichier** : `core/services/doctor.service.ts`

```typescript
// Cache des spécialités : un seul appel HTTP pour toute la session
private readonly _specialties$ = this._http
  .get<ApiResponse<Specialty[]>>(`/specialties`)
  .pipe(map(unwrap), shareReplay(1));

getSpecialties(): Observable<Specialty[]> {
  return this._specialties$; // Tous les composants partagent la même source
}

// Recherche paginée avec filtres
search(query: SearchDoctorsQuery): Observable<PagedApiResult<DoctorSummary>> {
  const params = buildParams(query); // Ignore les null/undefined
  return this._http.get('/api/v1/doctors', { params, observe: 'response' })
    .pipe(map(resp => extractPagedResult(resp))); // Lit les headers X-Total-*
}

// Créneaux disponibles pour une date
getAvailableSlots(doctorId: string, date: string): Observable<TimeSlot[]> {
  return this._http.get<ApiResponse<TimeSlot[]>>(
    `/api/v1/doctors/${doctorId}/slots`,
    { params: { date } }
  ).pipe(map(unwrap));
}

// Cache de profil propre (invalidé après mise à jour)
private _myProfile$: Observable<DoctorDetail> | null = null;

getMyProfile(skipLoading = false): Observable<DoctorDetail> {
  if (!this._myProfile$) {
    const headers = skipLoading ? { 'X-Skip-Loading': 'true' } : {};
    this._myProfile$ = this._http
      .get<ApiResponse<DoctorDetail>>('/api/v1/doctors/me', { headers })
      .pipe(map(unwrap), shareReplay(1));
  }
  return this._myProfile$;
}

invalidateMyProfile(): void {
  this._myProfile$ = null; // Prochain appel rechargera depuis le serveur
}
```

---

### 5.5 UserNotificationsService — Notifications temps réel

**Fichier** : `core/services/user-notifications.service.ts`

```typescript
// État réactif
readonly notifications = signal<NotificationDto[]>([]);
readonly unreadCount = signal<number>(0);
readonly hasUnread = computed(() => this.unreadCount() > 0);
readonly badgeLabel = computed(() => {
  const count = this.unreadCount();
  return count > 9 ? '9+' : count.toString();
});

// Connexion SignalR (WebSocket vers le backend)
async connect(userId: string): Promise<void> {
  const signalR = await import('@microsoft/signalr'); // Import dynamique
  
  this._connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/notifications', {
      accessTokenFactory: () => this._tokenService.getAccessToken() ?? ''
    })
    .withAutomaticReconnect([0, 2000, 10000, 30000]) // Reconnexion : 0s, 2s, 10s, 30s
    .build();
  
  // Écoute les événements du serveur
  this._connection.on('NewNotification', (notification: NotificationDto) => {
    this.notifications.update(prev => [notification, ...prev]);
    this.unreadCount.update(n => n + 1);
    
    // Notification native du navigateur (si onglet masqué)
    if (document.visibilityState === 'hidden') {
      new Notification('DoctorConnect', { body: notification.message });
    }
    
    // Son de notification
    this._playSound();
  });
  
  await this._connection.start();
}

// Navigation depuis une notification
navigateFromNotification(notif: NotificationDto): void {
  this.markAsRead(notif.id).subscribe();
  if (notif.appointmentId) {
    this._router.navigate(['/appointments', notif.appointmentId]);
  }
}
```

---

### 5.6 LoadingService — Spinner global

**Fichier** : `core/services/loading.service.ts`

**Problème** : Si on utilise un simple boolean, plusieurs requêtes simultanées créent des problèmes (la première qui se termine masque le spinner même si les autres sont encore en cours).

**Solution** : Un compteur de requêtes actives.

```typescript
private _activeRequests = signal<number>(0);
readonly isLoading = computed(() => this._activeRequests() > 0);

increment(): void { this._activeRequests.update(n => n + 1); }
decrement(): void { this._activeRequests.update(n => Math.max(0, n - 1)); }
```

**Debounce de 150ms** : Évite le "flash" du spinner sur les requêtes très rapides.

---

### 5.7 ThemeService — Thème dark/light

**Fichier** : `core/services/theme.service.ts`

```typescript
readonly mode = signal<'light' | 'dark' | 'auto'>(
  localStorage.getItem('dc-theme') as any ?? 'light'
);

readonly resolved = computed<'light' | 'dark'>(() => {
  if (this.mode() !== 'auto') return this.mode();
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
});

constructor() {
  // Effect : quand mode change → met à jour le DOM et localStorage
  effect(() => {
    const resolved = this.resolved();
    document.documentElement.setAttribute('data-theme', resolved);
    localStorage.setItem('dc-theme', this.mode());
  });
}

cycle(): void {
  const map: Record<typeof this.mode(), typeof this.mode()> = {
    'light': 'dark', 'dark': 'auto', 'auto': 'light'
  };
  this.mode.set(map[this.mode()]);
}
```

---

## 6. Intercepteurs HTTP

**Fichier** : `app.config.ts` — ordre d'exécution : corrélation → auth → error → loading

```typescript
provideHttpClient(
  withInterceptors([
    correlationIdInterceptor,  // 1er : ajoute l'ID de traçabilité
    authInterceptor,           // 2e : ajoute le token Bearer, gère les 401
    errorInterceptor,          // 3e : transforme les erreurs HTTP en toasts
    loadingInterceptor,        // 4e : active/désactive le spinner
  ])
)
```

### 6.1 Intercepteur de corrélation

**Fichier** : `core/interceptors/correlation-id.interceptor.ts`

```typescript
export const correlationIdInterceptor: HttpInterceptorFn = (req, next) => {
  // Génère un ID unique de 16 caractères hexadécimaux
  const id = Array.from(crypto.getRandomValues(new Uint8Array(8)))
    .map(b => b.toString(16).padStart(2, '0'))
    .join('');
  
  // Ajoute à toutes les requêtes pour le tracing distribué
  return next(req.clone({ setHeaders: { 'X-Correlation-ID': id } }));
};
```

**Pourquoi ?** Si une erreur se produit, le backend log l'ID. L'équipe peut retrouver tous les logs de cette requête précise.

### 6.2 Intercepteur d'authentification

**Fichier** : `core/interceptors/auth.interceptor.ts`

```typescript
// Ces routes ne nécessitent PAS de token
const PUBLIC_PATHS = ['/auth/login', '/auth/register', '/auth/refresh-token',
                      '/auth/forgot-password', '/auth/reset-password', '/specialties'];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const tokenService = inject(TokenService);
  const refreshService = inject(TokenRefreshService);
  const authService = inject(AuthService);
  
  // Route publique → passe directement
  if (PUBLIC_PATHS.some(p => req.url.includes(p))) {
    return next(req);
  }
  
  const token = tokenService.getAccessToken();
  if (!token) return next(req);
  
  // Ajoute le Bearer token
  const authReq = req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
  
  return next(authReq).pipe(
    catchError(err => {
      if (err.status === 401) {
        // Délègue la gestion du refresh à TokenRefreshService
        return refreshService.handleUnauthorized(req, next, authService);
      }
      return throwError(() => err);
    })
  );
};
```

### 6.3 Intercepteur d'erreurs

**Fichier** : `core/interceptors/error.interceptor.ts`

| Status HTTP | Action |
|-------------|--------|
| **0** (réseau) | Toast "Connexion impossible" |
| **400** (validation) | Toast warning (sauf si erreurs de champs → composant gère) |
| **403** (interdit) | Toast + navigation vers `/forbidden` |
| **404** (introuvable) | Toast warning, erreur re-propagée |
| **409** (conflit) | Toast warning |
| **429** (rate limit) | Toast "Trop de requêtes" |
| **503** (maintenance) | Navigation vers `/maintenance` |
| **5xx** (serveur) | Toast erreur + correlation ID |

```typescript
catchError((err: HttpErrorResponse) => {
  const notification = inject(NotificationService);
  const router = inject(Router);
  
  switch (err.status) {
    case 0:
      notification.error('Connexion impossible. Vérifiez votre connexion internet.');
      break;
    case 403:
      notification.error('Accès refusé.');
      router.navigate(['/forbidden']);
      break;
    case 503:
      router.navigate(['/maintenance']);
      return EMPTY; // Pas de toast pour la maintenance
    // ... autres cas
  }
  
  return throwError(() => err); // Re-propage pour que le composant puisse gérer
})
```

### 6.4 Intercepteur de loading

**Fichier** : `core/interceptors/loading.interceptor.ts`

```typescript
export const loadingInterceptor: HttpInterceptorFn = (req, next) => {
  const loadingService = inject(LoadingService);
  
  // Header X-Skip-Loading : évite le spinner pour les requêtes silencieuses
  if (req.headers.has('X-Skip-Loading')) {
    return next(req.clone({ headers: req.headers.delete('X-Skip-Loading') }));
  }
  
  loadingService.increment();
  return next(req).pipe(
    finalize(() => loadingService.decrement()) // Toujours décrémenté (succès ET erreur)
  );
};
```

---

## 7. Guards de navigation

### 7.1 AuthGuard

**Fichier** : `core/guards/auth.guard.ts`

```typescript
export const authGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  
  // IMPORTANT : attend que la session soit restaurée depuis localStorage
  // Sans cela, l'utilisateur serait redirigé vers /login au démarrage même connecté
  return authService.sessionReady$.pipe(
    map(() => {
      if (authService.isAuthenticated()) return true;
      
      // Redirige avec l'URL cible pour revenir après login
      return router.createUrlTree(['/auth/login'], {
        queryParams: { returnUrl: state.url }
      });
    })
  );
};
```

### 7.2 RoleGuard

**Fichier** : `core/guards/role.guard.ts`

```typescript
// Utilisé avec data: { roles: ['Doctor', 'Admin'] } sur la route
export const roleGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const allowedRoles: UserRole[] = route.data['roles'] ?? [];
  
  return authService.sessionReady$.pipe(
    map(() => {
      if (!authService.isAuthenticated()) {
        return router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } });
      }
      
      if (authService.hasRole(...allowedRoles)) return true;
      
      // Connecté mais mauvais rôle → page Forbidden
      return router.createUrlTree(['/forbidden']);
    })
  );
};
```

### 7.3 GuestGuard

**Fichier** : `core/guards/guest.guard.ts`

Empêche un utilisateur déjà connecté de revenir sur la page de login.

```typescript
export const guestGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);
  
  return authService.sessionReady$.pipe(
    map(() => {
      if (!authService.isAuthenticated()) return true; // OK : utilisateur non connecté
      return router.createUrlTree(['/appointments']); // Redirige les connectés
    })
  );
};
```

---

## 8. Pages et composants features

### 8.1 Auth — Authentification

#### LoginComponent

**Fichier** : `features/auth/login/login.component.ts`

**Rôle** : Page de connexion avec formulaire email/téléphone + mot de passe.

```typescript
// Formulaire réactif Angular
form = new FormGroup({
  identifier: new FormControl('', [Validators.required, DcValidators.emailOrPhone()]),
  password: new FormControl('', [Validators.required, Validators.minLength(8)]),
});

// État du composant
submitting = signal(false);
serverError = signal<string | null>(null);
showPassword = signal(false);
sessionExpired = signal(false); // Affiche une bannière si ?reason=session_expired
```

**Comportement lors du clic "Se connecter"** :

```
1. form.invalid ?
   → markAllAsTouched() → affiche les erreurs de validation → STOP

2. submitting.set(true) (désactive le bouton)

3. authService.login({ email: identifier, password }) ← appel HTTP

4. Succès → navigate([returnUrl || '/dashboard'])

5. Erreur HTTP 401 → serverError.set('Email ou mot de passe incorrect')
   Autre erreur → serverError.set(message)
   Toujours → submitting.set(false)
```

**Template HTML — sections principales** :

```html
<!-- Panneau gauche : branding DoctorConnect -->
<div class="branding-panel">...</div>

<!-- Panneau droit : formulaire -->
<div class="login-form">
  <!-- Bannière session expirée -->
  @if (sessionExpired()) {
    <div class="alert alert-warning">Votre session a expiré. Reconnectez-vous.</div>
  }
  
  <!-- Formulaire -->
  <form [formGroup]="form" (ngSubmit)="submit()">
    <input formControlName="identifier" placeholder="Email ou téléphone" />
    <input formControlName="password" [type]="showPassword() ? 'text' : 'password'" />
    
    <!-- Erreur serveur -->
    @if (serverError()) {
      <div class="alert alert-danger">{{ serverError() }}</div>
    }
    
    <button type="submit" [disabled]="submitting()">
      {{ submitting() ? 'Connexion...' : 'Se connecter' }}
    </button>
  </form>
</div>
```

#### RegisterComponent

Deux modes selon le rôle :
- **Patient** : email OU téléphone (au moins un requis), nom, prénom, date naissance, genre
- **Médecin** : email obligatoire + numéro de licence + spécialité (sélecteur avec `SpecialtySelectComponent`)

---

### 8.2 Dashboard — Tableau de bord

**Fichier** : `features/dashboard/dashboard.component.ts`

**Rôle** : Page d'accueil après login. Affiche du contenu différent selon le rôle.

```typescript
// Dérivés du signal currentUser
isPatient = computed(() => this.authService.userRole() === 'Patient');
isDoctor = computed(() => this.authService.userRole() === 'Doctor');
firstName = computed(() => this.authService.currentUser()?.firstName ?? '');

// Données chargées au démarrage
appointments = signal<AppointmentSummary[]>([]);
stats = signal<DoctorStatistics | null>(null);

// Totaux calculés automatiquement depuis appointments
_apptCounts = computed(() => ({
  upcoming:  this.appointments().filter(a => ['Pending', 'Confirmed'].includes(a.status)).length,
  completed: this.appointments().filter(a => a.status === 'Completed').length,
  pending:   this.appointments().filter(a => a.status === 'Pending').length,
}));
```

**Initialisation** :

```typescript
ngOnInit(): void {
  // Charge les 20 derniers rendez-vous
  this.appointmentService.getMyAppointments({ pageSize: 20 })
    .pipe(takeUntilDestroyed(this.destroyRef))
    .subscribe(result => this.appointments.set(result.items));
  
  // Si médecin : charge aussi le profil et les stats
  if (this.isDoctor()) {
    this.doctorService.getMyProfile(true) // true = X-Skip-Loading (silencieux)
      .subscribe(profile => {
        this.doctorService.getStatistics(profile.id, true)
          .subscribe(stats => this.stats.set(stats));
      });
  }
}
```

**Vue Patient** — affiche :
- 3 cartes stats : rendez-vous à venir, terminés, en attente
- Liste des 5 prochains rendez-vous
- Tuiles d'action rapide (nouveau RDV, trouver médecin)

**Vue Médecin** — affiche :
- 4 cartes stats : rendez-vous, terminés, note moyenne, revenus
- Prochains rendez-vous en attente de confirmation
- Actions rapides (planning, profil, statistiques)

**Vue Admin** — redirige vers `/admin`.

---

### 8.3 DoctorsListComponent — Annuaire des médecins

**Fichier** : `features/doctors/doctors-list/doctors-list.component.ts`

**Rôle** : Page publique de recherche de médecins. C'est la page la plus complexe du frontend.

#### État du composant

```typescript
// Résultats
doctors = signal<DoctorSummary[]>([]);
totalCount = signal<number>(0);

// Filtres (valeurs du formulaire)
searchText = '';
selectedCity = '';
selectedSpecialtyId = '';
isVirtual = false;
sortBy: 'Rating' | 'Fee' | '' = '';
currentPage = 1;
readonly pageSize = 12;

// Spécialités pour le dropdown
specialties = signal<Specialty[]>([]);
loading = signal<boolean>(false);
```

#### Recherche avec debounce

```typescript
private _searchTrigger$ = new Subject<void>();

ngOnInit(): void {
  // Charge les spécialités pour le dropdown
  this.doctorService.getSpecialties().subscribe(s => this.specialties.set(s));
  
  // Combine déclencheur immédiat (chargement initial) + debounce (saisie)
  merge(
    of(undefined),                              // Déclenche immédiatement au chargement
    this._searchTrigger$.pipe(debounceTime(350)) // Attend 350ms après la saisie
  ).pipe(
    switchMap(() => {
      this.loading.set(true);
      return this.doctorService.search(this._buildQuery());
    }),
    takeUntilDestroyed(this.destroyRef)
  ).subscribe(result => {
    this.doctors.set(result.items);
    this.totalCount.set(result.totalCount);
    this.loading.set(false);
  });
}

// Appelé à chaque frappe dans les champs de recherche
onInput(): void {
  this.currentPage = 1; // Retour à la première page
  this._searchTrigger$.next();
  this._syncUrlParams(); // Met à jour l'URL pour permettre le partage/bookmark
}
```

#### Template — structure principale

```html
<!-- En-tête public (logo + navigation) -->
<nav class="dc-navbar">...</nav>

<!-- Section héro avec barre de recherche -->
<section class="hero">
  <input [(ngModel)]="searchText" (input)="onInput()" placeholder="Nom du médecin..." />
  <select [(ngModel)]="selectedCity" (change)="onInput()">
    <option *ngFor="let city of tunisianCities">{{ city }}</option>
  </select>
  <dc-specialty-select [(ngModel)]="selectedSpecialtyId" (change)="onInput()" />
</section>

<!-- Filtres actifs (chips) -->
<div class="active-filters">
  @for (filter of getActiveFilters(); track filter.key) {
    <span class="chip">
      {{ filter.label }}
      <button (click)="clearFilter(filter.key)">×</button>
    </span>
  }
</div>

<!-- Grille de résultats -->
@if (loading()) {
  <!-- Squelettes de chargement -->
  @for (i of [1,2,3,4,5,6]; track i) {
    <div class="skeleton-card"></div>
  }
} @else if (doctors().length === 0) {
  <div class="empty-state">
    <p>Aucun médecin ne correspond à votre recherche.</p>
    <button (click)="resetFilters()">Effacer les filtres</button>
  </div>
} @else {
  @for (doctor of doctors(); track doctor.id) {
    <dc-doctor-card [doctor]="doctor" />
  }
}

<!-- Pagination -->
<dc-pagination [current]="currentPage" [total]="totalPages()" (pageChange)="goToPage($event)" />
```

---

### 8.4 DoctorDetailComponent — Profil médecin

**Fichier** : `features/doctors/doctor-detail/doctor-detail.component.ts`

**Rôle** : Page détaillée d'un médecin avec son profil et la possibilité de prendre un rendez-vous.

```typescript
doctor = signal<DoctorDetail | null>(null);
selectedDate = signal<string>(today());   // Date sélectionnée pour les créneaux
slots = signal<TimeSlot[]>([]);           // Créneaux disponibles
selectedSlot = signal<TimeSlot | null>(null); // Créneau choisi

// Quand l'utilisateur change la date → recharge les créneaux
loadSlots(date: string): void {
  this.doctorService.getAvailableSlots(this.doctorId, date).subscribe(
    slots => this.slots.set(slots)
  );
}

// Clic sur "Réserver" → navigue vers le formulaire de création
bookSlot(slot: TimeSlot): void {
  this.router.navigate(['/appointments/new'], {
    queryParams: {
      doctorId: this.doctor()!.id,
      date: this.selectedDate(),
      time: slot.startTime
    }
  });
}
```

---

### 8.5 AppointmentsListComponent — Liste des rendez-vous

**Fichier** : `features/appointments/appointments-list/appointments-list.component.ts`

```typescript
appointments = signal<AppointmentSummary[]>([]);
selectedStatus = signal<AppointmentStatus | 'All'>('All');
currentPage = signal(1);
totalPages = signal(1);
loading = signal(false);

loadAppointments(): void {
  this.loading.set(true);
  const query = {
    page: this.currentPage(),
    pageSize: 10,
    status: this.selectedStatus() === 'All' ? undefined : this.selectedStatus()
  };
  
  this.appointmentService.getMyAppointments(query).subscribe(result => {
    this.appointments.set(result.items);
    this.totalPages.set(result.totalPages);
    this.loading.set(false);
  });
}
```

**Template** — boutons de filtre par statut :

```html
<div class="status-filters">
  @for (status of ['All', 'Pending', 'Confirmed', 'Completed', 'Cancelled']; track status) {
    <button 
      [class.active]="selectedStatus() === status"
      (click)="filterByStatus(status)">
      {{ status | appointmentStatus }}
    </button>
  }
</div>

<!-- Cartes de rendez-vous -->
@for (appt of appointments(); track appt.id) {
  <div class="appointment-card" (click)="openDetail(appt.id)">
    <img [src]="appt.doctor.profilePictureUrl | apiUrl" [alt]="appt.doctor.name" />
    <div>
      <h4>Dr. {{ appt.doctor.firstName }} {{ appt.doctor.lastName }}</h4>
      <p>{{ appt.appointmentDate | date:'EEEE d MMMM yyyy' }}</p>
      <span [class]="'badge badge-' + (appt.status | appointmentStatus:'class')">
        {{ appt.status | appointmentStatus }}
      </span>
    </div>
  </div>
}
```

---

### 8.6 AppShellComponent — Layout principal

**Fichier** : `shared/components/app-shell/app-shell.component.ts`

C'est le layout wrapper de toutes les pages protégées. Il contient la **sidebar** et la **topbar**.

#### Structure HTML simplifiée

```html
<div class="app-shell">
  
  <!-- SIDEBAR (fixe à gauche) -->
  <aside class="sidebar" [class.open]="mobileOpen()">
    <!-- Logo -->
    <a routerLink="/" class="logo">DoctorConnect</a>
    
    <!-- Navigation filtrée par rôle -->
    @for (item of visibleNavItems(); track item.path) {
      @if (item.sectionLabel) {
        <div class="nav-section-label">{{ item.sectionLabel }}</div>
      }
      <a [routerLink]="item.path" routerLinkActive="active">
        <i [class]="'bi bi-' + item.icon"></i>
        {{ item.label }}
      </a>
    }
    
    <!-- Pied sidebar : nom + rôle + déconnexion -->
    <div class="user-footer">
      <img [src]="currentUser()?.profilePictureUrl | apiUrl" />
      <span>{{ currentUser()?.firstName }}</span>
      <button (click)="logout()">Déconnexion</button>
    </div>
  </aside>
  
  <!-- CONTENU PRINCIPAL -->
  <main class="main">
    
    <!-- TOPBAR -->
    <header class="topbar">
      <button class="mobile-menu" (click)="mobileOpen.set(!mobileOpen())">☰</button>
      <input placeholder="Rechercher un médecin..." />
      <button (click)="themeService.cycle()">{{ themeIcon() }}</button>
      <dc-notification-bell />
    </header>
    
    <!-- Bannière de vérification téléphone (si non vérifié) -->
    <dc-verification-banner />
    
    <!-- Page active -->
    <router-outlet />
    
  </main>
</div>
```

#### Navigation role-aware

```typescript
private readonly ALL_NAV_ITEMS = [
  { path: '/dashboard', icon: 'speedometer2', label: 'Tableau de bord', roles: ['all'] },
  { path: '/appointments', icon: 'calendar-check', label: 'Mes rendez-vous', roles: ['Patient'] },
  { path: '/patient/profile', icon: 'person', label: 'Mon profil', roles: ['Patient'] },
  { path: '/patient/history', icon: 'file-medical', label: 'Antécédents', roles: ['Patient'] },
  { path: '/doctor/appointments', icon: 'calendar', label: 'Rendez-vous', roles: ['Doctor'] },
  { path: '/doctor/schedule', icon: 'clock', label: 'Mon planning', roles: ['Doctor'] },
  { path: '/admin/users', icon: 'people', label: 'Utilisateurs', roles: ['Admin'] },
  // ...
];

visibleNavItems = computed(() => {
  const role = this.authService.userRole();
  return ALL_NAV_ITEMS.filter(item =>
    item.roles.includes('all') || item.roles.includes(role ?? '')
  );
});
```

---

### 8.7 NotificationsCenterComponent — Centre de notifications

**Fichier** : `features/notifications/notifications-center.component.ts`

```typescript
filter = signal<'all' | 'unread'>('all');
items = signal<NotificationDto[]>([]);
page = signal(1);
totalPages = signal(1);
selectedType = ''; // Filtre optionnel par type de notification

loadNotifications(): void {
  this.userNotifService.loadNotifications(
    this.page(),
    this.filter() === 'unread'
  ).subscribe(result => {
    this.items.set(result.items);
    this.totalPages.set(result.totalPages);
  });
}

onItemClick(notif: NotificationDto): void {
  // Marque comme lu + navigue vers le rendez-vous
  this.userNotifService.navigateFromNotification(notif);
}
```

**Template — icône selon le type de notification** :

```html
@for (notif of items(); track notif.id) {
  <div class="notif-item" [class.unread]="!notif.isRead" (click)="onItemClick(notif)">
    <!-- Icône selon le type -->
    <i class="bi bi-{{
      notif.type === 0 ? 'calendar-plus' :
      notif.type === 1 ? 'alarm' :
      notif.type === 2 ? 'calendar-x' :
      notif.type === 3 ? 'arrow-repeat' : 'check-circle'
    }}"></i>
    
    <div class="content">
      <p>{{ notif.message }}</p>
      <span>{{ notif.createdAt | date:'d MMM yyyy à HH:mm' }}</span>
    </div>
    
    <!-- Point bleu si non lu -->
    @if (!notif.isRead) {
      <span class="unread-dot"></span>
    }
  </div>
}
```

---

### 8.8 AdminDashboardComponent — Tableau de bord admin

**Fichier** : `features/admin/admin-dashboard/admin-dashboard.component.ts`

```typescript
stats = signal<AdminDashboardStats | null>(null);
appointmentsOverTime = signal<DataPoint[]>([]);

ngOnInit(): void {
  this.adminService.getDashboardStats().subscribe(s => this.stats.set(s));
  this.adminService.getAppointmentsOverTime().subscribe(d => this.appointmentsOverTime.set(d));
}
```

**Ce que l'admin voit** :
- Cards KPI : nb médecins, patients, RDV ce mois, revenus
- Graphique évolution RDV dans le temps
- Tableau top spécialités
- Section médecins en attente de vérification

---

## 9. Composants partagés (Shared)

### NotificationBellComponent

```typescript
// Lit directement les signals du UserNotificationsService
badgeCount = inject(UserNotificationsService).badgeLabel;
hasUnread = inject(UserNotificationsService).hasUnread;

// Template
// <button>
//   <i class="bi bi-bell"></i>
//   @if (hasUnread()) { <span class="badge">{{ badgeCount() }}</span> }
// </button>
```

### DoctorCardComponent

Carte réutilisable affichée dans la liste des médecins :

```html
<div class="doctor-card">
  <div class="avatar">
    <img [src]="doctor.profilePictureUrl | apiUrl" />
    @if (doctor.isVerified) { <span class="verified-badge">✓</span> }
  </div>
  
  <h3>Dr. {{ doctor.firstName }} {{ doctor.lastName }}</h3>
  <p class="specialty">{{ doctor.specialty.nameFr }}</p>
  <p class="experience">{{ doctor.yearsOfExperience }} ans d'expérience</p>
  
  <dc-rating-stars [rating]="doctor.rating" [count]="doctor.totalReviews" />
  
  <div class="footer">
    <span class="fee">{{ doctor.consultationFee }} TND</span>
    <a [routerLink]="['/doctors', doctor.id]" class="btn btn-primary">
      Voir le profil
    </a>
  </div>
</div>
```

### Pipes personnalisés

#### AppointmentStatusPipe

```typescript
// Usage dans le template : {{ status | appointmentStatus }}
// Usage avec paramètre : {{ status | appointmentStatus:'class' }}

@Pipe({ name: 'appointmentStatus', pure: true })
export class AppointmentStatusPipe implements PipeTransform {
  transform(status: AppointmentStatus, format?: 'label' | 'class' | 'icon'): string {
    const map: Record<AppointmentStatus, { label: string; class: string; icon: string }> = {
      'Pending':     { label: 'En attente',    class: 'warning',   icon: 'hourglass' },
      'Confirmed':   { label: 'Confirmé',      class: 'success',   icon: 'check-circle' },
      'Cancelled':   { label: 'Annulé',        class: 'danger',    icon: 'x-circle' },
      'Completed':   { label: 'Terminé',       class: 'info',      icon: 'check-all' },
      'NoShow':      { label: 'Non présenté',  class: 'secondary', icon: 'person-x' },
      'Rescheduled': { label: 'Replanifié',    class: 'primary',   icon: 'arrow-repeat' },
    };
    return map[status]?.[format ?? 'label'] ?? status;
  }
}
```

#### ApiUrlPipe

```typescript
// Converts relative URL to absolute API URL
// Usage : [src]="doctor.profilePictureUrl | apiUrl"
// Input:  "/uploads/avatars/abc123.jpg"
// Output: "https://localhost:26917/uploads/avatars/abc123.jpg"

@Pipe({ name: 'apiUrl', pure: true })
export class ApiUrlPipe implements PipeTransform {
  private apiBase = inject(ENVIRONMENT).apiBaseUrl;
  
  transform(url: string | null | undefined): string {
    if (!url) return 'assets/default-avatar.png';
    if (url.startsWith('http')) return url; // Déjà absolu
    return this.apiBase.replace('/api/v1', '') + url;
  }
}
```

---

## 10. Flux de données complets

### 10.1 "Un utilisateur se connecte"

```
1. L'utilisateur tape son email et son mot de passe

2. Clic sur "Se connecter" → LoginComponent.submit()
   → form.invalid ? stop (affiche les erreurs)

3. authService.login({ email, password })
   ↓
4. HTTP POST /api/v1/auth/login
   Header X-Correlation-ID: "a3f9c12d..." (ajouté par correlationIdInterceptor)
   Body: { email: "user@test.com", password: "motdepasse" }
   ↓
5. Réponse 200 :
   { success: true, data: { accessToken, refreshToken, expiresAt, user } }
   ↓
6. Dans authService._handleAuthResponse() :
   - tokenService.setAccessToken(accessToken)     ← en mémoire
   - tokenService.setRefreshToken(refreshToken)   ← localStorage
   - currentUser.set(userInfo)                    ← met à jour tous les computed() et components
   - _scheduleProactiveRefresh(expiresAt)         ← planifie le refresh dans 10 min

7. LoginComponent observe le succès → router.navigate(['/dashboard'])

8. AppShellComponent se charge :
   - visibleNavItems() se recalcule selon le rôle → affiche les bons liens
   - userNotificationsService.connect() → connexion WebSocket SignalR
```

---

### 10.2 "Un patient prend un rendez-vous"

```
1. Patient clique "Prendre un RDV" depuis DoctorDetailComponent

2. Navigué vers /appointments/new?doctorId=X&date=2026-05-20&time=14:30

3. NewAppointmentComponent.ngOnInit() :
   - Charge le profil du médecin : GET /api/v1/doctors/{id}
   - Charge les créneaux : GET /api/v1/doctors/{id}/slots?date=2026-05-20

4. L'utilisateur voit les créneaux disponibles (isBooked=false, isBlocked=false, isPast=false)

5. L'utilisateur remplit le formulaire :
   - Raison de la visite
   - Première visite ? (checkbox)
   - Virtuel ou présentiel ? (toggle)
   - Sélectionne le créneau 14:30

6. Clic "Confirmer le rendez-vous" → submit()
   ↓
7. appointmentService.create({
     doctorId, scheduledAt: "2026-05-20T14:30:00",
     reasonForVisit: "Consultation de contrôle",
     isVirtual: false, isFirstVisit: false
   })
   ↓
8. HTTP POST /api/v1/appointments
   Header: Authorization: Bearer eyJhb...  (ajouté par authInterceptor)
   Header: X-Correlation-ID: "b4e7f89a..."
   Body: { doctorId, scheduledAt, reasonForVisit, ... }
   ↓
9. Réponse 201 : { success: true, data: { id: "apt-123", status: "Pending", ... } }
   ↓
10. router.navigate(['/appointments', 'apt-123'])
    → AppointmentDetailComponent affiche les détails

11. En parallèle sur le serveur (async, invisible pour le patient) :
    - Backend envoie notification au médecin (SMS + InApp)
    - SignalR pousse la notification au médecin s'il est connecté
    - La cloche du médecin se met à jour en temps réel
```

---

### 10.3 "Un token expire (401) pendant une navigation"

```
1. L'utilisateur navigue → AppointmentsListComponent charge les RDV

2. HTTP GET /api/v1/appointments/my
   ↓ 401 Unauthorized (token expiré)

3. authInterceptor attrape le 401
   → Appelle tokenRefreshService.handleUnauthorized(originalRequest, next, authService)

4. _isRefreshing = false (premier 401) → démarre le refresh

5. Entre-temps, 2 autres requêtes reçoivent aussi 401 :
   → Toutes s'abonnent à _newToken$ et attendent

6. HTTP POST /api/v1/auth/refresh-token { refreshToken: "..." }
   ↓ 200 : { accessToken: "nouveau...", refreshToken: "nouveau..." }

7. tokenService.setAccessToken(nouveau)
   _newToken$.next(nouveau)  ← diffuse à toutes les requêtes en attente

8. Les 3 requêtes originales se rejouent avec le nouveau token
   → Résultat : l'utilisateur ne voit rien, navigation transparente

9. Si le refresh échoue (refresh token expiré) :
   → tokenService.clearTokens()
   → router.navigate(['/auth/login?reason=session_expired'])
   → LoginComponent affiche la bannière "Votre session a expiré"
```

---

### 10.4 "Un médecin reçoit une notification en temps réel"

```
1. Un patient vient de créer un rendez-vous avec le médecin (voir flux 10.2)

2. Sur le backend : NotificationService.DispatchAsync(doctorUserId, "AppointmentCreated", "Push")
   → Crée un enregistrement Notification en base
   → Appelle HubContextSignalRNotifier.NotifyUserAsync(doctorUserId, message)

3. Sur le frontend du médecin (déjà connecté) :
   → SignalR reçoit l'événement 'NewNotification'
   
4. Dans UserNotificationsService :
   notifications.update(prev => [newNotif, ...prev])
   unreadCount.update(n => n + 1)

5. NotificationBellComponent (computed sur unreadCount) :
   → Le badge se met à jour automatiquement (ex: "1")
   → Pas besoin de polling ni de rechargement de page

6. Si le médecin a l'onglet masqué :
   → Notification native du navigateur s'affiche
   → Son de notification joué

7. Le médecin clique sur la cloche → voit le nouveau RDV en attente
```

---

## 11. Patterns et concepts clés

### 11.1 Signals vs Observables — Quand utiliser quoi ?

| Situation | Utiliser |
|-----------|----------|
| **État local d'un composant** | `signal()` — simple et synchrone |
| **État dérivé d'un signal** | `computed()` — recalculé automatiquement |
| **Appels HTTP** | `Observable` — asynchrone, avec opérateurs RxJS |
| **État global partagé** (ex: currentUser) | `signal()` dans un service injectable |
| **File d'attente, retry, timeout** | `Observable` + opérateurs (switchMap, retry, timeout) |
| **Effet de bord sur changement d'état** | `effect()` — pour les mutations DOM, localStorage |

### 11.2 takeUntilDestroyed — Prévention des fuites mémoire

```typescript
// Sans cette technique, la subscription reste active même après
// destruction du composant → fuite mémoire et comportements bizarres
private destroyRef = inject(DestroyRef);

someObservable$
  .pipe(takeUntilDestroyed(this.destroyRef))
  .subscribe(...);
// L'observable se désabonne automatiquement quand le composant est détruit
```

### 11.3 ChangeDetectionStrategy.OnPush

Tous les composants utilisent `OnPush`. Angular ne vérifie le composant pour le re-rendu que si :
- Un Signal qu'il lit change
- Un `@Input()` change
- Un événement DOM est déclenché dans le composant
- `markForCheck()` est appelé manuellement

Cela rend l'application beaucoup plus performante.

### 11.4 buildParams — Construction de HttpParams propre

```typescript
// Évite d'envoyer des paramètres vides au backend
function buildParams(query: object): HttpParams {
  let params = new HttpParams();
  
  for (const [key, value] of Object.entries(query)) {
    // Ignore undefined, null, et chaînes vides
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, String(value));
    }
  }
  
  return params;
}

// Exemple d'utilisation
doctorService.search({ specialty: 'CARDIO', city: '', minRating: undefined })
// → ?specialty=CARDIO (city et minRating sont ignorés)
```

### 11.5 X-Skip-Loading — Requêtes silencieuses

Certaines requêtes sont faites en arrière-plan sans montrer le spinner global :

```typescript
// Dans DoctorService :
const headers = skipLoading ? { 'X-Skip-Loading': 'true' } : {};
this._http.get('/api/v1/doctors/me', { headers })

// loadingInterceptor voit ce header :
if (req.headers.has('X-Skip-Loading')) {
  // Supprime le header et ne touche pas au LoadingService
  return next(req.clone({ headers: req.headers.delete('X-Skip-Loading') }));
}
```

### 11.6 shareReplay(1) — Cache d'observables

```typescript
// Sans shareReplay : 5 composants → 5 requêtes HTTP vers /specialties
// Avec shareReplay(1) : 5 composants → 1 seule requête, résultat partagé

private readonly _specialties$ = this._http.get<Specialty[]>('/specialties')
  .pipe(map(unwrap), shareReplay(1));
```

---

*Frontend DoctorConnect — Documentation générée à partir du code source (2026-05-09)*  
*Angular 17 · Signals · Standalone Components · RxJS 7.8 · Bootstrap 5.3*
