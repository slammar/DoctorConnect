import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { NotificationService } from '../services/notification.service';
import { ApiResponse } from '../models/api-response.model';

/**
 * Global HTTP error handler.
 *
 * Maps backend error codes to user-friendly toasts and navigations:
 * - 400 Validation → field errors delegated to the calling component (re-thrown)
 * - 401 Unauthorized → handled upstream by authInterceptor
 * - 403 Forbidden → redirect to /forbidden
 * - 404 Not Found → toast + re-throw
 * - 409 Conflict → toast + re-throw
 * - 422 Unprocessable → toast + re-throw
 * - 429 Rate Limited → toast with retry guidance
 * - 503 Maintenance → redirect to /maintenance
 * - 5xx Server Error → toast with correlation ID for support
 * - Network Error (0) → offline toast
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notifications = inject(NotificationService);
  const router        = inject(Router);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const body = error.error as ApiResponse<unknown> | null;
      const correlationId = error.headers?.get('X-Correlation-ID') ?? undefined;

      switch (error.status) {
        case 0:
          notifications.error(
            'Connexion impossible. Vérifiez votre connexion internet.',
          );
          break;

        case 400:
          // Validation errors: let the component handle field-level feedback.
          // Show a summary toast only when there are no structured field errors.
          if (!body?.errors || Object.keys(body.errors).length === 0) {
            notifications.warning(body?.message ?? 'Données de formulaire invalides.');
          }
          break;

        case 403:
          notifications.error("Vous n'avez pas les droits pour effectuer cette action.");
          router.navigate(['/forbidden']);
          break;

        case 404:
          notifications.warning(body?.message ?? 'Ressource introuvable.');
          break;

        case 409:
          notifications.warning(
            body?.message ?? 'Conflit : la ressource a été modifiée. Actualisez et réessayez.',
          );
          break;

        case 422:
          notifications.warning(
            body?.message ?? 'Cette action ne peut pas être effectuée dans l\'état actuel.',
          );
          break;

        case 429:
          notifications.warning(
            'Trop de requêtes. Veuillez patienter quelques secondes avant de réessayer.',
          );
          break;

        case 503:
          router.navigate(['/maintenance']);
          break;

        default:
          if (error.status >= 500) {
            const msg = correlationId
              ? `Une erreur serveur s'est produite. Réf : ${correlationId}`
              : "Une erreur inattendue s'est produite. Veuillez réessayer.";
            notifications.error(msg);
          }
          break;
      }

      return throwError(() => error);
    }),
  );
};
