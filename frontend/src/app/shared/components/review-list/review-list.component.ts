import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Input,
  OnChanges,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ReviewService, ReviewDto } from '../../../core/services/review.service';
import { RatingStarsComponent } from '../rating-stars/rating-stars.component';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';

const COMMENT_MIN_LENGTH = 20;

@Component({
  selector: 'dc-review-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule, RatingStarsComponent],
  template: `
    <div class="dc-review-list">

      @if (loading()) {
        <div class="text-center py-4">
          <div class="spinner-border spinner-border-sm text-primary"></div>
        </div>
      } @else if (reviews().length === 0) {
        <p class="text-muted text-center py-3">Aucun avis pour ce médecin.</p>
      } @else {

        <!-- Distribution bar chart -->
        <div class="mb-4">
          @for (row of distribution(); track row.star) {
            <div class="d-flex align-items-center gap-2 mb-1">
              <span class="small text-nowrap" style="width:2rem">{{ row.star }}
                <i class="bi bi-star-fill text-warning" style="font-size:10px"></i>
              </span>
              <div class="progress flex-grow-1" style="height:8px">
                <div class="progress-bar bg-warning" [style.width.%]="row.pct"></div>
              </div>
              <span class="small text-muted text-nowrap" style="width:2rem">{{ row.count }}</span>
            </div>
          }
        </div>

        <!-- Review cards -->
        @for (r of reviews(); track r.id) {
          <div class="card mb-2 border-0 bg-light">
            <div class="card-body py-2 px-3">
              <div class="d-flex align-items-center gap-2 mb-1">
                <dc-rating-stars [rating]="r.rating" size="sm" />
                <span class="small fw-medium">{{ anonymize(r.patientName) }}</span>
                <span class="text-muted small ms-auto">
                  {{ r.createdAt | date:'dd/MM/yyyy' }}
                </span>
                @if (isOwnReview(r)) {
                  <button class="btn btn-outline-secondary btn-sm py-0 px-2"
                    title="Modifier mon avis"
                    (click)="startEdit(r)">
                    <i class="bi bi-pencil small"></i>
                  </button>
                }
              </div>
              @if (r.comment) {
                <p class="mb-0 small">{{ r.comment }}</p>
              }
            </div>
          </div>
        }

        <!-- Pagination -->
        @if (totalPages() > 1) {
          <div class="d-flex justify-content-center gap-2 mt-3">
            <button class="btn btn-sm btn-outline-secondary"
              [disabled]="page() === 1"
              (click)="changePage(page() - 1)">
              <i class="bi bi-chevron-left"></i>
            </button>
            <span class="small align-self-center">
              {{ page() }} / {{ totalPages() }}
            </span>
            <button class="btn btn-sm btn-outline-secondary"
              [disabled]="page() === totalPages()"
              (click)="changePage(page() + 1)">
              <i class="bi bi-chevron-right"></i>
            </button>
          </div>
        }
      }
    </div>

    <!-- Edit modal -->
    @if (editingReview()) {
      <div class="modal d-block" tabindex="-1" (click)="onBackdrop($event)">
        <div class="modal-dialog modal-dialog-centered">
          <div class="modal-content">
            <div class="modal-header border-0 pb-0">
              <h5 class="modal-title fw-bold">
                <i class="bi bi-pencil-star text-warning me-2"></i>Modifier mon avis
              </h5>
              <button type="button" class="btn-close" (click)="closeEdit()"></button>
            </div>

            <div class="modal-body pt-2">
              <!-- Star rating -->
              <div class="mb-3 text-center">
                <dc-rating-stars
                  [rating]="editRating()"
                  size="lg"
                  [interactive]="true"
                  (ratingChange)="editRating.set($event)" />
                @if (editTouched() && editRating() === 0) {
                  <div class="text-danger small mt-1">Veuillez sélectionner une note.</div>
                }
              </div>

              <!-- Comment -->
              <div class="mb-3">
                <label class="form-label small fw-medium" for="editComment">
                  Commentaire <span class="text-muted">(optionnel)</span>
                </label>
                <textarea
                  id="editComment"
                  class="form-control"
                  [(ngModel)]="editComment"
                  rows="4"
                  maxlength="2000"
                  placeholder="Partagez votre expérience avec ce médecin…">
                </textarea>
                <div class="form-text d-flex justify-content-between">
                  @if (editTouched() && editComment.length > 0 && editComment.length < minCommentLength) {
                    <span class="text-danger">
                      Minimum {{ minCommentLength }} caractères
                      ({{ editComment.length }}/{{ minCommentLength }})
                    </span>
                  } @else {
                    <span></span>
                  }
                  <span>{{ editComment.length }}/2000</span>
                </div>
              </div>

              @if (editError()) {
                <div class="alert alert-danger py-2 small">{{ editError() }}</div>
              }
            </div>

            <div class="modal-footer border-0 pt-0">
              <button type="button" class="btn btn-outline-secondary btn-sm"
                (click)="closeEdit()">
                Annuler
              </button>
              <button type="button" class="btn btn-primary btn-sm"
                [disabled]="editSubmitting()"
                (click)="submitEdit()">
                @if (editSubmitting()) {
                  <span class="spinner-border spinner-border-sm me-1"></span>
                }
                <i class="bi bi-floppy me-1"></i>Enregistrer
              </button>
            </div>
          </div>
        </div>
      </div>
      <div class="modal-backdrop fade show"></div>
    }
  `,
})
export class ReviewListComponent implements OnInit, OnChanges {
  @Input({ required: true }) doctorId!: string;
  @Input() pageSize = 5;
  @Input() reloadKey = 0;

  private readonly _service       = inject(ReviewService);
  private readonly _destroyRef    = inject(DestroyRef);
  private readonly _notifications = inject(NotificationService);
  readonly auth                   = inject(AuthService);

  readonly loading    = signal(false);
  readonly reviews    = signal<ReviewDto[]>([]);
  readonly page       = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);

  readonly distribution = signal<{ star: number; count: number; pct: number }[]>([]);

  // ── Edit state ─────────────────────────────────────────────────────────────
  readonly editingReview  = signal<ReviewDto | null>(null);
  readonly editRating     = signal(0);
  readonly editSubmitting = signal(false);
  readonly editError      = signal<string | null>(null);
  readonly editTouched    = signal(false);
  editComment             = '';
  readonly minCommentLength = COMMENT_MIN_LENGTH;

  ngOnInit(): void {
    this._load();
  }

  ngOnChanges(): void {
    this.page.set(1);
    this._load();
  }

  changePage(p: number): void {
    this.page.set(p);
    this._load();
  }

  anonymize(name: string): string {
    const parts = name.trim().split(' ');
    if (parts.length < 2) return parts[0]?.[0] ? parts[0][0] + '.' : name;
    return `${parts[0]} ${parts[parts.length - 1][0]}.`;
  }

  isOwnReview(r: ReviewDto): boolean {
    const user = this.auth.currentUser();
    return user !== null && r.patientId === user.id;
  }

  startEdit(r: ReviewDto): void {
    this.editingReview.set(r);
    this.editRating.set(r.rating);
    this.editComment = r.comment ?? '';
    this.editTouched.set(false);
    this.editError.set(null);
  }

  closeEdit(): void {
    this.editingReview.set(null);
    this.editSubmitting.set(false);
    this.editError.set(null);
  }

  onBackdrop(event: MouseEvent): void {
    if ((event.target as HTMLElement).classList.contains('modal')) this.closeEdit();
  }

  submitEdit(): void {
    this.editTouched.set(true);

    if (this.editRating() === 0) return;
    if (this.editComment.length > 0 && this.editComment.length < COMMENT_MIN_LENGTH) return;

    const review = this.editingReview();
    if (!review) return;

    this.editSubmitting.set(true);
    this.editError.set(null);

    this._service
      .updateReview(review.id, {
        rating:  this.editRating(),
        comment: this.editComment.trim() || undefined,
      })
      .subscribe({
        next: (updated) => {
          this.reviews.update((list) =>
            list.map((r) => (r.id === updated.id ? updated : r)),
          );
          this._calcDistribution(this.reviews());
          this.editSubmitting.set(false);
          this.closeEdit();
          this._notifications.success('Avis mis à jour.');
        },
        error: (err) => {
          this.editSubmitting.set(false);
          this.editError.set(err.error?.message ?? 'Impossible de modifier l\'avis.');
        },
      });
  }

  private _load(): void {
    this.loading.set(true);
    this._service
      .getDoctorReviews(this.doctorId, { page: this.page(), pageSize: this.pageSize })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: ({ result, meta }) => {
          this.reviews.set(result.items);
          this.totalCount.set(meta.totalCount);
          this.totalPages.set(meta.totalPages);
          this._calcDistribution(result.items);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  private _calcDistribution(items: ReviewDto[]): void {
    const counts = [5, 4, 3, 2, 1].map((star) => ({
      star,
      count: items.filter((r) => r.rating === star).length,
    }));
    const total = items.length || 1;
    this.distribution.set(counts.map((c) => ({ ...c, pct: (c.count / total) * 100 })));
  }
}
