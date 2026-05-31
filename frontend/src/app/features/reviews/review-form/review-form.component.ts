import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  Output,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ReviewService } from '../../../core/services/review.service';
import { NotificationService } from '../../../core/services/notification.service';
import { RatingStarsComponent } from '../../../shared/components/rating-stars/rating-stars.component';

@Component({
  selector: 'dc-review-form',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule, RatingStarsComponent],
  template: `
    <!-- Backdrop -->
    <div class="modal d-block" tabindex="-1" (click)="onBackdrop($event)">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-header border-0 pb-0">
            <h5 class="modal-title fw-bold">
              <i class="bi bi-star-fill text-warning me-2"></i>Laisser un avis
            </h5>
            <button type="button" class="btn-close" (click)="closed.emit()"></button>
          </div>

          <div class="modal-body pt-2">
            <p class="text-muted small mb-3">
              Votre avis aide d'autres patients à choisir leur médecin.
            </p>

            <!-- Star rating -->
            <div class="mb-3 text-center">
              <dc-rating-stars
                [rating]="rating()"
                size="lg"
                [interactive]="true"
                (ratingChange)="rating.set($event)" />
              @if (touched() && rating() === 0) {
                <div class="text-danger small mt-1">Veuillez sélectionner une note.</div>
              }
            </div>

            <!-- Comment -->
            <div class="mb-3">
              <label class="form-label small fw-medium" for="reviewComment">
                Commentaire <span class="text-muted">(optionnel)</span>
              </label>
              <textarea
                id="reviewComment"
                class="form-control"
                [(ngModel)]="comment"
                rows="4"
                maxlength="2000"
                placeholder="Partagez votre expérience avec ce médecin…">
              </textarea>
              <div class="form-text d-flex justify-content-between">
                @if (touched() && comment.length > 0 && comment.length < 20) {
                  <span class="text-danger">Minimum 20 caractères ({{ comment.length }}/20)</span>
                } @else {
                  <span></span>
                }
                <span>{{ comment.length }}/2000</span>
              </div>
            </div>

            <div class="alert alert-info py-2 small">
              <i class="bi bi-info-circle me-1"></i>
              Votre avis sera soumis à validation par le médecin avant d'être publié.
            </div>

            @if (error()) {
              <div class="alert alert-danger py-2 small">{{ error() }}</div>
            }
          </div>

          <div class="modal-footer border-0 pt-0">
            <button type="button" class="btn btn-outline-secondary btn-sm"
              (click)="closed.emit()">
              Annuler
            </button>
            <button type="button" class="btn btn-primary btn-sm"
              [disabled]="submitting()"
              (click)="submit()">
              @if (submitting()) {
                <span class="spinner-border spinner-border-sm me-1"></span>
              }
              <i class="bi bi-send me-1"></i>Publier l'avis
            </button>
          </div>
        </div>
      </div>
    </div>
    <div class="modal-backdrop fade show"></div>
  `,
})
export class ReviewFormComponent {
  @Input({ required: true }) appointmentId!: string;
  @Output() closed    = new EventEmitter<void>();
  @Output() submitted = new EventEmitter<void>();

  private readonly _service       = inject(ReviewService);
  private readonly _notifications = inject(NotificationService);

  readonly rating     = signal(0);
  readonly submitting = signal(false);
  readonly error      = signal<string | null>(null);
  readonly touched    = signal(false);

  comment = '';

  onBackdrop(event: MouseEvent): void {
    if ((event.target as HTMLElement).classList.contains('modal')) this.closed.emit();
  }

  submit(): void {
    this.touched.set(true);
    if (this.rating() === 0) return;
    if (this.comment.length > 0 && this.comment.length < 20) return;

    this.submitting.set(true);
    this.error.set(null);

    this._service
      .createReview({
        appointmentId: this.appointmentId,
        rating:        this.rating(),
        comment:       this.comment.trim() || undefined,
      })
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this._notifications.success('Merci pour votre avis !');
          this.submitted.emit();
        },
        error: (err) => {
          this.submitting.set(false);
          this.error.set(err.error?.message ?? 'Impossible de publier l\'avis.');
        },
      });
  }
}
