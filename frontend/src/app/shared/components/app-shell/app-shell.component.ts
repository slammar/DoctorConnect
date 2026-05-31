import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  HostListener,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/services/auth.service';
import { DoctorService } from '../../../core/services/doctor.service';
import { ThemeService } from '../../../core/services/theme.service';
import { VerificationBannerComponent } from '../verification-banner/verification-banner.component';
import { NotificationBellComponent } from '../notification-bell/notification-bell.component';
import { UserNotificationsService } from '../../../core/services/user-notifications.service';

interface NavItem {
  label: string;
  icon: string;
  route: string;
  roles?: string[];
  exact?: boolean;
  section?: string;
}

@Component({
  selector: 'dc-app-shell',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, VerificationBannerComponent, NotificationBellComponent],
  styles: [`
    :host {
      display: flex;
      height: 100dvh;
      overflow: hidden;
    }

    /* ══════════════ SIDEBAR ══════════════ */
    .dc-sidebar {
      width: 260px;
      min-width: 260px;
      max-width: 260px;
      background: var(--dc-surface);
      border-right: 1px solid var(--dc-border);
      display: flex;
      flex-direction: column;
      z-index: 200;
      overflow: hidden;
      flex-shrink: 0;
    }

    /* Logo */
    .sidebar-logo {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0 1.25rem;
      height: 64px;
      min-height: 64px;
      border-bottom: 1px solid var(--dc-border);
      text-decoration: none;
      flex-shrink: 0;
    }
    .logo-icon {
      width: 36px;
      height: 36px;
      border-radius: 10px;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      box-shadow: 0 3px 10px rgba(15,118,110,0.25);
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1.0625rem;
      color: #fff;
      flex-shrink: 0;
    }
    .logo-text {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-weight: 700;
      font-size: 1.0625rem;
      color: var(--dc-text);
      letter-spacing: -0.02em;
      white-space: nowrap;
    }

    /* Nav */
    .sidebar-nav {
      flex: 1;
      overflow-y: auto;
      overflow-x: hidden;
      padding: 0.75rem 0.75rem;
      display: flex;
      flex-direction: column;
      gap: 1px;
      &::-webkit-scrollbar { width: 0; }
    }

    .nav-section-label {
      font-size: 0.625rem;
      font-weight: 700;
      letter-spacing: 0.1em;
      text-transform: uppercase;
      color: var(--dc-nav-section-label);
      padding: 0.875rem 0.5rem 0.3rem;
    }

    .nav-link-item {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.5625rem 0.625rem;
      border-radius: 8px;
      color: var(--dc-text-muted);
      text-decoration: none;
      font-size: 0.875rem;
      font-weight: 500;
      transition: background 0.15s ease, color 0.15s ease;
      cursor: pointer;
      position: relative;
      white-space: nowrap;

      .nav-icon {
        font-size: 1.0625rem;
        color: var(--dc-text-disabled);
        flex-shrink: 0;
        width: 22px;
        text-align: center;
        transition: color 0.15s ease;
      }

      .nav-label {
        flex: 1;
        min-width: 0;
        overflow: hidden;
        text-overflow: ellipsis;
      }

      &:hover {
        background: var(--dc-nav-hover-bg);
        color: var(--dc-text);
        .nav-icon { color: var(--dc-text-secondary); }
      }

      &.active {
        background: var(--dc-nav-active-bg);
        color: var(--dc-nav-active-color);
        font-weight: 600;

        &::before {
          content: '';
          position: absolute;
          left: 0;
          top: 5px;
          bottom: 5px;
          width: 3px;
          background: var(--dc-nav-active-color);
          border-radius: 0 3px 3px 0;
        }

        .nav-icon { color: var(--dc-nav-active-color); }
      }
    }

    /* CTA button */
    .sidebar-cta {
      padding: 0.875rem 0.75rem;
      border-top: 1px solid var(--dc-border);
      flex-shrink: 0;
    }
    .cta-btn {
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 0.5rem;
      width: 100%;
      padding: 0.6875rem 1rem;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      color: #fff;
      border-radius: 8px;
      font-size: 0.875rem;
      font-weight: 600;
      text-decoration: none;
      transition: opacity 0.2s ease, box-shadow 0.2s ease;
      border: none;
      cursor: pointer;
      box-shadow: 0 2px 10px rgba(15,118,110,0.25);
      white-space: nowrap;
      &:hover {
        opacity: 0.92;
        box-shadow: 0 4px 18px rgba(15,118,110,0.35);
        color: #fff;
      }
    }

    /* User footer */
    .sidebar-footer {
      padding: 0.75rem;
      border-top: 1px solid var(--dc-border);
      flex-shrink: 0;
    }
    .user-row {
      display: flex;
      align-items: center;
      gap: 0.625rem;
      padding: 0.5rem 0.5rem;
      border-radius: 8px;
      cursor: pointer;
      &:hover { background: var(--dc-nav-hover-bg); }
    }
    .user-avatar {
      width: 34px;
      height: 34px;
      border-radius: 50%;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 0.8125rem;
      font-weight: 700;
      color: #fff;
      flex-shrink: 0;
    }
    .user-info {
      flex: 1;
      min-width: 0;
      overflow: hidden;
      .name {
        color: var(--dc-text);
        font-size: 0.8125rem;
        font-weight: 600;
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
      }
      .role {
        color: var(--dc-text-muted);
        font-size: 0.6875rem;
        margin-top: 1px;
      }
    }
    .logout-btn {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 30px;
      height: 30px;
      border-radius: 7px;
      background: transparent;
      border: none;
      color: var(--dc-text-disabled);
      cursor: pointer;
      flex-shrink: 0;
      font-size: 1rem;
      &:hover { background: var(--dc-danger-light); color: var(--dc-danger-text); }
    }

    /* ══════════════ MAIN COLUMN ══════════════ */
    .dc-main {
      flex: 1;
      display: flex;
      flex-direction: column;
      min-width: 0;
      overflow: hidden;
    }

    /* Topbar */
    .dc-topbar {
      height: 64px;
      min-height: 64px;
      background: var(--dc-surface);
      border-bottom: 1px solid var(--dc-border);
      display: flex;
      align-items: center;
      padding: 0 1.5rem;
      gap: 1rem;
      z-index: 100;
      flex-shrink: 0;
    }
    .topbar-toggle {
      width: 34px;
      height: 34px;
      border: none;
      background: transparent;
      border-radius: 8px;
      display: flex;
      align-items: center;
      justify-content: center;
      color: var(--dc-text-muted);
      cursor: pointer;
      font-size: 1.125rem;
      flex-shrink: 0;
      &:hover { background: var(--dc-surface-alt); color: var(--dc-text-secondary); }
    }
    .topbar-search {
      flex: 1;
      max-width: 360px;
      position: relative;
      .search-icon {
        position: absolute;
        left: 0.75rem;
        top: 50%;
        transform: translateY(-50%);
        color: var(--dc-text-disabled);
        font-size: 0.875rem;
        pointer-events: none;
      }
      input {
        width: 100%;
        padding: 0.5rem 1rem 0.5rem 2.25rem;
        border: 1.5px solid var(--dc-border);
        border-radius: 20px;
        font-size: 0.875rem;
        background: var(--dc-surface-alt);
        outline: none;
        color: var(--dc-text);
        &:focus {
          border-color: var(--dc-primary);
          background: var(--dc-surface);
          box-shadow: 0 0 0 3px rgba(15,118,110,0.1);
        }
        &::placeholder { color: var(--dc-text-disabled); }
      }
    }
    .topbar-actions {
      display: flex;
      align-items: center;
      gap: 0.25rem;
      margin-left: auto;
    }
    .action-btn {
      width: 36px;
      height: 36px;
      border: none;
      background: transparent;
      border-radius: 8px;
      display: flex;
      align-items: center;
      justify-content: center;
      color: var(--dc-text-muted);
      cursor: pointer;
      font-size: 1.0625rem;
      &:hover { background: var(--dc-surface-alt); color: var(--dc-text-secondary); }
    }
    .topbar-avatar {
      width: 34px;
      height: 34px;
      border-radius: 50%;
      background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 0.8125rem;
      font-weight: 700;
      color: #fff;
      cursor: pointer;
      flex-shrink: 0;
    }

    /* Page content */
    .dc-content {
      flex: 1;
      overflow-y: auto;
      overflow-x: hidden;
      padding: 1.5rem;
      background: var(--dc-bg);
    }

    /* Mobile overlay */
    .sidebar-overlay {
      display: none;
      position: fixed;
      inset: 0;
      background: rgba(0,0,0,0.5);
      z-index: 199;
    }

    @media (max-width: 768px) {
      .dc-sidebar {
        position: fixed;
        top: 0;
        left: 0;
        height: 100%;
        transform: translateX(-100%);
        transition: transform 0.25s ease;
        &.mobile-open { transform: translateX(0); }
      }
      .sidebar-overlay.active { display: block; }
      .dc-content { padding: 1rem; }
      .topbar-toggle { display: flex !important; }
    }

    @media (min-width: 769px) {
      .topbar-toggle { display: none; }
    }
  `],
  template: `
    <div class="sidebar-overlay" [class.active]="mobileOpen()" (click)="closeMobile()"></div>

    <!-- ══ Sidebar ══ -->
    <aside class="dc-sidebar" [class.mobile-open]="mobileOpen()">

      <a class="sidebar-logo" routerLink="/">
        <span class="logo-icon"><i class="bi bi-heart-pulse-fill"></i></span>
        <span class="logo-text">DoctorConnect</span>
      </a>

      <nav class="sidebar-nav" aria-label="Navigation">
        @for (item of visibleNavItems(); track item.route) {
          @if (item.section) {
            <div class="nav-section-label">{{ item.section }}</div>
          }
          <a
            class="nav-link-item"
            [routerLink]="item.route"
            routerLinkActive="active"
            [routerLinkActiveOptions]="{ exact: item.exact ?? false }"
            (click)="closeMobile()">
            <i class="bi bi-{{ item.icon }} nav-icon"></i>
            <span class="nav-label">{{ item.label }}</span>
          </a>
        }
      </nav>

      @if (auth.isAuthenticated() && auth.hasRole('Patient')) {
        <div class="sidebar-cta">
          <a class="cta-btn" routerLink="/appointments/new" (click)="closeMobile()">
            <i class="bi bi-plus-circle-fill"></i>
            <span>Nouvelle consultation</span>
          </a>
        </div>
      }

      @if (auth.isAuthenticated()) {
        <div class="sidebar-footer">
          <div class="d-flex align-items-center gap-2">
            <div class="user-row flex-grow-1" (click)="navigateToProfile()">
              <div class="user-avatar">{{ userInitials() }}</div>
              <div class="user-info">
                <div class="name">{{ auth.currentUser()?.fullName }}</div>
                <div class="role">{{ roleLabel() }}</div>
              </div>
            </div>
            <button class="logout-btn" title="Se déconnecter" (click)="logout()">
              <i class="bi bi-box-arrow-right"></i>
            </button>
          </div>
        </div>
      }
    </aside>

    <!-- ══ Main ══ -->
    <div class="dc-main">

      <header class="dc-topbar">
        <button class="topbar-toggle" (click)="toggleMobile()" aria-label="Menu">
          <i class="bi bi-list"></i>
        </button>

        <div class="topbar-search d-none d-md-block">
          <i class="bi bi-search search-icon"></i>
          <input type="text" placeholder="Rechercher un médecin, spécialité…" (keyup.enter)="search($event)" />
        </div>

        <div class="topbar-actions">
          @if (auth.isAuthenticated()) {
            <dc-notification-bell />
          }
          <button class="action-btn" (click)="theme.cycle()" [title]="themeTitle()">
            <i class="bi" [class]="themeIcon()"></i>
          </button>
          <button class="action-btn" title="Aide">
            <i class="bi bi-question-circle"></i>
          </button>
          <div class="topbar-avatar ms-1" [title]="auth.currentUser()?.fullName ?? ''">
            {{ userInitials() }}
          </div>
        </div>
      </header>

      <main class="dc-content">
        @if (auth.isAuthenticated()) {
          <dc-verification-banner />
        }
        <router-outlet />
      </main>
    </div>
  `,
})
export class AppShellComponent implements OnInit {
  readonly auth              = inject(AuthService);
  readonly theme             = inject(ThemeService);
  private readonly _doctorSvc    = inject(DoctorService);
  private readonly _router       = inject(Router);
  private readonly _destroyRef   = inject(DestroyRef);
  private readonly _notifSvc     = inject(UserNotificationsService);

  readonly mobileOpen = signal(false);

  private readonly _doctorProfileId = signal<string | null>(null);

  readonly userInitials = computed(() => {
    const u = this.auth.currentUser();
    if (!u) return '?';
    return (u.firstName[0] ?? '') + (u.lastName[0] ?? '');
  });

  readonly themeIcon = computed(() => {
    const m = this.theme.mode();
    if (m === 'light') return 'bi-sun-fill';
    if (m === 'dark')  return 'bi-moon-stars-fill';
    return 'bi-display';
  });

  readonly themeTitle = computed(() => {
    const m = this.theme.mode();
    if (m === 'light') return 'Thème clair — cliquer pour sombre';
    if (m === 'dark')  return 'Thème sombre — cliquer pour auto';
    return 'Thème auto (OS) — cliquer pour clair';
  });

  readonly roleLabel = computed(() => {
    const role = this.auth.currentUser()?.role;
    return role === 'Doctor' ? 'Médecin'
         : role === 'Admin'  ? 'Administrateur'
         : role === 'Staff'  ? 'Personnel'
         : 'Patient';
  });

  private readonly _allNavItems: NavItem[] = [
    { label: 'Tableau de bord',    icon: 'grid-1x2',         route: '/dashboard',               exact: true,  roles: ['Patient', 'Doctor'], section: 'PRINCIPAL' },
    { label: 'Mes rendez-vous',    icon: 'calendar-check',   route: '/patient/appointments',    exact: false, roles: ['Patient'],           section: 'MON ESPACE' },
    { label: 'Mon profil',         icon: 'person-badge',     route: '/patient/profile',         exact: false, roles: ['Patient'] },
    { label: 'Historique médical', icon: 'clipboard2-pulse', route: '/patient/medical-history', exact: false, roles: ['Patient'] },
    { label: 'Mes documents',      icon: 'folder2-open',     route: '/patient/documents',       exact: false, roles: ['Patient'] },
    { label: 'Rendez-vous',        icon: 'calendar2-week',   route: '/doctor/appointments',     exact: false, roles: ['Doctor'],            section: 'GESTION' },
    { label: 'Mes horaires',       icon: 'calendar-week',    route: '/doctor/schedule',         exact: false, roles: ['Doctor'] },
    { label: 'Calendrier',         icon: 'calendar3-week',   route: '/doctor/calendar',         exact: false, roles: ['Doctor'] },
    { label: 'Administration',     icon: 'shield-check',     route: '/admin',                                 roles: ['Admin', 'Staff'],   section: 'ADMINISTRATION' },
    { label: 'Utilisateurs',       icon: 'people',           route: '/admin/users',                           roles: ['Admin'] },
    { label: 'Modération avis',    icon: 'star-half',        route: '/admin/reviews',                         roles: ['Admin'] },
    { label: 'Configuration',      icon: 'gear',             route: '/admin/config',                          roles: ['Admin'] },
    { label: "Journal d'audit",    icon: 'journal-check',    route: '/admin/audit-logs',                      roles: ['Admin'] },
    { label: 'Trouver un médecin', icon: 'search-heart',     route: '/doctors',                 exact: false,                              section: 'EXPLORER' },
  ];

  readonly visibleNavItems = computed(() => {
    const role = this.auth.currentUser()?.role ?? null;
    const filtered = this._allNavItems.filter(item =>
      !item.roles || (role !== null && item.roles.includes(role))
    );
    // Deduplicate section labels
    const result: NavItem[] = [];
    const seenSections = new Set<string>();
    for (const item of filtered) {
      if (item.section && seenSections.has(item.section)) {
        result.push({ ...item, section: undefined });
      } else {
        if (item.section) seenSections.add(item.section);
        result.push(item);
      }
    }
    return result;
  });

  ngOnInit(): void {
    if (this.auth.hasRole('Doctor') && !this._doctorProfileId()) {
      this._doctorSvc.getMyProfile(true)
        .pipe(takeUntilDestroyed(this._destroyRef))
        .subscribe({
          next:  (p) => this._doctorProfileId.set(p.id),
          error: () => {},
        });
    }
    if (this.auth.isAuthenticated()) {
      this._notifSvc.connect();
      this._notifSvc.requestBrowserPermission();
    }
  }

  toggleMobile(): void {
    this.mobileOpen.update(v => !v);
  }

  closeMobile(): void {
    this.mobileOpen.set(false);
  }

  logout(): void {
    this._notifSvc.disconnect();
    this.auth.logout();
  }

  navigateToProfile(): void {
    const id = this._doctorProfileId();
    if (id) this._router.navigate(['/doctors', id]);
  }

  search(event: Event): void {
    const q = (event.target as HTMLInputElement).value.trim();
    if (q) this._router.navigate(['/doctors'], { queryParams: { search: q } });
  }

  @HostListener('window:resize', ['$event'])
  onResize(_event: Event): void {
    if (window.innerWidth > 768) this.mobileOpen.set(false);
  }
}
