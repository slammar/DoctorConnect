import { Routes } from '@angular/router';

export const DOCTOR_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./doctors-list/doctors-list.component').then(
        (m) => m.DoctorsListComponent,
      ),
    title: 'Trouver un médecin — DoctorConnect',
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./doctor-detail/doctor-detail.component').then(
        (m) => m.DoctorDetailComponent,
      ),
    title: 'Profil médecin — DoctorConnect',
  },
];
