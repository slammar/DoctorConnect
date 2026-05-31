import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterModule } from '@angular/router';

@Component({
  selector: 'dc-not-found',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterModule],
  template: `
    <div class="text-center py-5 fade-in-up">
      <i class="bi bi-compass display-1 text-muted"></i>
      <h1 class="display-4 fw-bold mt-3">404</h1>
      <p class="lead text-muted">Cette page n'existe pas ou a été déplacée.</p>
      <a class="btn btn-primary mt-2" routerLink="/">Retour à l'accueil</a>
    </div>
  `,
})
export class NotFoundComponent {}
