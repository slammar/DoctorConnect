export const environment = {
  production: false,
  apiBaseUrl: 'https://localhost:26917/api/v1',           // proxied to https://localhost:7001 via proxy.conf.json
  appName: 'DoctorConnect',
  version: '1.0.0',
  defaultLocale: 'fr-TN',
  currency: 'TND',

  /** Minimum ms before showing the global loading spinner (avoids flicker on fast requests). */
  loadingDebounceMs: 150,

  /** Inactivity timeout before auto-logout (ms). */
  inactivityTimeoutMs: 30 * 60 * 1000, // 30 min
};
