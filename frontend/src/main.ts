import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import localeFrTn from '@angular/common/locales/fr-TN';
import localeArTn from '@angular/common/locales/ar-TN';
import { bootstrapApplication } from '@angular/platform-browser';
import { AppComponent } from './app/app.component';
import { appConfig } from './app/app.config';

registerLocaleData(localeFr,   'fr');
registerLocaleData(localeFrTn, 'fr-TN');
registerLocaleData(localeArTn, 'ar-TN');

bootstrapApplication(AppComponent, appConfig).catch((err) =>
  console.error('Bootstrap error:', err)
);
