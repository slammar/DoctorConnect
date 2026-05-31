import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterModule } from '@angular/router';

@Component({
  selector: 'dc-forbidden',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterModule],
  template: `
    <div class="text-center py-5 fade-in-up">
      <i class="bi bi-shield-x display-1 text-danger"></i>
      <h1 class="display-4 fw-bold mt-3">403</h1>
      <p class="lead text-muted">Vous n'avez pas les droits pour accéder à cette page.</p>
      <a class="btn btn-outline-secondary mt-2" routerLink="/">Retour à l'accueil</a>
    </div>
  `,
})
export class ForbiddenComponent {}
