import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AdminService } from '../../../core/services/admin.service';
import { NotificationService } from '../../../core/services/notification.service';
import { RatingStarsComponent } from '../../../shared/components/rating-stars/rating-stars.component';
import { ReviewDto } from '../../../core/services/review.service';

@Component({
  selector: 'dc-review-moderation',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule, RatingStarsComponent],
  template: `
    <div class="fade-in-up">
      <div class="d-flex align-items-center gap-3 mb-4">
        <h1 class="h4 fw-bold mb-0">
          <i class="bi bi-shield-check me-2 text-primary"></i>Modération des avis
        </h1>
        @if (totalCount() > 0) {
          <span class="badge bg-warning text-dark">{{ totalCount() }} en attente</span>
        }
      </div>

      <!-- Filters -->
      <div class="card shadow-sm mb-3">
        <div class="card-body py-2">
          <div class="d-flex align-items-center gap-3 flex-wrap">
            <div class="form-check form-switch mb-0">
              <input class="form-check-input" type="checkbox" id="reportedOnly"
                [(ngModel)]="reportedOnly"
                (change)="reload()" />
              <label class="form-check-label small" for="reportedOnly">
                <i class="bi bi-flag text-danger me-1"></i>Signalés uniquement
              </label>
            </div>
            <span class="text-muted small ms-auto">
              {{ totalCount() }} avis • page {{ page() }}/{{ totalPages() }}
            </span>
          </div>
        </div>
      </div>

      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border text-primary"></div>
        </div>
      } @else if (reviews().length === 0) {
        <div class="text-center py-5 text-muted">
          <i class="bi bi-check-circle display-4 text-success"></i>
          <p class="mt-3">Aucun avis en attente de modération.</p>
        </div>
      } @else {
        @for (review of reviews(); track review.id) {
          <div class="card shadow-sm mb-3" [class.border-danger]="review.isReported">
            <div class="card-body">
              <div class="d-flex align-items-start gap-3">
                <div class="flex-grow-1">
                  <div class="d-flex align-items-center gap-2 mb-1">
                    <dc-rating-stars [rating]="review.rating" size="sm" />
                    <span class="fw-medium small">{{ review.patientName }}</span>
                    <span class="text-muted small ms-1">
                      {{ review.createdAt | date:'dd/MM/yyyy HH:mm' }}
                    </span>
                    @if (review.isReported) {
                      <span class="badge bg-danger ms-1">
                        <i class="bi bi-flag me-1"></i>Signalé
                      </span>
                    }
                  </div>

                  @if (review.comment) {
                    <p class="mb-2 small">{{ review.comment }}</p>
                  } @else {
                    <p class="mb-2 small text-muted fst-italic">Sans commentaire</p>
                  }

                  <!-- Rejection note -->
                  @if (activeRejectId() === review.id) {
                    <div class="mt-2">
                      <textarea class="form-control form-control-sm"
                        rows="2"
                        placeholder="Note de modération (requis pour le rejet)…"
                        maxlength="500"
                        [(ngModel)]="rejectNote"
                        (ngModelChange)="rejectNoteSignal.set($event)">
                      </textarea>
                      <div class="d-flex gap-2 mt-2">
                        <button class="btn btn-danger btn-sm"
                          [disabled]="!rejectNoteSignal() || moderating() === review.id"
                          (click)="moderate(review, false)">
                          @if (moderating() === review.id) {
                            <span class="spinner-border spinner-border-sm me-1"></span>
                          }
                          Confirmer le rejet
                        </button>
                        <button class="btn btn-outline-secondary btn-sm"
                          (click)="cancelReject()">
                          Annuler
                        </button>
                      </div>
                    </div>
                  }
                </div>

                <!-- Action buttons -->
                @if (activeRejectId() !== review.id) {
                  <div class="d-flex flex-column gap-1 flex-shrink-0">
                    <button class="btn btn-success btn-sm"
                      [disabled]="moderating() === review.id"
                      (click)="moderate(review, true)">
                      @if (moderating() === review.id) {
                        <span class="spinner-border spinner-border-sm"></span>
                      } @else {
                        <i class="bi bi-check-lg"></i>
                      }
                    </button>
                    <button class="btn btn-danger btn-sm"
                      [disabled]="moderating() === review.id"
                      (click)="startReject(review.id)">
                      <i class="bi bi-x-lg"></i>
                    </button>
                  </div>
                }
              </div>
            </div>
          </div>
        }

        <!-- Pagination -->
        @if (totalPages() > 1) {
          <div class="d-flex justify-content-center gap-2 mt-4">
            <button class="btn btn-sm btn-outline-secondary"
              [disabled]="page() === 1"
              (click)="changePage(page() - 1)">
              <i class="bi bi-chevron-left"></i> Précédent
            </button>
            <span class="small align-self-center">{{ page() }} / {{ totalPages() }}</span>
            <button class="btn btn-sm btn-outline-secondary"
              [disabled]="page() === totalPages()"
              (click)="changePage(page() + 1)">
              Suivant <i class="bi bi-chevron-right"></i>
            </button>
          </div>
        }
      }
    </div>
  `,
})
export class ReviewModerationComponent implements OnInit {
  private readonly _admin         = inject(AdminService);
  private readonly _notifications = inject(NotificationService);
  private readonly _destroyRef    = inject(DestroyRef);

  readonly loading        = signal(false);
  readonly reviews        = signal<ReviewDto[]>([]);
  readonly page           = signal(1);
  readonly totalPages     = signal(0);
  readonly totalCount     = signal(0);
  readonly moderating     = signal<string | null>(null);
  readonly activeRejectId = signal<string | null>(null);
  readonly rejectNoteSignal = signal('');

  reportedOnly = false;
  rejectNote   = '';

  ngOnInit(): void {
    this._load();
  }

  reload(): void {
    this.page.set(1);
    this._load();
  }

  changePage(p: number): void {
    this.page.set(p);
    this._load();
  }

  startReject(id: string): void {
    this.activeRejectId.set(id);
    this.rejectNote = '';
    this.rejectNoteSignal.set('');
  }

  cancelReject(): void {
    this.activeRejectId.set(null);
    this.rejectNote = '';
    this.rejectNoteSignal.set('');
  }

  moderate(review: ReviewDto, approve: boolean): void {
    if (!approve && !this.rejectNote.trim()) return;

    this.moderating.set(review.id);

    this._admin
      .moderateReview(review.id, {
        approve,
        note: approve ? undefined : this.rejectNote.trim(),
      })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this.moderating.set(null);
          this.cancelReject();
          this.reviews.update((list) => list.filter((r) => r.id !== review.id));
          this.totalCount.update((n) => n - 1);
          this._notifications.success(approve ? 'Avis approuvé.' : 'Avis rejeté.');
        },
        error: (err) => {
          this.moderating.set(null);
          this._notifications.error(err.error?.message ?? 'Impossible de modérer cet avis.');
        },
      });
  }

  private _load(): void {
    this.loading.set(true);
    this._admin
      .getPendingReviews({
        page:         this.page(),
        pageSize:     10,
        reportedOnly: this.reportedOnly || undefined,
      })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: ({ result, meta }) => {
          this.reviews.set(result.items);
          this.totalCount.set(meta.totalCount);
          this.totalPages.set(meta.totalPages);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }
}
