import { Routes } from '@angular/router';

export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./admin-dashboard/admin-dashboard.component').then(
        (m) => m.AdminDashboardComponent,
      ),
    title: 'Administration — DoctorConnect',
  },
  {
    path: 'reviews',
    loadComponent: () =>
      import('./review-moderation/review-moderation.component').then(
        (m) => m.ReviewModerationComponent,
      ),
    title: 'Modération des avis — DoctorConnect',
  },
  {
    path: 'users',
    loadComponent: () =>
      import('./users/users-list.component').then(
        (m) => m.UsersListComponent,
      ),
    title: 'Gestion des utilisateurs — DoctorConnect',
  },
  {
    path: 'config',
    loadComponent: () =>
      import('./config/system-config.component').then(
        (m) => m.SystemConfigComponent,
      ),
    title: 'Configuration système — DoctorConnect',
  },
  {
    path: 'audit-logs',
    loadComponent: () =>
      import('./audit-logs/audit-logs.component').then(
        (m) => m.AuditLogsComponent,
      ),
    title: 'Journal d\'audit — DoctorConnect',
  },
];
