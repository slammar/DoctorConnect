import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  ViewChild,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/services/auth.service';
import { PatientService, PatientDocument } from '../../../core/services/patient.service';
import { NotificationService } from '../../../core/services/notification.service';

const DOC_TYPES: { value: number; label: string; icon: string }[] = [
  { value: 0, label: 'Ordonnance',   icon: 'bi-file-medical' },
  { value: 1, label: 'Labo',        icon: 'bi-eyedropper' },
  { value: 2, label: 'Radiologie',  icon: 'bi-radioactive' },
  { value: 3, label: 'Assurance',   icon: 'bi-shield' },
  { value: 4, label: 'Autre',       icon: 'bi-file-earmark' },
];

@Component({
  selector: 'dc-patient-documents',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="fade-in-up">
      <div class="d-flex align-items-center justify-content-between mb-4">
        <h1 class="h4 fw-bold mb-0">
          <i class="bi bi-folder2-open me-2 text-primary"></i>Mes documents
        </h1>
        <button class="btn btn-primary btn-sm" (click)="fileInput.click()">
          <i class="bi bi-upload me-1"></i>Importer
        </button>
      </div>

      <!-- Drop zone -->
      <div class="border border-dashed rounded-3 p-5 text-center mb-4 bg-light"
        [class.border-primary]="dragging()"
        (dragover)="$event.preventDefault(); dragging.set(true)"
        (dragleave)="dragging.set(false)"
        (drop)="onDrop($event)">
        <i class="bi bi-cloud-upload display-5 text-muted"></i>
        <p class="mt-2 text-muted small">
          Glissez un fichier ici, ou
          <button type="button" class="btn btn-link btn-sm p-0"
            (click)="fileInput.click()">parcourir</button>
        </p>
        <p class="text-muted" style="font-size:0.75rem">PDF, JPEG, PNG — 10 Mo max</p>
      </div>

      <!-- Hidden file input -->
      <input #fileInput type="file" class="d-none"
        accept=".pdf,.jpg,.jpeg,.png"
        (change)="onFileSelected($event)" />

      <!-- Upload form -->
      @if (pendingFile()) {
        <div class="card border-primary shadow-sm mb-4">
          <div class="card-header bg-primary text-white small">
            <i class="bi bi-file-earmark me-1"></i>{{ pendingFile()!.name }}
          </div>
          <div class="card-body">
            <div class="row g-3 align-items-end">
              <div class="col-sm-4">
                <label class="form-label small fw-medium">Type de document</label>
                <select class="form-select form-select-sm" [(ngModel)]="selectedType">
                  @for (dt of docTypes; track dt.value) {
                    <option [value]="dt.value">{{ dt.label }}</option>
                  }
                </select>
              </div>
              <div class="col-sm-6">
                <label class="form-label small fw-medium">Description (optionnel)</label>
                <input type="text" class="form-control form-control-sm"
                  [(ngModel)]="description"
                  placeholder="ex. Résultats NFS du 20/04/2026"
                  maxlength="500" />
              </div>
              <div class="col-sm-2 d-flex gap-2">
                <button class="btn btn-success btn-sm flex-grow-1"
                  [disabled]="uploading()"
                  (click)="upload()">
                  @if (uploading()) {
                    <span class="spinner-border spinner-border-sm"></span>
                  } @else {
                    <i class="bi bi-check-lg"></i>
                  }
                </button>
                <button class="btn btn-outline-secondary btn-sm"
                  (click)="cancelUpload()">
                  <i class="bi bi-x-lg"></i>
                </button>
              </div>
            </div>
          </div>
        </div>
      }

      <!-- Document grid -->
      @if (loading()) {
        <div class="text-center py-5">
          <div class="spinner-border text-primary"></div>
        </div>
      } @else if (documents().length === 0) {
        <div class="text-center py-5 text-muted">
          <i class="bi bi-folder2 display-4"></i>
          <p class="mt-3">Aucun document pour le moment.</p>
        </div>
      } @else {
        <div class="row g-3">
          @for (doc of documents(); track doc.id) {
            <div class="col-sm-6 col-md-4 col-lg-3">
              <div class="card h-100 shadow-sm">
                <div class="card-body text-center py-3">
                  <i class="bi {{ docIcon(doc.documentType) }} display-5 text-primary mb-2"></i>
                  <p class="small fw-medium mb-0 text-truncate" [title]="doc.fileName">
                    {{ doc.fileName }}
                  </p>
                  <span class="badge bg-secondary bg-opacity-25 text-secondary small mt-1">
                    {{ docLabel(doc.documentType) }}
                  </span>
                  @if (doc.description) {
                    <p class="text-muted small mt-1 mb-0 text-truncate" [title]="doc.description">
                      {{ doc.description }}
                    </p>
                  }
                  <p class="text-muted" style="font-size:0.7rem">
                    {{ doc.createdAt | date:'dd/MM/yyyy' }}
                  </p>
                </div>
                <div class="card-footer d-flex gap-2 p-2">
                  <a class="btn btn-outline-primary btn-sm flex-grow-1"
                    [href]="doc.fileUrl" target="_blank" rel="noopener">
                    <i class="bi bi-download"></i>
                  </a>
                  <button class="btn btn-outline-danger btn-sm"
                    [disabled]="deletingId() === doc.id"
                    (click)="deleteDoc(doc)">
                    @if (deletingId() === doc.id) {
                      <span class="spinner-border spinner-border-sm"></span>
                    } @else {
                      <i class="bi bi-trash3"></i>
                    }
                  </button>
                </div>
              </div>
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class PatientDocumentsComponent implements OnInit {
  @ViewChild('fileInput') fileInputRef!: ElementRef<HTMLInputElement>;

  private readonly _service       = inject(PatientService);
  private readonly _auth          = inject(AuthService);
  private readonly _notifications = inject(NotificationService);
  private readonly _destroyRef    = inject(DestroyRef);

  readonly loading    = signal(false);
  readonly uploading  = signal(false);
  readonly dragging   = signal(false);
  readonly deletingId = signal<string | null>(null);
  readonly documents  = signal<PatientDocument[]>([]);
  readonly pendingFile = signal<File | null>(null);

  selectedType = 4;
  description  = '';

  readonly docTypes = DOC_TYPES;

  private _patientId = '';

  ngOnInit(): void {
    this.loading.set(true);
    this._service
      .getMyProfile()
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (p) => {
          this._patientId = p.id;
          this._loadDocs();
        },
        error: () => this.loading.set(false),
      });
  }

  onFileSelected(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (file) this.pendingFile.set(file);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    const file = event.dataTransfer?.files?.[0];
    if (file) this.pendingFile.set(file);
  }

  cancelUpload(): void {
    this.pendingFile.set(null);
    this.description  = '';
    this.selectedType = 4;
    if (this.fileInputRef) this.fileInputRef.nativeElement.value = '';
  }

  upload(): void {
    const file = this.pendingFile();
    if (!file || !this._patientId) return;

    const fd = new FormData();
    fd.append('file', file, file.name);
    fd.append('documentType', String(this.selectedType));
    if (this.description.trim()) fd.append('description', this.description.trim());

    this.uploading.set(true);
    this._service
      .uploadDocument(this._patientId, fd)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (doc) => {
          this.documents.update((list) => [doc, ...list]);
          this.uploading.set(false);
          this.cancelUpload();
          this._notifications.success('Document importé avec succès.');
        },
        error: (err) => {
          this.uploading.set(false);
          this._notifications.error(err.error?.message ?? 'Impossible d\'importer ce document.');
        },
      });
  }

  deleteDoc(doc: PatientDocument): void {
    this.deletingId.set(doc.id);
    this._service
      .deleteDocument(this._patientId, doc.id)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: () => {
          this.documents.update((list) => list.filter((d) => d.id !== doc.id));
          this.deletingId.set(null);
          this._notifications.success('Document supprimé.');
        },
        error: () => {
          this.deletingId.set(null);
          this._notifications.error('Impossible de supprimer ce document.');
        },
      });
  }

  docIcon(type: number): string { return DOC_TYPES[type]?.icon ?? 'bi-file-earmark'; }
  docLabel(type: number): string { return DOC_TYPES[type]?.label ?? 'Autre'; }

  private _loadDocs(): void {
    this._service
      .getPatientDocuments(this._patientId)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (docs) => { this.documents.set(docs); this.loading.set(false); },
        error: () => this.loading.set(false),
      });
  }
}
