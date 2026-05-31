import { Routes } from '@angular/router';
import { guestGuard } from '../../core/guards';

export const AUTH_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'login',
  },
  {
    path: 'login',
    canActivate: [guestGuard],   // redirect if already logged in
    loadComponent: () =>
      import('./login/login.component').then((m) => m.LoginComponent),
    title: 'Connexion — DoctorConnect',
  },
  {
    path: 'register',
    canActivate: [guestGuard],   // redirect if already logged in
    loadComponent: () =>
      import('./register/register.component').then((m) => m.RegisterComponent),
    title: 'Inscription — DoctorConnect',
  },
  {
    // Accessible regardless of auth state — a logged-in user may still
    // want to reset their password
    path: 'forgot-password',
    loadComponent: () =>
      import('./forgot-password/forgot-password.component').then(
        (m) => m.ForgotPasswordComponent,
      ),
    title: 'Mot de passe oublié — DoctorConnect',
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import('./reset-password/reset-password.component').then(
        (m) => m.ResetPasswordComponent,
      ),
    title: 'Réinitialiser le mot de passe — DoctorConnect',
  },
];
