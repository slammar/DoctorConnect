import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { forkJoin } from 'rxjs';
import { DoctorService } from '../../../core/services/doctor.service';
import { AppointmentService } from '../../../core/services/appointment.service';
import { NotificationService } from '../../../core/services/notification.service';
import { Doctor, Specialty, TimeSlot } from '../../../core/models/doctor.model';
import { ApiUrlPipe } from '../../../shared/pipes/api-url.pipe';

type Step = 1 | 2 | 3 | 4;

@Component({
  selector: 'dc-new-appointment',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule, RouterModule, DatePipe, ApiUrlPipe],
  styles: [`
    .wizard-wrap {
      max-width: 820px;
      margin: 0 auto;
    }

    /* ── Stepper ──────────────────────────────────────────────────────────── */
    .stepper {
      display: flex;
      align-items: center;
      margin-bottom: 2rem;
      background: var(--dc-surface);
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius-lg);
      padding: 1.25rem 1.5rem;
    }

    .step-item {
      display: flex;
      align-items: center;
      flex: 1;

      &:last-child .step-connector { display: none; }
    }

    .step-circle {
      width: 36px;
      height: 36px;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 0.875rem;
      font-weight: 700;
      flex-shrink: 0;
      transition: var(--dc-transition-fast);
      border: 2px solid var(--dc-border-strong);
      background: var(--dc-surface);
      color: var(--dc-text-muted);

      &.active {
        border-color: var(--dc-primary);
        background: var(--dc-primary);
        color: #fff;
      }

      &.done {
        border-color: var(--dc-success);
        background: var(--dc-success);
        color: #fff;
      }
    }

    .step-label {
      margin-left: 0.625rem;
      .step-num   { font-size: 0.6875rem; color: var(--dc-text-muted); font-weight: 500; text-transform: uppercase; letter-spacing: 0.08em; }
      .step-title { font-size: 0.875rem; font-weight: 600; color: var(--dc-text); }

      &.active .step-title { color: var(--dc-primary); }
      &.done   .step-title { color: var(--dc-success); }
    }

    .step-connector {
      flex: 1;
      height: 2px;
      background: var(--dc-border);
      margin: 0 0.75rem;

      &.done { background: var(--dc-success); }
    }

    /* ── Card wrapper ─────────────────────────────────────────────────────── */
    .step-card {
      background: var(--dc-surface);
      border: 1px solid var(--dc-border);
      border-radius: var(--dc-radius-lg);
      overflow: hidden;
    }

    .step-header {
      padding: 1.25rem 1.5rem;
      border-bottom: 1px solid var(--dc-border);
      h2 { font-size: 1.125rem; font-weight: 700; margin: 0; }
      p  { color: var(--dc-text-muted); font-size: 0.875rem; margin: 0.25rem 0 0; }
    }

    .step-body { padding: 1.5rem; }

    /* ── Step 1: Doctor search ────────────────────────────────────────────── */
    .search-bar {
      position: relative;
      margin-bottom: 1rem;

      i { position: absolute; left: 0.875rem; top: 50%; transform: translateY(-50%); color: var(--dc-text-muted); }
      input {
        width: 100%;
        padding: 0.625rem 0.875rem 0.625rem 2.5rem;
        border: 1.5px solid var(--dc-border-strong);
        border-radius: var(--dc-radius-sm);
        font-size: 0.9375rem;
        outline: none;
        &:focus { border-color: var(--dc-primary); box-shadow: 0 0 0 3px rgba(15,118,110,0.12); }
      }
    }

    .filters-row {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
      margin-bottom: 1.25rem;

      select {
        padding: 0.4375rem 0.75rem;
        border: 1px solid var(--dc-border-strong);
        border-radius: var(--dc-radius-sm);
        font-size: 0.875rem;
        background: var(--dc-surface);
        outline: none;
        cursor: pointer;
        &:focus { border-color: var(--dc-primary); }
      }
    }

    .doctor-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: 0.875rem;
    }

    .doctor-card {
      border: 2px solid var(--dc-border);
      border-radius: var(--dc-radius);
      padding: 1rem;
      cursor: pointer;
      transition: var(--dc-transition-fast);
      background: var(--dc-surface);

      &:hover { border-color: var(--dc-primary-300); box-shadow: var(--dc-shadow); }
      &.selected { border-color: var(--dc-primary); background: var(--dc-primary-50); }

      .doc-head { display: flex; align-items: center; gap: 0.75rem; margin-bottom: 0.625rem; }
      .doc-avatar {
        width: 44px; height: 44px;
        border-radius: 50%;
        background: linear-gradient(135deg, var(--dc-primary-light), var(--dc-primary));
        display: flex; align-items: center; justify-content: center;
        font-size: 1rem; font-weight: 700; color: #fff;
        flex-shrink: 0;
        overflow: hidden;
        img { width: 100%; height: 100%; object-fit: cover; }
      }
      .doc-name    { font-size: 0.9375rem; font-weight: 600; color: var(--dc-text); }
      .doc-spec    { font-size: 0.8125rem; color: var(--dc-text-muted); }

      .doc-meta {
        display: flex;
        flex-wrap: wrap;
        gap: 0.25rem 0.75rem;
        font-size: 0.75rem;
        color: var(--dc-text-muted);
        span { display: flex; align-items: center; gap: 0.25rem; }
      }

      .selected-check {
        float: right;
        color: var(--dc-primary);
        font-size: 1.25rem;
      }
    }

    /* ── Step 2: Date & Slot ──────────────────────────────────────────────── */
    .date-picker-row {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
      margin-bottom: 1.25rem;

      .date-chip {
        padding: 0.5rem 1rem;
        border: 1.5px solid var(--dc-border-strong);
        border-radius: var(--dc-radius-sm);
        font-size: 0.875rem;
        cursor: pointer;
        background: var(--dc-surface);
        transition: var(--dc-transition-fast);
        white-space: nowrap;

        &:hover   { border-color: var(--dc-primary); color: var(--dc-primary); }
        &.active  { border-color: var(--dc-primary); background: var(--dc-primary); color: #fff; }
        &.disabled { opacity: 0.4; cursor: not-allowed; }
      }
    }

    input[type="date"] {
      padding: 0.5rem 0.75rem;
      border: 1.5px solid var(--dc-border-strong);
      border-radius: var(--dc-radius-sm);
      font-size: 0.875rem;
      outline: none;
      &:focus { border-color: var(--dc-primary); }
    }

    .slot-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(90px, 1fr));
      gap: 0.5rem;
      margin-top: 1.25rem;
    }

    .slot-chip {
      padding: 0.5rem;
      border: 1.5px solid var(--dc-border);
      border-radius: var(--dc-radius-sm);
      text-align: center;
      font-size: 0.8125rem;
      font-weight: 500;
      cursor: pointer;
      transition: var(--dc-transition-fast);
      background: var(--dc-surface);

      &:hover:not(.booked):not(.past) { border-color: var(--dc-primary); color: var(--dc-primary); }
      &.selected   { border-color: var(--dc-primary); background: var(--dc-primary); color: #fff; }
      &.booked     { background: var(--dc-danger-light); border-color: var(--dc-danger-light); color: var(--dc-danger); cursor: not-allowed; text-decoration: line-through; opacity: 0.7; }
      &.past       { background: var(--dc-gray-100); border-color: var(--dc-gray-100); color: var(--dc-text-disabled); cursor: not-allowed; }
    }

    /* ── Steps 3 & 4 ─────────────────────────────────────────────────────── */
    .summary-list {
      list-style: none;
      padding: 0;
      margin: 0;

      li {
        display: flex;
        align-items: center;
        gap: 1rem;
        padding: 0.875rem 0;
        border-bottom: 1px solid var(--dc-border);

        &:last-child { border-bottom: none; }

        .summary-icon {
          width: 38px;
          height: 38px;
          border-radius: var(--dc-radius-sm);
          background: var(--dc-primary-50);
          color: var(--dc-primary);
          display: flex;
          align-items: center;
          justify-content: center;
          font-size: 1rem;
          flex-shrink: 0;
        }

        .summary-key   { font-size: 0.8125rem; color: var(--dc-text-muted); }
        .summary-value { font-size: 0.9375rem; font-weight: 600; color: var(--dc-text); }
      }
    }

    .reason-area {
      margin-top: 1.25rem;

      label { font-size: 0.875rem; font-weight: 500; color: var(--dc-text-secondary); margin-bottom: 0.375rem; display: block; }
      textarea {
        width: 100%;
        border: 1.5px solid var(--dc-border-strong);
        border-radius: var(--dc-radius-sm);
        padding: 0.75rem;
        font-size: 0.9375rem;
        resize: vertical;
        min-height: 90px;
        outline: none;
        &:focus { border-color: var(--dc-primary); box-shadow: 0 0 0 3px rgba(15,118,110,0.12); }
      }
    }

    .virtual-toggle {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      margin-top: 1rem;
      padding: 0.875rem 1rem;
      background: var(--dc-gray-50);
      border-radius: var(--dc-radius);
      cursor: pointer;

      .toggle-track {
        width: 40px;
        height: 22px;
        border-radius: 11px;
        background: var(--dc-gray-300);
        position: relative;
        transition: background 0.2s;
        flex-shrink: 0;

        &.on { background: var(--dc-primary); }

        .toggle-thumb {
          position: absolute;
          top: 3px;
          left: 3px;
          width: 16px;
          height: 16px;
          border-radius: 50%;
          background: #fff;
          transition: left 0.2s;
          box-shadow: 0 1px 3px rgba(0,0,0,0.2);

          &.on { left: 21px; }
        }
      }

      .toggle-label {
        font-size: 0.9375rem;
        font-weight: 500;
        color: var(--dc-text);
      }
    }

    /* ── Nav buttons ─────────────────────────────────────────────────────── */
    .step-nav {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-top: 1.5rem;
      padding-top: 1rem;
      border-top: 1px solid var(--dc-border);
    }

    /* ── Empty / loading states ───────────────────────────────────────────── */
    .empty-state {
      padding: 2.5rem;
      text-align: center;
      color: var(--dc-text-muted);
      i { font-size: 2rem; margin-bottom: 0.75rem; display: block; }
    }
  `],
  template: `
    <div class="wizard-wrap fade-in-up">

      <!-- Page title -->
      <div class="mb-3">
        <h1 class="h4 fw-bold mb-1" style="letter-spacing:-0.02em">Nouvelle consultation</h1>
        <p class="text-muted small mb-0">Prenez rendez-vous avec un médecin en quelques étapes.</p>
      </div>

      <!-- Stepper -->
      <div class="stepper">
        @for (s of steps; track s.n; let i = $index) {
          <div class="step-item">
            <div class="step-circle"
                 [class.active]="step() === s.n"
                 [class.done]="step() > s.n">
              @if (step() > s.n) {
                <i class="bi bi-check-lg"></i>
              } @else {
                {{ s.n }}
              }
            </div>
            <div class="step-label ms-2"
                 [class.active]="step() === s.n"
                 [class.done]="step() > s.n">
              <div class="step-num">Étape {{ s.n }}</div>
              <div class="step-title">{{ s.label }}</div>
            </div>
            @if (i < steps.length - 1) {
              <div class="step-connector flex-grow-1" [class.done]="step() > s.n"></div>
            }
          </div>
        }
      </div>

      <!-- ══════════ STEP 1: Choose doctor ══════════ -->
      @if (step() === 1) {
        <div class="step-card">
          <div class="step-header">
            <h2><i class="bi bi-search-heart me-2" style="color:var(--dc-primary)"></i>Choisissez un médecin</h2>
            <p>Recherchez par nom, spécialité ou ville.</p>
          </div>
          <div class="step-body">

            <div class="search-bar">
              <i class="bi bi-search"></i>
              <input
                type="text"
                placeholder="Nom du médecin, spécialité…"
                [ngModel]="searchQuery()"
                (ngModelChange)="searchQuery.set($event)"
                autocomplete="off" />
            </div>

            <div class="filters-row">
              <select [ngModel]="filterSpecialty()" (ngModelChange)="filterSpecialty.set($event)">
                <option value="">Toutes spécialités</option>
                @for (sp of specialties(); track sp.id) {
                  <option [value]="sp.id">{{ sp.nameFr }}</option>
                }
              </select>
              <select [ngModel]="filterCity()" (ngModelChange)="filterCity.set($event)">
                <option value="">Toutes les villes</option>
                @for (c of cities(); track c) {
                  <option [value]="c">{{ c }}</option>
                }
              </select>
            </div>

            @if (doctorsLoading()) {
              <div class="text-center py-4">
                <div class="spinner-border" style="color:var(--dc-primary)"></div>
              </div>
            } @else if (!filteredDoctors().length) {
              <div class="empty-state">
                <i class="bi bi-person-x"></i>
                <strong>Aucun médecin trouvé</strong>
                <p>Essayez d'autres termes de recherche.</p>
              </div>
            } @else {
              <div class="doctor-grid">
                @for (doc of filteredDoctors(); track doc.id) {
                  <div class="doctor-card"
                       [class.selected]="selectedDoctor()?.id === doc.id"
                       (click)="selectDoctor(doc)">
                    @if (selectedDoctor()?.id === doc.id) {
                      <i class="bi bi-check-circle-fill selected-check"></i>
                    }
                    <div class="doc-head">
                      <div class="doc-avatar">
                        @if (doc.profilePictureUrl | apiUrl) {
                          <img [src]="doc.profilePictureUrl | apiUrl" [alt]="doc.fullName" loading="lazy" />
                        } @else {
                          {{ doc.fullName[0] }}
                        }
                      </div>
                      <div>
                        <div class="doc-name">Dr. {{ doc.fullName }}</div>
                        <div class="doc-spec">{{ doc.speciality }}</div>
                      </div>
                    </div>
                    <div class="doc-meta">
                      @if (doc.city) {
                        <span><i class="bi bi-geo-alt"></i>{{ doc.city }}</span>
                      }
                      @if (doc.consultationFee) {
                        <span><i class="bi bi-cash-coin"></i>{{ doc.consultationFee }} TND</span>
                      }
                      <span><i class="bi bi-star-fill" style="color:#F59E0B"></i>{{ doc.averageRating | number:'1.1-1' }}</span>
                      @if (!doc.isAvailable) {
                        <span style="color:var(--dc-danger)"><i class="bi bi-x-circle"></i>Indisponible</span>
                      }
                    </div>
                  </div>
                }
              </div>
            }

            <div class="step-nav">
              <a class="btn btn-outline-secondary btn-sm" routerLink="/appointments">
                <i class="bi bi-arrow-left me-1"></i>Annuler
              </a>
              <button
                class="btn btn-primary btn-sm"
                [disabled]="!selectedDoctor()"
                (click)="goToStep(2)">
                Choisir un créneau
                <i class="bi bi-arrow-right ms-1"></i>
              </button>
            </div>
          </div>
        </div>
      }

      <!-- ══════════ STEP 2: Date & Time slot ══════════ -->
      @if (step() === 2) {
        <div class="step-card">
          <div class="step-header">
            <h2><i class="bi bi-calendar2-week me-2" style="color:var(--dc-primary)"></i>Choisissez un créneau</h2>
            <p>Dr. {{ selectedDoctor()?.fullName }} · {{ selectedDoctor()?.speciality }}</p>
          </div>
          <div class="step-body">

            <!-- Quick date chips (next 7 days) -->
            <div class="date-picker-row">
              @for (d of nextDays; track d.iso) {
                <button
                  class="date-chip"
                  [class.active]="selectedDate() === d.iso"
                  (click)="selectDate(d.iso)">
                  {{ d.label }}
                </button>
              }
              <input
                type="date"
                [value]="selectedDate()"
                [min]="today"
                #datePicker
                (change)="selectDate(datePicker.value)" />
            </div>

            @if (slotsLoading()) {
              <div class="text-center py-4">
                <div class="spinner-border" style="color:var(--dc-primary)"></div>
              </div>
            } @else if (!selectedDate()) {
              <div class="empty-state">
                <i class="bi bi-calendar3"></i>
                <strong>Sélectionnez une date</strong>
              </div>
            } @else if (!slots().length) {
              <div class="empty-state">
                <i class="bi bi-calendar-x"></i>
                <strong>Aucun créneau disponible</strong>
                <p>Ce médecin n'a pas de disponibilités ce jour-là.</p>
              </div>
            } @else {
              <p class="text-muted small mb-1">
                <i class="bi bi-clock me-1"></i>
                {{ availableSlotCount() }} créneau(x) disponible(s)
              </p>
              <div class="slot-grid">
                @for (slot of slots(); track slot.startTime) {
                  <button
                    class="slot-chip"
                    [class.selected]="selectedSlot()?.startTime === slot.startTime"
                    [class.booked]="slot.isBooked || !slot.isAvailable && !slot.isPast"
                    [class.past]="slot.isPast"
                    [disabled]="!slot.isAvailable"
                    (click)="selectSlot(slot)">
                    {{ slot.startTime }}
                  </button>
                }
              </div>
            }

            <div class="step-nav">
              <button class="btn btn-outline-secondary btn-sm" (click)="goToStep(1)">
                <i class="bi bi-arrow-left me-1"></i>Retour
              </button>
              <button
                class="btn btn-primary btn-sm"
                [disabled]="!selectedSlot()"
                (click)="goToStep(3)">
                Informations patient
                <i class="bi bi-arrow-right ms-1"></i>
              </button>
            </div>
          </div>
        </div>
      }

      <!-- ══════════ STEP 3: Patient info ══════════ -->
      @if (step() === 3) {
        <div class="step-card">
          <div class="step-header">
            <h2><i class="bi bi-person-lines-fill me-2" style="color:var(--dc-primary)"></i>Informations sur la consultation</h2>
            <p>Précisez le motif et les modalités de votre consultation.</p>
          </div>
          <div class="step-body">

            <!-- Reason -->
            <div class="reason-area">
              <label for="reason">
                Motif de consultation
                <span class="text-muted fw-normal">(optionnel)</span>
              </label>
              <textarea
                id="reason"
                [(ngModel)]="reason"
                placeholder="Décrivez brièvement le motif de votre consultation…"
                maxlength="500">
              </textarea>
            </div>

            <!-- Virtual toggle -->
            <div class="virtual-toggle mt-3" (click)="isVirtual = !isVirtual">
              <div class="toggle-track" [class.on]="isVirtual">
                <div class="toggle-thumb" [class.on]="isVirtual"></div>
              </div>
              <div>
                <div class="toggle-label">
                  <i class="bi bi-camera-video me-1" style="color:var(--dc-primary)"></i>
                  Consultation en ligne
                </div>
                <div class="text-muted" style="font-size:0.8125rem">
                  Recevez un lien de visioconférence après confirmation
                </div>
              </div>
            </div>

            <!-- First visit toggle -->
            <div class="virtual-toggle" (click)="isFirstVisit = !isFirstVisit">
              <div class="toggle-track" [class.on]="isFirstVisit">
                <div class="toggle-thumb" [class.on]="isFirstVisit"></div>
              </div>
              <div>
                <div class="toggle-label">
                  <i class="bi bi-person-plus me-1" style="color:var(--dc-primary)"></i>
                  Première visite chez ce médecin
                </div>
                <div class="text-muted" style="font-size:0.8125rem">
                  Cochez si c'est votre premier rendez-vous avec ce praticien
                </div>
              </div>
            </div>

            <div class="step-nav">
              <button class="btn btn-outline-secondary btn-sm" (click)="goToStep(2)">
                <i class="bi bi-arrow-left me-1"></i>Retour
              </button>
              <button class="btn btn-primary btn-sm" (click)="goToStep(4)">
                Vérifier le récapitulatif
                <i class="bi bi-arrow-right ms-1"></i>
              </button>
            </div>
          </div>
        </div>
      }

      <!-- ══════════ STEP 4: Confirm / Summary ══════════ -->
      @if (step() === 4) {
        <div class="step-card">
          <div class="step-header">
            <h2><i class="bi bi-check-circle me-2" style="color:var(--dc-primary)"></i>Récapitulatif</h2>
            <p>Vérifiez les informations avant de confirmer.</p>
          </div>
          <div class="step-body">

            <ul class="summary-list">
              <li>
                <div class="summary-icon"><i class="bi bi-person-badge"></i></div>
                <div>
                  <div class="summary-key">Médecin</div>
                  <div class="summary-value">Dr. {{ selectedDoctor()?.fullName }}</div>
                </div>
              </li>
              <li>
                <div class="summary-icon"><i class="bi bi-hospital"></i></div>
                <div>
                  <div class="summary-key">Spécialité</div>
                  <div class="summary-value">{{ selectedDoctor()?.speciality }}</div>
                </div>
              </li>
              @if (selectedDoctor()?.clinicName) {
                <li>
                  <div class="summary-icon"><i class="bi bi-building"></i></div>
                  <div>
                    <div class="summary-key">Cabinet</div>
                    <div class="summary-value">{{ selectedDoctor()?.clinicName }}</div>
                  </div>
                </li>
              }
              <li>
                <div class="summary-icon"><i class="bi bi-calendar-event"></i></div>
                <div>
                  <div class="summary-key">Date et heure</div>
                  <div class="summary-value">{{ confirmedAt() | date:'EEEE d MMMM yyyy · HH:mm':'':'fr' }}</div>
                </div>
              </li>
              <li>
                <div class="summary-icon"><i class="bi bi-camera-video"></i></div>
                <div>
                  <div class="summary-key">Type</div>
                  <div class="summary-value">{{ isVirtual ? 'Consultation en ligne' : 'En personne' }}</div>
                </div>
              </li>
              @if (reason) {
                <li>
                  <div class="summary-icon"><i class="bi bi-chat-text"></i></div>
                  <div>
                    <div class="summary-key">Motif</div>
                    <div class="summary-value">{{ reason }}</div>
                  </div>
                </li>
              }
              @if (selectedDoctor()?.consultationFee) {
                <li>
                  <div class="summary-icon"><i class="bi bi-cash-coin"></i></div>
                  <div>
                    <div class="summary-key">Tarif consultation</div>
                    <div class="summary-value">{{ selectedDoctor()?.consultationFee }} TND</div>
                  </div>
                </li>
              }
            </ul>

            <!-- Conflict error with back-to-slot action -->
            @if (submitError()) {
              <div class="mt-3 p-3 rounded d-flex align-items-center gap-3"
                   style="background:var(--dc-danger-light);color:var(--dc-danger-text);font-size:.875rem">
                <i class="bi bi-exclamation-triangle-fill flex-shrink-0"></i>
                <span class="flex-grow-1">{{ submitError() }}</span>
                @if (isConflictError()) {
                  <button class="btn btn-sm btn-outline-danger flex-shrink-0" (click)="backToSlot()">
                    <i class="bi bi-arrow-left me-1"></i>Choisir un autre créneau
                  </button>
                }
              </div>
            }

            <div class="step-nav">
              <button class="btn btn-outline-secondary btn-sm" (click)="goToStep(3)">
                <i class="bi bi-arrow-left me-1"></i>Retour
              </button>
              <button
                class="btn btn-primary"
                [disabled]="submitting()"
                (click)="confirm()">
                @if (submitting()) {
                  <span class="spinner-border spinner-border-sm me-2"></span>
                } @else {
                  <i class="bi bi-calendar-check me-1"></i>
                }
                Confirmer le rendez-vous
              </button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
})
export class NewAppointmentComponent implements OnInit {
  private readonly _doctorSvc  = inject(DoctorService);
  private readonly _apptSvc    = inject(AppointmentService);
  private readonly _notif      = inject(NotificationService);
  private readonly _router     = inject(Router);
  private readonly _destroyRef = inject(DestroyRef);

  readonly step = signal<Step>(1);

  // Step 1
  readonly searchQuery     = signal('');
  readonly filterSpecialty = signal('');
  readonly filterCity      = signal('');
  readonly doctors         = signal<Doctor[]>([]);
  readonly specialties     = signal<Specialty[]>([]);
  readonly doctorsLoading  = signal(false);
  readonly selectedDoctor  = signal<Doctor | null>(null);

  // Step 2
  readonly selectedDate   = signal('');
  readonly slots          = signal<TimeSlot[]>([]);
  readonly slotsLoading   = signal(false);
  readonly selectedSlot   = signal<TimeSlot | null>(null);
  readonly today = new Date().toISOString().split('T')[0];

  // Step 3
  reason       = '';
  isVirtual    = false;
  isFirstVisit = false;

  // Step 4
  readonly submitting     = signal(false);
  readonly submitError    = signal<string | null>(null);
  readonly isConflictError = signal(false);

  // ── Computed ──────────────────────────────────────────────────────────────

  readonly filteredDoctors = computed(() => {
    const q  = this.searchQuery().toLowerCase();
    const sp = this.filterSpecialty();
    const ct = this.filterCity();

    return this.doctors().filter(d => {
      const matchQ  = !q  || d.fullName.toLowerCase().includes(q) || d.speciality.toLowerCase().includes(q);
      const matchSp = !sp || d.specialtyId === sp;
      const matchCt = !ct || d.city === ct;
      return matchQ && matchSp && matchCt;
    });
  });

  readonly cities = computed(() => {
    const all = this.doctors().map(d => d.city).filter(Boolean) as string[];
    return [...new Set(all)].sort();
  });

  readonly availableSlotCount = computed(() =>
    this.slots().filter(s => s.isAvailable).length
  );

  readonly confirmedAt = computed(() => {
    const d = this.selectedDate();
    const t = this.selectedSlot()?.startTime ?? '00:00';
    return d ? new Date(`${d}T${t}:00`) : null;
  });

  readonly steps = [
    { n: 1 as Step, label: 'Médecin' },
    { n: 2 as Step, label: 'Créneau' },
    { n: 3 as Step, label: 'Informations' },
    { n: 4 as Step, label: 'Confirmation' },
  ];

  readonly nextDays: { iso: string; label: string }[] = Array.from({ length: 7 }, (_, i) => {
    const d = new Date();
    d.setDate(d.getDate() + i);
    return {
      iso:   d.toISOString().split('T')[0],
      label: i === 0 ? "Aujourd'hui"
           : i === 1 ? 'Demain'
           : new Intl.DateTimeFormat('fr', { weekday: 'short', day: 'numeric' }).format(d),
    };
  });

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  ngOnInit(): void {
    this.doctorsLoading.set(true);
    forkJoin({
      specialties: this._doctorSvc.getSpecialties(),
      doctors:     this._doctorSvc.search({ pageSize: 50 }),
    })
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: ({ specialties, doctors }) => {
          this.specialties.set(specialties);
          this.doctors.set(doctors.result.items);
          this.doctorsLoading.set(false);
        },
        error: () => this.doctorsLoading.set(false),
      });
  }

  // ── Step 1 actions ────────────────────────────────────────────────────────

  selectDoctor(doc: Doctor): void {
    this.selectedDoctor.set(doc);
  }

  // ── Step 2 actions ────────────────────────────────────────────────────────

  selectDate(date: string): void {
    this.selectedDate.set(date);
    this.selectedSlot.set(null);
    this.slots.set([]);

    if (!date || !this.selectedDoctor()) return;

    this.slotsLoading.set(true);
    this._doctorSvc.getAvailableSlots(this.selectedDoctor()!.id, date).subscribe({
      next:  (s) => { this.slots.set(s); this.slotsLoading.set(false); },
      error: () => this.slotsLoading.set(false),
    });
  }

  selectSlot(slot: TimeSlot): void {
    this.selectedSlot.set(slot);
  }

  // ── Step 4 actions ────────────────────────────────────────────────────────

  confirm(): void {
    const doctor = this.selectedDoctor();
    const date   = this.selectedDate();
    const slot   = this.selectedSlot();
    if (!doctor || !date || !slot) return;

    const scheduledAt = `${date}T${slot.startTime}:00`;

    this.submitting.set(true);
    this.submitError.set(null);
    this.isConflictError.set(false);

    this._apptSvc.create({
      doctorId:    doctor.id,
      scheduledAt,
      reason:      this.reason.trim() || null,
      isFirstVisit: this.isFirstVisit,
      isVirtual:   this.isVirtual,
    }).subscribe({
      next: (appt) => {
        this._notif.success('Rendez-vous pris avec succès !');
        this._router.navigate(['/appointments', appt.id]);
      },
      error: (err) => {
        this.submitting.set(false);
        const status = err?.status;
        if (status === 409) {
          this.submitError.set('Ce créneau vient d\'être réservé par un autre patient.');
          this.isConflictError.set(true);
        } else {
          this.submitError.set(err?.error?.message ?? 'Impossible de créer le rendez-vous. Veuillez réessayer.');
        }
      },
      complete: () => this.submitting.set(false),
    });
  }

  backToSlot(): void {
    this.selectedSlot.set(null);
    this.submitError.set(null);
    this.isConflictError.set(false);
    this.goToStep(2);
  }

  goToStep(n: Step): void {
    this.step.set(n);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

}
