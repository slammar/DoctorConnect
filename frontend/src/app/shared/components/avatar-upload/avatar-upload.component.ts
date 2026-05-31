import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  EventEmitter,
  Input,
  OnDestroy,
  Output,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subject, takeUntil } from 'rxjs';
import { UploadService } from '../../../core/services/upload.service';
import { NotificationService } from '../../../core/services/notification.service';
import { UploadResult, UploadStatus } from '../../../core/models/upload.model';
import { ApiUrlPipe } from '../../pipes/api-url.pipe';

/**
 * Reusable avatar upload component.
 *
 * Usage:
 * ```html
 * <dc-avatar-upload
 *   [currentUrl]="doctor.profilePictureUrl"
 *   [altText]="doctor.fullName"
 *   (uploaded)="onAvatarUploaded($event)"
 *   (deleted)="onAvatarDeleted()" />
 * ```
 *
 * Features:
 * - Click to browse or drag-and-drop
 * - Live preview before upload
 * - Upload progress bar
 * - Delete current avatar
 * - Client-side validation (type + size) with server-side confirmation
 */
@Component({
  selector: 'dc-avatar-upload',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, ApiUrlPipe],
  template: `
    <div class="avatar-upload">

      <!-- ── Preview / Drop zone ──────────────────────────────────────── -->
      <div
        class="avatar-wrapper"
        [class.drag-over]="isDragOver()"
        [class.uploading]="status() === 'uploading'"
        (dragover)="onDragOver($event)"
        (dragleave)="onDragLeave()"
        (drop)="onDrop($event)"
        (click)="fileInput.click()"
        role="button"
        [attr.aria-label]="avatarUrl() ? 'Changer la photo de profil' : 'Ajouter une photo de profil'"
        tabindex="0"
        (keydown.enter)="fileInput.click()"
        (keydown.space)="fileInput.click()">

        <!-- Avatar image or placeholder -->
        @if (displayUrl()) {
          <img
            [src]="displayUrl() | apiUrl"
            [alt]="altText"
            class="avatar-img"
            loading="eager"
            (error)="onImageError()" />
        } @else {
          <div class="avatar-placeholder">
            <i class="bi bi-person-fill"></i>
          </div>
        }

        <!-- Upload progress overlay -->
        @if (status() === 'uploading') {
          <div class="upload-overlay">
            <div class="progress-ring">
              <span class="progress-pct">{{ progress() }}%</span>
            </div>
          </div>
        } @else {
          <!-- Hover overlay (only when not uploading) -->
          <div class="hover-overlay">
            <i class="bi bi-camera-fill"></i>
            <span class="hover-label">
              {{ avatarUrl() ? 'Changer' : 'Ajouter' }}
            </span>
          </div>
        }
      </div>

      <!-- ── Progress bar ──────────────────────────────────────────────── -->
      @if (status() === 'uploading') {
        <div class="progress mt-2" style="height:4px">
          <div
            class="progress-bar progress-bar-striped progress-bar-animated"
            role="progressbar"
            [style.width.%]="progress()"
            [attr.aria-valuenow]="progress()"
            aria-valuemin="0"
            aria-valuemax="100">
          </div>
        </div>
      }

      <!-- ── Error message ─────────────────────────────────────────────── -->
      @if (errorMessage()) {
        <p class="text-danger small mt-1 mb-0">
          <i class="bi bi-exclamation-circle me-1"></i>{{ errorMessage() }}
        </p>
      }

      <!-- ── Delete button ─────────────────────────────────────────────── -->
      @if (avatarUrl() && status() !== 'uploading') {
        <button
          type="button"
          class="btn btn-link btn-sm text-danger p-0 mt-1"
          (click)="deleteAvatar($event)"
          [disabled]="status() === 'uploading'">
          <i class="bi bi-trash me-1"></i>Supprimer la photo
        </button>
      }

      <!-- ── Hint text ─────────────────────────────────────────────────── -->
      @if (showHint) {
        <p class="text-muted" style="font-size:0.75rem;margin-top:6px;margin-bottom:0">
          JPEG, PNG ou WebP · max 5 Mo
        </p>
      }

      <!-- Hidden file input -->
      <input
        #fileInput
        type="file"
        accept="image/jpeg,image/png,image/webp"
        class="visually-hidden"
        (change)="onFileSelected($event)" />

    </div>
  `,
  styles: [`
    .avatar-upload {
      display: inline-flex;
      flex-direction: column;
      align-items: center;
    }

    .avatar-wrapper {
      position: relative;
      width: 96px;
      height: 96px;
      border-radius: 50%;
      cursor: pointer;
      overflow: hidden;
      border: 2px dashed #dee2e6;
      transition: border-color 0.2s, box-shadow 0.2s;
      outline: none;

      &:hover,
      &:focus-visible {
        border-color: #0d6efd;
        box-shadow: 0 0 0 3px rgba(13, 110, 253, 0.15);
      }

      &.drag-over {
        border-color: #0d6efd;
        background: rgba(13, 110, 253, 0.05);
        box-shadow: 0 0 0 4px rgba(13, 110, 253, 0.2);
      }

      &.uploading {
        cursor: default;
        pointer-events: none;
      }
    }

    .avatar-img {
      width: 100%;
      height: 100%;
      object-fit: cover;
      border-radius: 50%;
    }

    .avatar-placeholder {
      width: 100%;
      height: 100%;
      display: flex;
      align-items: center;
      justify-content: center;
      background: #e9ecef;
      color: #6c757d;
      font-size: 2.5rem;
      border-radius: 50%;
    }

    .hover-overlay {
      position: absolute;
      inset: 0;
      border-radius: 50%;
      background: rgba(0, 0, 0, 0.45);
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      color: #fff;
      opacity: 0;
      transition: opacity 0.2s;
      font-size: 1.1rem;
      gap: 2px;

      .hover-label {
        font-size: 0.65rem;
        font-weight: 600;
        letter-spacing: 0.04em;
        text-transform: uppercase;
      }
    }

    .avatar-wrapper:hover .hover-overlay,
    .avatar-wrapper:focus-visible .hover-overlay {
      opacity: 1;
    }

    .upload-overlay {
      position: absolute;
      inset: 0;
      border-radius: 50%;
      background: rgba(0, 0, 0, 0.55);
      display: flex;
      align-items: center;
      justify-content: center;
      color: #fff;
    }

    .progress-ring {
      display: flex;
      align-items: center;
      justify-content: center;
    }

    .progress-pct {
      font-size: 0.85rem;
      font-weight: 700;
    }
  `],
})
export class AvatarUploadComponent implements OnDestroy {
  private readonly _upload        = inject(UploadService);
  private readonly _notifications = inject(NotificationService);
  private readonly _destroy$      = new Subject<void>();

  @ViewChild('fileInput') fileInputRef!: ElementRef<HTMLInputElement>;

  /** Current avatar URL (from parent — updated after successful upload). */
  @Input() set currentUrl(val: string | null | undefined) {
    this.avatarUrl.set(val ?? null);
  }

  /** Alt text for the avatar `<img>`. */
  @Input() altText = 'Photo de profil';

  /** Show the "JPEG, PNG ou WebP · max 5 Mo" hint text below the avatar. Default true. */
  @Input() showHint = true;

  /** Emits the new public URL after a successful upload. */
  @Output() uploaded = new EventEmitter<string>();

  /** Emits when the avatar is successfully deleted. */
  @Output() deleted = new EventEmitter<void>();

  // ── Signals ───────────────────────────────────────────────────────────────
  readonly status      = signal<UploadStatus>('idle');
  readonly progress    = signal(0);
  readonly errorMessage = signal<string | null>(null);
  readonly isDragOver  = signal(false);

  /** Readable signal for the current avatar URL (set via @Input). */
  readonly avatarUrl   = signal<string | null>(null);
  private readonly _previewUrl = signal<string | null>(null);

  /** Shows preview while uploading, current URL otherwise. */
  readonly displayUrl = computed(() => this._previewUrl() ?? this.avatarUrl());

  // ── File selection ────────────────────────────────────────────────────────

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file  = input.files?.[0];
    if (!file) return;
    // Reset input so selecting the same file again triggers change
    input.value = '';
    this._processFile(file);
  }

  // ── Drag & Drop ───────────────────────────────────────────────────────────

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(true);
  }

  onDragLeave(): void {
    this.isDragOver.set(false);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(false);

    const file = event.dataTransfer?.files?.[0];
    if (file) this._processFile(file);
  }

  // ── Image error fallback ──────────────────────────────────────────────────

  onImageError(): void {
    this._previewUrl.set(null);
    this.avatarUrl.set(null);
  }

  // ── Delete ────────────────────────────────────────────────────────────────

  deleteAvatar(event: MouseEvent): void {
    event.stopPropagation(); // prevent bubbling to the drop zone
    if (this.status() === 'uploading') return;

    this.status.set('uploading');
    this.errorMessage.set(null);

    this._upload.deleteAvatar()
      .pipe(takeUntil(this._destroy$))
      .subscribe({
        next: () => {
          this.avatarUrl.set(null);
          this._previewUrl.set(null);
          this.status.set('idle');
          this.deleted.emit();
          this._notifications.success('Photo de profil supprimée.');
        },
        error: () => {
          this.status.set('error');
          this.errorMessage.set('Impossible de supprimer la photo. Veuillez réessayer.');
        },
      });
  }

  ngOnDestroy(): void {
    this._destroy$.next();
    this._destroy$.complete();
    // Revoke any object URL created for preview to avoid memory leaks
    if (this._previewUrl()) URL.revokeObjectURL(this._previewUrl()!);
  }

  // ── Private ───────────────────────────────────────────────────────────────

  private _processFile(file: File): void {
    // Client-side validation (mirrors server rules for instant feedback)
    const error = this._upload.validateFile(file);
    if (error) {
      this.errorMessage.set(error);
      this.status.set('error');
      return;
    }

    // Show preview immediately (object URL is revoked in ngOnDestroy)
    const previewUrl = URL.createObjectURL(file);
    this._previewUrl.set(previewUrl);

    this.status.set('uploading');
    this.progress.set(0);
    this.errorMessage.set(null);

    this._upload.uploadAvatar(file)
      .pipe(takeUntil(this._destroy$))
      .subscribe({
        next: (value) => {
          if (typeof value === 'number') {
            this.progress.set(value);
          } else {
            // Final UploadResult
            URL.revokeObjectURL(previewUrl);
            this._previewUrl.set(null);
            this.avatarUrl.set(value.url);
            this.status.set('success');
            this.progress.set(100);
            this.uploaded.emit(value.url);
            this._notifications.success('Photo de profil mise à jour.');

            // Reset to idle after a short visual confirmation delay
            setTimeout(() => {
              if (this.status() === 'success') this.status.set('idle');
            }, 1500);
          }
        },
        error: (err: unknown) => {
          URL.revokeObjectURL(previewUrl);
          this._previewUrl.set(null);
          this.status.set('error');
          const msg = err instanceof Error ? err.message : 'Erreur lors de l\'upload.';
          this.errorMessage.set(msg);
          this._notifications.error(msg);
        },
      });
  }
}
