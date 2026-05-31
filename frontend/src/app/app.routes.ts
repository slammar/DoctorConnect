import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards';
import { AppShellComponent } from './shared/components/app-shell/app-shell.component';

export const routes: Routes = [
  // ── Auth pages (no shell, public) ─────────────────────────────────────────
  {
    path: 'auth',
    loadChildren: () =>
      import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES),
  },

  // ── Error pages (no shell) ─────────────────────────────────────────────────
  {
    path: 'forbidden',
    loadComponent: () =>
      import('./features/errors/forbidden.component').then((m) => m.ForbiddenComponent),
  },
  {
    path: 'maintenance',
    loadComponent: () =>
      import('./features/errors/maintenance.component').then((m) => m.MaintenanceComponent),
  },

  // ── Landing page (public) ──────────────────────────────────────────────────
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () =>
      import('./features/landing/landing.component').then((m) => m.LandingComponent),
    title: 'DoctorConnect — Prenez rendez-vous avec les meilleurs médecins de Tunisie',
  },

  // ── Doctors (public) ───────────────────────────────────────────────────────
  {
    path: 'doctors',
    loadComponent: () =>
      import('./features/doctors/doctors-list/doctors-list.component').then(
        (m) => m.DoctorsListComponent,
      ),
    title: 'Trouver un médecin — DoctorConnect',
  },
  {
    path: 'doctors/:id',
    loadComponent: () =>
      import('./features/doctors/doctor-detail/doctor-detail.component').then(
        (m) => m.DoctorDetailComponent,
      ),
    title: 'Profil médecin — DoctorConnect',
  },

  // ── App shell (PROTECTED AREA FIXED) ──────────────────────────────────────
  {
    path: '',
    component: AppShellComponent,

    // 🔥 FIX: IMPORTANT — prevents access before session restore completes
    canActivate: [authGuard],

    children: [

      // Dashboard
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
        title: 'Tableau de bord — DoctorConnect',
      },

      // Appointments
      {
        path: 'appointments',
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/appointments/appointments-list/appointments-list.component').then(
                (m) => m.AppointmentsListComponent,
              ),
            title: 'Mes rendez-vous — DoctorConnect',
          },
          {
            path: 'new',
            loadComponent: () =>
              import('./features/appointments/new-appointment/new-appointment.component').then(
                (m) => m.NewAppointmentComponent,
              ),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/appointments/appointment-detail/appointment-detail.component').then(
                (m) => m.AppointmentDetailComponent,
              ),
          },
        ],
      },

      // Patient routes
      {
        path: 'patient/profile',
        canActivate: [roleGuard],
        data: { roles: ['Patient'] },
        loadComponent: () =>
          import('./features/patient/profile/patient-profile.component').then(
            (m) => m.PatientProfileComponent,
          ),
      },
      {
        path: 'patient/medical-history',
        canActivate: [roleGuard],
        data: { roles: ['Patient'] },
        loadComponent: () =>
          import('./features/patient/medical-history/medical-history.component').then(
            (m) => m.MedicalHistoryComponent,
          ),
      },
      {
        path: 'patient/documents',
        canActivate: [roleGuard],
        data: { roles: ['Patient'] },
        loadComponent: () =>
          import('./features/patient/documents/patient-documents.component').then(
            (m) => m.PatientDocumentsComponent,
          ),
      },
      {
        path: 'patient/appointments',
        canActivate: [roleGuard],
        data: { roles: ['Patient'] },
        loadComponent: () =>
          import('./features/appointments/patient-appointments/patient-appointments.component').then(
            (m) => m.PatientAppointmentsComponent,
          ),
      },

      // Doctor routes
      {
        path: 'doctor/appointments',
        canActivate: [roleGuard],
        data: { roles: ['Doctor'] },
        loadComponent: () =>
          import('./features/appointments/doctor-appointments/doctor-appointments.component').then(
            (m) => m.DoctorAppointmentsComponent,
          ),
      },
      {
        path: 'doctor/calendar',
        canActivate: [roleGuard],
        data: { roles: ['Doctor'] },
        loadComponent: () =>
          import('./features/doctors/weekly-calendar/weekly-calendar.component').then(
            (m) => m.WeeklyCalendarComponent,
          ),
      },
      {
        path: 'doctor/schedule',
        canActivate: [roleGuard],
        data: { roles: ['Doctor'] },
        loadComponent: () =>
          import('./features/doctors/schedule-management/schedule-management.component').then(
            (m) => m.ScheduleManagementComponent,
          ),
      },

      // Notifications
      {
        path: 'notifications',
        loadComponent: () =>
          import('./features/notifications/notifications-center.component').then(
            (m) => m.NotificationsCenterComponent,
          ),
      },
      {
        path: 'settings/notifications',
        loadComponent: () =>
          import('./features/settings/notification-preferences.component').then(
            (m) => m.NotificationPreferencesComponent,
          ),
      },

      // Admin
      {
        path: 'admin',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Staff'] },
        loadChildren: () =>
          import('./features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
      },
    ],
  },

  // ── 404 ────────────────────────────────────────────────────────────────────
  {
    path: '**',
    loadComponent: () =>
      import('./features/errors/not-found.component').then((m) => m.NotFoundComponent),
  },
];