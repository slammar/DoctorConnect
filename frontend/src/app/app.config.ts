import {
  ApplicationConfig,
  LOCALE_ID,
  provideZoneChangeDetection,
} from '@angular/core';
import {
  PreloadAllModules,
  provideRouter,
  withComponentInputBinding,
  withPreloading,
  withViewTransitions,
} from '@angular/router';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideAnimations } from '@angular/platform-browser/animations';
import { routes } from './app.routes';
import {
  authInterceptor,
  correlationIdInterceptor,
  errorInterceptor,
  loadingInterceptor,
} from './core/interceptors';

export const appConfig: ApplicationConfig = {
  providers: [
    // ── Router ──────────────────────────────────────────────────────────────
    provideRouter(
      routes,
      withPreloading(PreloadAllModules),      // preload lazy chunks in the background
      withComponentInputBinding(),            // route params bind to @Input() directly
      withViewTransitions(),                  // native view transition API
    ),

    // ── HTTP client ──────────────────────────────────────────────────────────
    // withFetch() uses the browser Fetch API (HTTP/2 multiplexing, better perf)
    // Interceptor order: correlationId → loading → auth → error
    provideHttpClient(
      withFetch(),
      withInterceptors([
        correlationIdInterceptor,
        loadingInterceptor,
        authInterceptor,
        errorInterceptor,
      ]),
    ),

    // ── Animations ───────────────────────────────────────────────────────────
    provideAnimations(),

    // ── Locale ───────────────────────────────────────────────────────────────
    { provide: LOCALE_ID, useValue: 'fr-TN' },
  ],
};
