import { Routes } from '@angular/router';

export const APPOINTMENT_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./appointments-list/appointments-list.component').then(
        (m) => m.AppointmentsListComponent,
      ),
    title: 'Mes rendez-vous — DoctorConnect',
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./appointment-detail/appointment-detail.component').then(
        (m) => m.AppointmentDetailComponent,
      ),
    title: 'Détail du rendez-vous — DoctorConnect',
  },
];
