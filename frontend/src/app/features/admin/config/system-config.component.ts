import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  AdminService,
  SystemSettingDto,
  BulkSettingUpdate,
} from '../../../core/services/admin.service';
import { NotificationService } from '../../../core/services/notification.service';

interface EditableSetting extends SystemSettingDto {
  editedValue: string | null;
  dirty: boolean;
}

@Component({
  selector: 'dc-system-config',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  styles: [`
    .page-header { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 1rem; margin-bottom: 1.5rem; }
    .page-header h1 { font-size: 1.5rem; font-weight: 700; margin: 0; letter-spacing: -0.02em; }
    .page-header p  { color: var(--dc-text-muted); font-size: 0.875rem; margin: 0.25rem 0 0; }

    .category-card {
      background: var(--dc-surface);
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius-lg);
      overflow: hidden;
      margin-bottom: 1.25rem;
    }
    .category-header {
      padding: 0.875rem 1.25rem;
      border-bottom: 1px solid var(--dc-border);
      background: var(--dc-gray-50);
      display: flex; align-items: center; gap: 0.5rem;
      h3 { font-size: 0.9375rem; font-weight: 600; margin: 0; }
    }
    .setting-row {
      display: grid; grid-template-columns: 1fr 1fr auto; gap: 1rem; align-items: center;
      padding: 0.875rem 1.25rem; border-bottom: 1px solid var(--dc-border);
      &:last-child { border-bottom: none; }
    }
    .setting-meta { min-width: 0; }
    .setting-key  { font-size: 0.875rem; font-weight: 600; font-family: monospace; color: var(--dc-text); margin-bottom: 0.125rem; }
    .setting-desc { font-size: 0.8rem; color: var(--dc-text-muted); }
    .dirty-dot    { width: 6px; height: 6px; border-radius: 50%; background: var(--dc-warning); display: inline-block; margin-left: 4px; }
  `],
  template: `
    <div class="page-header fade-in-up">
      <div>
        <h1>Configuration système</h1>
        <p>Paramètres de la plateforme modifiables sans redémarrage.</p>
      </div>
      <button class="btn btn-primary btn-sm" [disabled]="!hasDirty() || saving()" (click)="saveAll()">
        @if (saving()) { <span class="spinner-border spinner-border-sm me-1"></span> }
        <i class="bi bi-save me-1"></i>Enregistrer les modifications
      </button>
    </div>

    @if (loading()) {
      <div class="text-center py-5">
        <div class="spinner-border" style="color: var(--dc-primary)"></div>
      </div>
    } @else {
      @for (cat of categories(); track cat) {
        <div class="category-card fade-in-up">
          <div class="category-header">
            <i class="bi bi-gear text-primary"></i>
            <h3>{{ cat }}</h3>
            <small class="text-muted ms-auto">{{ settingsFor(cat).length }} paramètre(s)</small>
          </div>

          @for (s of settingsFor(cat); track s.key) {
            <div class="setting-row">
              <div class="setting-meta">
                <div class="setting-key">
                  {{ s.key }}
                  @if (s.dirty) { <span class="dirty-dot" title="Modifié"></span> }
                </div>
                @if (s.description) {
                  <div class="setting-desc">{{ s.description }}</div>
                }
                <div class="setting-desc">Type: <code>{{ s.dataType }}</code></div>
              </div>

              <div>
                @if (s.dataType === 'bool') {
                  <select class="form-select form-select-sm" [(ngModel)]="s.editedValue" (ngModelChange)="markDirty(s)">
                    <option value="true">true</option>
                    <option value="false">false</option>
                  </select>
                } @else if (s.dataType === 'int' || s.dataType === 'decimal') {
                  <input type="number" class="form-control form-control-sm" [(ngModel)]="s.editedValue" (ngModelChange)="markDirty(s)">
                } @else {
                  <input type="text" class="form-control form-control-sm" [(ngModel)]="s.editedValue" (ngModelChange)="markDirty(s)">
                }
              </div>

              <div class="text-muted small" style="white-space: nowrap">
                {{ s.updatedAt | date:'dd/MM/yy' }}
              </div>
            </div>
          }
        </div>
      }
    }
  `,
})
export class SystemConfigComponent implements OnInit {
  private readonly _admin  = inject(AdminService);
  private readonly _notify = inject(NotificationService);

  readonly loading    = signal(false);
  readonly saving     = signal(false);
  readonly categories = signal<string[]>([]);

  private _allSettings: EditableSetting[] = [];

  ngOnInit(): void { this._load(); }

  settingsFor(category: string): EditableSetting[] {
    return this._allSettings.filter((s) => s.category === category);
  }

  hasDirty(): boolean { return this._allSettings.some((s) => s.dirty); }

  markDirty(s: EditableSetting): void { s.dirty = true; }

  saveAll(): void {
    const dirty = this._allSettings.filter((s) => s.dirty);
    if (!dirty.length) return;

    const updates: BulkSettingUpdate[] = dirty.map((s) => ({
      key: s.key,
      value: s.editedValue != null ? String(s.editedValue) : null,
    }));
    this.saving.set(true);
    this._admin.bulkUpdateSettings(updates).subscribe({
      next: () => {
        dirty.forEach((s) => { s.value = s.editedValue; s.dirty = false; });
        this._notify.success(`${dirty.length} paramètre(s) mis à jour.`);
        this.saving.set(false);
      },
      error: () => { this._notify.error('Impossible d\'enregistrer les paramètres.'); this.saving.set(false); },
    });
  }

  private _load(): void {
    this.loading.set(true);
    this._admin.getSettings().subscribe({
      next: (grouped) => {
        this._allSettings = Object.values(grouped).flat().map((s) => ({
          ...s,
          editedValue: s.value,
          dirty: false,
        }));
        this.categories.set(Object.keys(grouped).sort());
        this.loading.set(false);
      },
      error: () => { this._notify.error('Impossible de charger les paramètres.'); this.loading.set(false); },
    });
  }
}
