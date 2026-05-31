import {
  ChangeDetectionStrategy,
  Component,
  Input,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { ReactiveFormsModule, FormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { DoctorService } from '../../../core/services/doctor.service';
import { AppointmentService } from '../../../core/services/appointment.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AuthService } from '../../../core/services/auth.service';
import {
  BlockedTime,
  DoctorAvailability,
  DoctorDetail,
  DoctorStatistics,
  Schedule,
  ScheduleSlotRequest,
} from '../../../core/models/doctor.model';
import { DcValidators } from '../../../shared/validators/custom.validators';
import { AvatarUploadComponent } from '../../../shared/components/avatar-upload/avatar-upload.component';
import { AvailabilityGridComponent } from '../../../shared/components/availability-grid/availability-grid.component';
import { RatingStarsComponent } from '../../../shared/components/rating-stars/rating-stars.component';
import { ReviewListComponent } from '../../../shared/components/review-list/review-list.component';
import { ReviewFormComponent } from '../../reviews/review-form/review-form.component';
import { ApiUrlPipe } from '../../../shared/pipes/api-url.pipe';
import { ReviewService, ReviewDto } from '../../../core/services/review.service';

// Day-of-week labels (0 = Sunday … 6 = Saturday)
const DAY_LABELS = ['Dim', 'Lun', 'Mar', 'Mer', 'Jeu', 'Ven', 'Sam'];
const DAY_NAMES_FULL = ['Dimanche', 'Lundi', 'Mardi', 'Mercredi', 'Jeudi', 'Vendredi', 'Samedi'];

@Component({
  selector: 'dc-doctor-detail',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, ReactiveFormsModule, AvatarUploadComponent, AvailabilityGridComponent, RatingStarsComponent, ReviewListComponent, ReviewFormComponent, ApiUrlPipe, FormsModule],
  styles: [`
    /* ── Page shell ────────────────────────────────────────────────────── */
    :host {
      display: block;
      min-height: 100vh;
      background: #F8FAFC;
      font-family: 'Inter', system-ui, sans-serif;
    }
    .dd-page { display: flex; flex-direction: column; min-height: 100vh; }

    /* ── Navbar ────────────────────────────────────────────────────────── */
    .dd-nav {
      position: fixed; top: 0; left: 0; right: 0;
      height: 62px;
      background: #fff;
      border-bottom: 1px solid #E2E8F0;
      box-shadow: 0 1px 8px rgba(0,0,0,0.06);
      z-index: 200;
    }
    .dd-nav-inner {
      padding: 0 2rem; height: 62px;
      display: flex; align-items: center; gap: 1.5rem;
    }
    .dd-brand {
      display: flex; align-items: center; gap: 0.5rem;
      font-weight: 700; font-size: 1.125rem;
      color: #0F766E; text-decoration: none;
      letter-spacing: -0.02em; flex-shrink: 0;
    }
    .dd-brand-icon {
      width: 34px; height: 34px;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border-radius: 8px;
      display: flex; align-items: center; justify-content: center;
      color: #fff; font-size: 0.9375rem; flex-shrink: 0;
    }
    .dd-nav-links { display: flex; align-items: center; gap: 0.125rem; flex: 1; }
    .nav-lnk {
      padding: 0.375rem 0.875rem; border-radius: 6px;
      color: #64748B; font-size: 0.9rem; font-weight: 500;
      text-decoration: none; transition: all 0.15s ease;
    }
    .nav-lnk:hover { color: #0F766E; background: #F0FDFA; }
    .dd-nav-end { margin-left: auto; display: flex; align-items: center; gap: 0.625rem; }
    .btn-ghost-nav {
      padding: 0.375rem 1rem; border-radius: 6px;
      border: 1.5px solid #CBD5E1; background: transparent;
      color: #475569; font-size: 0.875rem; font-weight: 500;
      text-decoration: none; transition: all 0.15s ease;
    }
    .btn-ghost-nav:hover { background: #F1F5F9; color: #0F766E; border-color: #0F766E; }
    .btn-solid-nav {
      padding: 0.375rem 1.25rem; border-radius: 6px;
      background: #0F766E; border: none;
      color: #fff; font-size: 0.875rem; font-weight: 600;
      text-decoration: none; transition: background 0.15s ease;
    }
    .btn-solid-nav:hover { background: #115E59; color: #fff; }
    .btn-user {
      display: flex; align-items: center; gap: 0.5rem;
      padding: 0.375rem 0.875rem; border-radius: 8px;
      background: #F0FDFA; color: #0F766E;
      text-decoration: none; font-size: 0.875rem; font-weight: 500;
    }
    .btn-user:hover { background: #CCFBF1; }
    .user-av {
      width: 28px; height: 28px; border-radius: 50%;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      display: flex; align-items: center; justify-content: center;
      font-size: 0.8125rem; font-weight: 700; color: #fff;
    }

    /* ── Breadcrumb ────────────────────────────────────────────────────── */
    .dd-crumb-bar {
      margin-top: 62px;
      background: #fff;
      border-bottom: 1px solid #E2E8F0;
      padding: 0.75rem 2rem;
    }
    .dd-crumb-inner {
      display: flex; align-items: center; gap: 0.5rem;
    }
    .crumb-back {
      display: inline-flex; align-items: center; gap: 0.375rem;
      color: #0F766E; text-decoration: none; font-size: 0.875rem; font-weight: 500;
      transition: color 0.15s ease;
    }
    .crumb-back:hover { color: #115E59; }
    .crumb-sep { color: #CBD5E1; font-size: 0.75rem; }
    .crumb-current { font-size: 0.875rem; font-weight: 600; color: #0F172A; }

    /* ── Main content area ─────────────────────────────────────────────── */
    .dd-main { flex: 1; padding: 1.75rem 2rem 3rem; }
    .dd-container { }
    .dd-loading { text-align: center; padding: 5rem 2rem; margin-top: 62px; }

    /* ── Not-found state ──────────────────────────────────────────────── */
    .dd-not-found {
      text-align: center; padding: 5rem 2rem;
    }
    .dd-not-found i { font-size: 3rem; color: #CBD5E1; display: block; margin-bottom: 1rem; }
    .dd-not-found p { color: #64748B; margin-bottom: 1.5rem; }

    /* ── Profile card ─────────────────────────────────────────────────── */
    .dc-profile-card {
      background: #fff;
      border: 1.5px solid #E2E8F0;
      border-radius: 14px;
      padding: 1.75rem 1.25rem;
      text-align: center;
    }
    .dc-avatar-section { display: flex; flex-direction: column; align-items: center; margin-bottom: .75rem; }
    .dc-avatar-placeholder {
      width: 96px; height: 96px; border-radius: 50%;
      background: linear-gradient(135deg, #CCFBF1, #5EEAD4);
      display: flex; align-items: center; justify-content: center;
      font-size: 2rem; font-weight: 700; color: #0F766E; letter-spacing: -0.02em;
    }
    .dc-avatar-img { width: 96px; height: 96px; border-radius: 50%; object-fit: cover; }
    .doc-name  { font-size: 1.0625rem; font-weight: 700; margin: .5rem 0 .1rem; color: #0F172A; }
    .doc-spec  { font-size: .825rem; color: #6B7280; margin: 0 0 .5rem; }
    .fee-chip  {
      display: inline-block; padding: .3rem .9rem; border-radius: 20px;
      background: #F0FDFA; color: #0F766E;
      font-weight: 700; font-size: .875rem; margin: .4rem 0 .75rem;
    }
    .info-list  { list-style: none; padding: 0; margin: 0; text-align: left; }
    .info-item  {
      display: flex; align-items: flex-start; gap: .5rem;
      padding: .45rem 0; border-bottom: 1px solid #E5E7EB;
      font-size: .825rem; color: #111827;
    }
    .info-item:last-child { border-bottom: none; }
    .info-icon  { color: #0F766E; font-size: .95rem; margin-top: .05rem; flex-shrink: 0; }
    .info-label { font-weight: 600; font-size: .7rem; text-transform: uppercase; letter-spacing: .04em; color: #6B7280; display: block; }
    .dc-sub-card {
      background: #fff;
      border: 1.5px solid #E2E8F0;
      border-radius: 14px;
      overflow: hidden; margin-top: 1rem;
    }
    .dc-sub-card-header {
      padding: .75rem 1rem; background: #F9FAFB;
      border-bottom: 1px solid #E5E7EB;
      font-weight: 600; font-size: .825rem; color: #111827;
    }
    .dc-sub-card-body { padding: .875rem 1rem; font-size: .85rem; color: #111827; line-height: 1.6; }
    .schedule-row {
      display: flex; justify-content: space-between; align-items: center;
      padding: .4rem 1rem; font-size: .825rem;
      border-bottom: 1px solid #E5E7EB;
    }
    .schedule-row:last-child { border-bottom: none; }

    /* ── Footer ──────────────────────────────────────────────────────── */
    .dd-footer {
      background: #0F172A;
      border-top: 1px solid #1E293B;
      margin-top: auto;
    }
    .dd-footer-inner {
      padding: 1.25rem 2rem;
      display: flex; align-items: center; gap: 1.5rem; flex-wrap: wrap;
    }
    .footer-brand {
      display: flex; align-items: center; gap: 0.5rem;
      color: #94A3B8; font-size: 0.9rem; font-weight: 600;
    }
    .brand-icon-sm {
      width: 26px; height: 26px; border-radius: 6px;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      display: flex; align-items: center; justify-content: center;
      color: #fff; font-size: 0.75rem;
    }
    .footer-copy { font-size: 0.8125rem; color: #475569; }
    .footer-links { margin-left: auto; display: flex; align-items: center; gap: 1.25rem; }
    .footer-links a { font-size: 0.8125rem; color: #475569; text-decoration: none; }
    .footer-links a:hover { color: #94A3B8; }

    /* ── Responsive ──────────────────────────────────────────────────── */
    @media (max-width: 640px) {
      .dd-nav-inner  { padding: 0 1rem; }
      .dd-nav-links  { display: none; }
      .dd-nav-end    { gap: 0.375rem; }
      .btn-ghost-nav { display: none; }
      .dd-crumb-bar  { padding: 0.625rem 1rem; }
      .dd-main       { padding: 1.25rem 1rem 2rem; }
      .dd-footer-inner { padding: 1rem; justify-content: center; text-align: center; }
      .footer-links  { margin-left: 0; width: 100%; justify-content: center; }
    }

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      :host { background: var(--dc-bg); }
      .dd-nav { background: var(--dc-surface); border-bottom-color: var(--dc-border); }
      .nav-lnk { color: var(--dc-text-muted); &:hover { color: var(--dc-text); background: var(--dc-surface-alt); } }
      .btn-ghost-nav { border-color: var(--dc-border); color: var(--dc-text-secondary); &:hover { background: var(--dc-surface-alt); border-color: var(--dc-primary-light); color: var(--dc-primary-light); } }
      .btn-solid-nav { &:hover { background: #115E59; } }
      .btn-user { background: rgba(20,184,166,0.1); color: var(--dc-primary-light); &:hover { background: rgba(20,184,166,0.2); } }
      .dd-crumb-bar { background: var(--dc-surface); border-bottom-color: var(--dc-border); }
      .crumb-sep { color: var(--dc-border-strong); }
      .crumb-current { color: var(--dc-text); }
      .dc-profile-card { background: var(--dc-surface); border-color: var(--dc-border); }
      .doc-name  { color: var(--dc-text); }
      .doc-spec  { color: var(--dc-text-muted); }
      .fee-chip  { background: rgba(20,184,166,0.12); color: var(--dc-primary-light); }
      .info-item { border-bottom-color: var(--dc-border); color: var(--dc-text); }
      .info-label { color: var(--dc-text-muted); }
      .dc-sub-card { background: var(--dc-surface); border-color: var(--dc-border); }
      .dc-sub-card-header { background: var(--dc-surface-alt); border-bottom-color: var(--dc-border); color: var(--dc-text); }
      .dc-sub-card-body { color: var(--dc-text-secondary); }
      .schedule-row { border-bottom-color: var(--dc-border); }
      .dd-not-found { i { color: var(--dc-text-disabled); } p { color: var(--dc-text-muted); } }
    }
  `],
  template: `
    <div class="dd-page">

      <!-- ── Navbar ──────────────────────────────────────────────────────── -->
      <header class="dd-nav">
        <div class="dd-nav-inner">
          <a class="dd-brand" routerLink="/">
            <div class="dd-brand-icon"><i class="bi bi-heart-pulse-fill"></i></div>
            <span>DoctorConnect</span>
          </a>
          <nav class="dd-nav-links">
            <a routerLink="/" class="nav-lnk">Accueil</a>
            <a routerLink="/doctors" class="nav-lnk">Médecins</a>
          </nav>
          <div class="dd-nav-end">
            @if (auth.isAuthenticated()) {
              <a routerLink="/dashboard" class="btn-user">
                <div class="user-av">{{ auth.currentUser()?.firstName?.charAt(0) ?? '?' }}</div>
                <span>{{ auth.currentUser()?.firstName }}</span>
              </a>
            } @else {
              <a routerLink="/auth/login" class="btn-ghost-nav">Se connecter</a>
              <a routerLink="/auth/register" class="btn-solid-nav">S'inscrire</a>
            }
          </div>
        </div>
      </header>

      <!-- ── Breadcrumb ───────────────────────────────────────────────────── -->
      @if (!loading()) {
        <div class="dd-crumb-bar">
          <div class="dd-crumb-inner">
            <a routerLink="/doctors" class="crumb-back">
              <i class="bi bi-arrow-left"></i> Tous les médecins
            </a>
            @if (doctor()) {
              <i class="bi bi-chevron-right crumb-sep"></i>
              <span class="crumb-current">{{ doctor()!.fullName }}</span>
            }
          </div>
        </div>
      }

      <!-- ── Main ─────────────────────────────────────────────────────────── -->
      <main [class]="loading() ? 'dd-loading' : 'dd-main'">
        @if (loading()) {
          <div class="spinner-border text-primary"></div>
        } @else if (doctor()) {
          <div class="dd-container">
          <div class="row g-4 fade-in-up">

            <!-- ── Profile card ──────────────────────────────────────────────── -->
            <div class="col-lg-4">
              <div class="dc-profile-card">

                <!-- Avatar -->
                <div class="dc-avatar-section">
                  @if (isOwnProfile()) {
                    <dc-avatar-upload
                      [currentUrl]="doctor()!.profilePictureUrl"
                      [altText]="doctor()!.fullName"
                      [showHint]="false"
                      (uploaded)="onAvatarUploaded($event)"
                      (deleted)="onAvatarDeleted()" />
                  } @else if (doctor()!.profilePictureUrl | apiUrl) {
                    <img class="dc-avatar-img" [src]="doctor()!.profilePictureUrl | apiUrl"
                      [alt]="doctor()!.fullName" loading="lazy" />
                  } @else {
                    <div class="dc-avatar-placeholder">
                      {{ doctorInitials() }}
                    </div>
                  }
                </div>

                <!-- Name & specialty -->
                <p class="doc-name">{{ doctor()!.fullName }}</p>
                <p class="doc-spec">{{ doctor()!.speciality }}</p>

                <!-- Badges -->
                <div class="d-flex justify-content-center flex-wrap gap-1 mb-1">
                  @if (doctor()!.isVerified) {
                    <span class="badge" style="background:#0F766E">
                      <i class="bi bi-shield-check me-1"></i>Médecin vérifié
                    </span>
                  }
                  @if (!doctor()!.isAvailable) {
                    <span class="badge bg-secondary">Indisponible</span>
                  }
                </div>

                <!-- Rating -->
                <div class="d-flex justify-content-center mb-1">
                  <dc-rating-stars
                    [rating]="doctor()!.averageRating"
                    [count]="doctor()!.totalReviews"
                    size="md"
                    [showLabel]="true"
                    [showCount]="true" />
                </div>

                <!-- Fee chip -->
                @if (doctor()!.consultationFee) {
                  <div class="fee-chip">
                    {{ doctor()!.consultationFee | number:'1.3-3' }} TND / consultation
                  </div>
                }

                <!-- Info list -->
                <ul class="info-list">
                  @if (doctor()!.consultationDurationMinutes) {
                    <li class="info-item">
                      <i class="bi bi-clock info-icon"></i>
                      <div><span class="info-label">Durée</span>{{ doctor()!.consultationDurationMinutes }} min / séance</div>
                    </li>
                  }
                  @if (doctor()!.yearsOfExperience) {
                    <li class="info-item">
                      <i class="bi bi-award info-icon"></i>
                      <div><span class="info-label">Expérience</span>{{ doctor()!.yearsOfExperience }} ans</div>
                    </li>
                  }
                  @if (doctor()!.city) {
                    <li class="info-item">
                      <i class="bi bi-geo-alt info-icon"></i>
                      <div><span class="info-label">Ville</span>{{ doctor()!.city }}</div>
                    </li>
                  }
                  @if (doctor()!.clinicName) {
                    <li class="info-item">
                      <i class="bi bi-hospital info-icon"></i>
                      <div><span class="info-label">Clinique</span>{{ doctor()!.clinicName }}</div>
                    </li>
                  }
                  @if (doctor()!.address) {
                    <li class="info-item">
                      <i class="bi bi-map info-icon"></i>
                      <div><span class="info-label">Adresse</span>{{ doctor()!.address }}</div>
                    </li>
                  }
                  @if (doctor()!.phoneNumber) {
                    <li class="info-item">
                      <i class="bi bi-telephone info-icon"></i>
                      <div><span class="info-label">Téléphone</span>{{ doctor()!.phoneNumber }}</div>
                    </li>
                  }
                </ul>
              </div>

              <!-- Bio -->
              @if (doctor()!.bio) {
                <div class="dc-sub-card">
                  <div class="dc-sub-card-header">
                    <i class="bi bi-person-lines-fill me-1"></i>Biographie
                  </div>
                  <div class="dc-sub-card-body">{{ doctor()!.bio }}</div>
                </div>
              }

              <!-- Weekly schedule -->
              @if (activeSchedule().length) {
                <div class="dc-sub-card">
                  <div class="dc-sub-card-header">
                    <i class="bi bi-calendar-week me-1"></i>Horaires
                  </div>
                  @for (h of activeSchedule(); track h.dayOfWeek) {
                    <div class="schedule-row">
                      <span class="fw-medium">{{ dayLabel(h.dayOfWeek) }}</span>
                      <span style="color:#6B7280">{{ h.startTime }} – {{ h.endTime }}</span>
                    </div>
                  }
                </div>
              }

              <!-- Today's available slots -->
              @if (doctor()!.todayAvailableSlots.length) {
                <div class="dc-sub-card">
                  <div class="dc-sub-card-header">
                    <i class="bi bi-calendar-check me-1"></i>Créneaux disponibles aujourd'hui
                  </div>
                  <div class="dc-sub-card-body">
                    <div class="d-flex flex-wrap gap-2">
                      @for (slot of doctor()!.todayAvailableSlots; track slot.startTime) {
                        <span class="badge"
                          [style.background]="slot.isAvailable ? '#0F766E' : '#9ca3af'">
                          {{ slot.startTime }}
                        </span>
                      }
                    </div>
                  </div>
                </div>
              }
            </div>

            <!-- ── Right column ──────────────────────────────────────────────── -->
            <div class="col-lg-8">

          <!-- Patient booking form -->
          @if (!isOwnProfile() && auth.isAuthenticated() && auth.hasRole('Patient')) {
            <div class="card shadow-sm">
              <div class="card-header fw-semibold">
                <i class="bi bi-calendar-plus me-2"></i>Prendre un rendez-vous
              </div>
              <div class="card-body">
                <form [formGroup]="bookingForm" (ngSubmit)="book()">
                  <div class="row g-3">

                    <!-- Virtual toggle -->
                    <div class="col-12">
                      <div class="form-check">
                        <input class="form-check-input" type="checkbox"
                          id="isVirtual" formControlName="isVirtual" />
                        <label class="form-check-label" for="isVirtual">
                          <i class="bi bi-camera-video me-1"></i>Consultation virtuelle
                        </label>
                      </div>
                    </div>

                    <!-- Slot picker via reusable grid -->
                    <div class="col-12">
                      <label class="form-label fw-medium">Date & Heure</label>
                      <dc-availability-grid
                        [doctorId]="id"
                        [daysAhead]="14"
                        (slotSelected)="onGridSlotSelected($event)" />
                      @if (isFieldInvalid(bookingForm, 'scheduledAt')) {
                        <div class="text-danger small mt-1">{{ getFieldMessage(bookingForm, 'scheduledAt') }}</div>
                      }
                    </div>

                    <div class="col-12">
                      <label class="form-label fw-medium" for="reason">
                        Motif <span class="text-muted">(optionnel)</span>
                      </label>
                      <textarea id="reason" class="form-control" formControlName="reason"
                        rows="3" placeholder="Décrivez brièvement votre problème…"
                        maxlength="500"></textarea>
                      <div class="form-text text-end">
                        {{ bookingForm.value.reason?.length ?? 0 }}/500
                      </div>
                    </div>
                    <div class="col-12">
                      <div class="form-check">
                        <input class="form-check-input" type="checkbox"
                          id="isFirstVisit" formControlName="isFirstVisit" />
                        <label class="form-check-label" for="isFirstVisit">
                          Première consultation avec ce médecin
                        </label>
                      </div>
                    </div>
                  </div>

                  @if (bookingError()) {
                    <div class="alert alert-danger py-2 small mt-3">{{ bookingError() }}</div>
                  }
                  <button type="submit" class="btn btn-primary mt-3" [disabled]="booking()">
                    @if (booking()) { <span class="spinner-border spinner-border-sm me-2"></span> }
                    <i class="bi bi-calendar-check me-1"></i>Confirmer le rendez-vous
                  </button>
                </form>
              </div>
            </div>
          } @else if (!auth.isAuthenticated() && !isOwnProfile()) {
            <div class="card text-center py-5 shadow-sm">
              <div class="card-body">
                <i class="bi bi-lock display-4 text-muted"></i>
                <p class="mt-3">Connectez-vous pour prendre un rendez-vous.</p>
                <a class="btn btn-primary" routerLink="/auth/login"
                  [queryParams]="{ returnUrl: '/doctors/' + doctor()!.id }">
                  Se connecter
                </a>
              </div>
            </div>
          }

          <!-- ── Reviews ──────────────────────────────────────────────────── -->
          @if (!isOwnProfile()) {
            <div class="card shadow-sm mt-3">
              <div class="card-header d-flex align-items-center justify-content-between">
                <span class="fw-semibold">
                  <i class="bi bi-star me-1"></i>Avis patients
                </span>
                @if (auth.isAuthenticated() && auth.hasRole('Patient') && canWriteReview()) {
                  <button class="btn btn-sm btn-outline-warning"
                    [disabled]="loadingReviewForm()"
                    (click)="openReviewForm()">
                    @if (loadingReviewForm()) {
                      <span class="spinner-border spinner-border-sm me-1"></span>
                    } @else {
                      <i class="bi bi-pencil-star me-1"></i>
                    }
                    Donner mon avis
                  </button>
                }
              </div>
              <div class="card-body">
                <dc-review-list [doctorId]="id" [pageSize]="5" [reloadKey]="reviewListKey()" />
              </div>
            </div>
          }

          <!-- ── Doctor management panel (own profile only) ──────────────── -->
          @if (isOwnProfile()) {
            <div class="card shadow-sm">
              <div class="card-header">
                <ul class="nav nav-tabs card-header-tabs" role="tablist">
                  @for (tab of tabs; track tab.id) {
                    <li class="nav-item" role="presentation">
                      <button class="nav-link"
                        [class.active]="activeTab() === tab.id"
                        (click)="setTab(tab.id)"
                        type="button">
                        <i [class]="tab.icon + ' me-1'"></i>{{ tab.label }}
                        @if (tab.id === 'reviews' && pendingTotal() > 0) {
                          <span class="badge bg-warning text-dark ms-1">{{ pendingTotal() }}</span>
                        }
                      </button>
                    </li>
                  }
                </ul>
              </div>

              <!-- Tab: Edit Profile -->
              @if (activeTab() === 'edit') {
                <div class="card-body">
                  @if (saving()) {
                    <div class="text-center py-3">
                      <div class="spinner-border spinner-border-sm text-primary"></div>
                    </div>
                  } @else {
                    <form [formGroup]="profileForm" (ngSubmit)="saveProfile()">
                      <div class="row g-3">

                        <div class="col-12">
                          <div class="form-check form-switch">
                            <input class="form-check-input" type="checkbox"
                              id="isAvailable" formControlName="isAvailable" />
                            <label class="form-check-label fw-medium" for="isAvailable">
                              Disponible pour les consultations
                            </label>
                          </div>
                        </div>

                        <div class="col-sm-6">
                          <label class="form-label fw-medium" for="clinicName">Nom de la clinique</label>
                          <input id="clinicName" type="text" class="form-control"
                            [class.is-invalid]="isFieldInvalid(profileForm, 'clinicName')"
                            formControlName="clinicName" placeholder="Clinique Carthage" />
                          @if (isFieldInvalid(profileForm, 'clinicName')) {
                            <div class="invalid-feedback">{{ getFieldMessage(profileForm, 'clinicName') }}</div>
                          }
                        </div>

                        <div class="col-sm-6">
                          <label class="form-label fw-medium" for="city">Ville</label>
                          <input id="city" type="text" class="form-control"
                            [class.is-invalid]="isFieldInvalid(profileForm, 'city')"
                            formControlName="city" placeholder="Tunis" />
                          @if (isFieldInvalid(profileForm, 'city')) {
                            <div class="invalid-feedback">{{ getFieldMessage(profileForm, 'city') }}</div>
                          }
                        </div>

                        <div class="col-12">
                          <label class="form-label fw-medium" for="clinicAddress">Adresse</label>
                          <input id="clinicAddress" type="text" class="form-control"
                            [class.is-invalid]="isFieldInvalid(profileForm, 'clinicAddress')"
                            formControlName="clinicAddress"
                            placeholder="Avenue Habib Bourguiba, Tunis 1001" />
                          @if (isFieldInvalid(profileForm, 'clinicAddress')) {
                            <div class="invalid-feedback">{{ getFieldMessage(profileForm, 'clinicAddress') }}</div>
                          }
                        </div>

                        <div class="col-sm-4">
                          <label class="form-label fw-medium" for="consultationFee">
                            Tarif (TND)
                          </label>
                          <input id="consultationFee" type="number" class="form-control"
                            [class.is-invalid]="isFieldInvalid(profileForm, 'consultationFee')"
                            formControlName="consultationFee" min="0.01" max="10000"
                            step="0.001" placeholder="50.000" />
                          @if (isFieldInvalid(profileForm, 'consultationFee')) {
                            <div class="invalid-feedback">{{ getFieldMessage(profileForm, 'consultationFee') }}</div>
                          }
                        </div>

                        <div class="col-sm-4">
                          <label class="form-label fw-medium" for="consultationDuration">
                            Durée (min)
                          </label>
                          <select id="consultationDuration" class="form-select"
                            formControlName="consultationDurationMinutes">
                            <option [value]="15">15 min</option>
                            <option [value]="30">30 min</option>
                            <option [value]="45">45 min</option>
                            <option [value]="60">60 min</option>
                          </select>
                        </div>

                        <div class="col-sm-4">
                          <label class="form-label fw-medium" for="yearsOfExperience">
                            Années d'expérience
                          </label>
                          <input id="yearsOfExperience" type="number" class="form-control"
                            [class.is-invalid]="isFieldInvalid(profileForm, 'yearsOfExperience')"
                            formControlName="yearsOfExperience" min="0" max="60" />
                          @if (isFieldInvalid(profileForm, 'yearsOfExperience')) {
                            <div class="invalid-feedback">{{ getFieldMessage(profileForm, 'yearsOfExperience') }}</div>
                          }
                        </div>

                        <div class="col-12">
                          <label class="form-label fw-medium" for="bio">Biographie</label>
                          <textarea id="bio" class="form-control"
                            [class.is-invalid]="isFieldInvalid(profileForm, 'bio')"
                            formControlName="bio" rows="4"
                            placeholder="Présentez votre parcours et votre expertise…"
                            maxlength="2000"></textarea>
                          <div class="form-text text-end">
                            {{ profileForm.value.bio?.length ?? 0 }}/2000
                          </div>
                          @if (isFieldInvalid(profileForm, 'bio')) {
                            <div class="invalid-feedback">{{ getFieldMessage(profileForm, 'bio') }}</div>
                          }
                        </div>

                        <div class="col-sm-6">
                          <label class="form-label fw-medium" for="latitude">
                            Latitude <span class="text-muted">(optionnel)</span>
                          </label>
                          <input id="latitude" type="number" class="form-control"
                            formControlName="latitude" step="0.000001"
                            placeholder="36.8188" />
                        </div>
                        <div class="col-sm-6">
                          <label class="form-label fw-medium" for="longitude">
                            Longitude <span class="text-muted">(optionnel)</span>
                          </label>
                          <input id="longitude" type="number" class="form-control"
                            formControlName="longitude" step="0.000001"
                            placeholder="10.1658" />
                        </div>

                      </div>

                      @if (profileError()) {
                        <div class="alert alert-danger py-2 small mt-3">{{ profileError() }}</div>
                      }

                      <div class="mt-3">
                        <button type="submit" class="btn btn-primary me-2"
                          [disabled]="saving() || profileForm.invalid || profileForm.pristine">
                          @if (saving()) { <span class="spinner-border spinner-border-sm me-1"></span> }
                          <i class="bi bi-floppy me-1"></i>Enregistrer
                        </button>
                        <button type="button" class="btn btn-outline-secondary"
                          (click)="resetProfileForm()">
                          Annuler
                        </button>
                      </div>
                    </form>
                  }
                </div>
              }

              <!-- Tab: Statistics -->
              @if (activeTab() === 'stats') {
                <div class="card-body">
                  @if (loadingStats()) {
                    <div class="text-center py-3">
                      <div class="spinner-border spinner-border-sm text-primary"></div>
                    </div>
                  } @else if (stats()) {
                    <div class="row g-3">
                      <div class="col-6 col-md-3">
                        <div class="card bg-primary bg-opacity-10 border-0 text-center p-3">
                          <div class="fs-3 fw-bold text-primary">{{ stats()!.totalAppointments }}</div>
                          <div class="small text-muted">Total RDV</div>
                        </div>
                      </div>
                      <div class="col-6 col-md-3">
                        <div class="card bg-success bg-opacity-10 border-0 text-center p-3">
                          <div class="fs-3 fw-bold text-success">{{ stats()!.completedAppointments }}</div>
                          <div class="small text-muted">Terminés</div>
                        </div>
                      </div>
                      <div class="col-6 col-md-3">
                        <div class="card bg-warning bg-opacity-10 border-0 text-center p-3">
                          <div class="fs-3 fw-bold text-warning">{{ stats()!.upcomingAppointments }}</div>
                          <div class="small text-muted">À venir</div>
                        </div>
                      </div>
                      <div class="col-6 col-md-3">
                        <div class="card bg-danger bg-opacity-10 border-0 text-center p-3">
                          <div class="fs-3 fw-bold text-danger">{{ stats()!.cancelledAppointments }}</div>
                          <div class="small text-muted">Annulés</div>
                        </div>
                      </div>
                      <div class="col-sm-6">
                        <div class="card border-0 bg-light text-center p-3">
                          <div class="fs-4 fw-bold">
                            {{ stats()!.totalRevenue | number:'1.3-3' }} TND
                          </div>
                          <div class="small text-muted">Revenus totaux</div>
                        </div>
                      </div>
                      <div class="col-sm-6">
                        <div class="card border-0 bg-light text-center p-3">
                          <div class="fs-4 fw-bold">
                            <i class="bi bi-star-fill text-warning me-1"></i>
                            {{ stats()!.averageRating | number:'1.1-1' }}
                            <span class="small text-muted fs-6">/ 5</span>
                          </div>
                          <div class="small text-muted">
                            Note moyenne ({{ stats()!.totalReviews }} avis)
                          </div>
                        </div>
                      </div>
                    </div>
                  }
                </div>
              }

              <!-- Tab: Schedule -->
              @if (activeTab() === 'schedule') {
                <div class="card-body">
                  @if (loadingSchedule()) {
                    <div class="text-center py-3">
                      <div class="spinner-border spinner-border-sm text-primary"></div>
                    </div>
                  } @else {

                    <!-- Add slot form -->
                    <h6 class="fw-semibold mb-3">
                      <i class="bi bi-plus-circle me-1"></i>Ajouter un créneau
                    </h6>
                    <form [formGroup]="slotForm" (ngSubmit)="submitSlot()" class="mb-4">
                      <div class="row g-2 align-items-end">
                        <div class="col-sm-3">
                          <label class="form-label small fw-medium">Jour</label>
                          <select class="form-select form-select-sm" formControlName="dayOfWeek">
                            @for (day of DAY_NAMES; track $index) {
                              <option [value]="$index">{{ day }}</option>
                            }
                          </select>
                        </div>
                        <div class="col-sm-3">
                          <label class="form-label small fw-medium">Début</label>
                          <input type="time" class="form-control form-control-sm"
                            [class.is-invalid]="isSlotInvalid('startTime')"
                            formControlName="startTime" />
                          @if (isSlotInvalid('startTime')) {
                            <div class="invalid-feedback">Requis</div>
                          }
                        </div>
                        <div class="col-sm-3">
                          <label class="form-label small fw-medium">Fin</label>
                          <input type="time" class="form-control form-control-sm"
                            [class.is-invalid]="isSlotInvalid('endTime')"
                            formControlName="endTime" />
                          @if (isSlotInvalid('endTime')) {
                            <div class="invalid-feedback">Requis</div>
                          }
                        </div>
                        <div class="col-sm-3 d-flex gap-2">
                          <button type="submit" class="btn btn-primary btn-sm flex-grow-1"
                            [disabled]="savingSlot()">
                            @if (savingSlot()) {
                              <span class="spinner-border spinner-border-sm"></span>
                            } @else if (editingSlotId()) {
                              <i class="bi bi-floppy me-1"></i>Modifier
                            } @else {
                              <i class="bi bi-plus-lg me-1"></i>Ajouter
                            }
                          </button>
                          @if (editingSlotId()) {
                            <button type="button" class="btn btn-outline-secondary btn-sm"
                              (click)="cancelEditSlot()">
                              <i class="bi bi-x-lg"></i>
                            </button>
                          }
                        </div>
                      </div>
                      @if (slotError()) {
                        <div class="alert alert-danger py-2 small mt-2">{{ slotError() }}</div>
                      }
                    </form>

                    <!-- Slots by day -->
                    @if (!schedule()?.slots?.length) {
                      <p class="text-muted small">Aucun créneau défini. Ajoutez votre premier horaire ci-dessus.</p>
                    } @else {
                      @for (day of scheduledDays(); track day.dow) {
                        <div class="mb-3">
                          <div class="small fw-semibold text-muted text-uppercase mb-1 ps-1">
                            {{ DAY_NAMES[day.dow] }}
                          </div>
                          <ul class="list-group list-group-flush border rounded">
                            @for (slot of day.slots; track slot.id) {
                              <li class="list-group-item d-flex justify-content-between align-items-center py-2 px-3"
                                [class.text-muted]="!slot.isActive"
                                [class.bg-light]="!slot.isActive">
                                <span class="small">
                                  <i class="bi bi-clock me-1 text-primary" [class.text-muted]="!slot.isActive"></i>
                                  {{ slot.startTime }} – {{ slot.endTime }}
                                  @if (!slot.isActive) {
                                    <span class="badge bg-secondary ms-2 fw-normal">inactif</span>
                                  }
                                </span>
                                <div class="d-flex gap-1">
                                  <button class="btn btn-outline-secondary btn-sm py-0 px-2"
                                    title="Modifier"
                                    (click)="startEditSlot(slot)">
                                    <i class="bi bi-pencil small"></i>
                                  </button>
                                  <button class="btn btn-sm py-0 px-2"
                                    [class.btn-outline-warning]="slot.isActive"
                                    [class.btn-outline-success]="!slot.isActive"
                                    [title]="slot.isActive ? 'Désactiver' : 'Activer'"
                                    [disabled]="togglingSlotId() === slot.id"
                                    (click)="toggleSlot(slot.id)">
                                    @if (togglingSlotId() === slot.id) {
                                      <span class="spinner-border spinner-border-sm" style="width:0.75rem;height:0.75rem"></span>
                                    } @else if (slot.isActive) {
                                      <i class="bi bi-pause-circle small"></i>
                                    } @else {
                                      <i class="bi bi-play-circle small"></i>
                                    }
                                  </button>
                                  <button class="btn btn-outline-danger btn-sm py-0 px-2"
                                    title="Supprimer"
                                    [disabled]="deletingSlotId() === slot.id"
                                    (click)="deleteSlot(slot.id)">
                                    @if (deletingSlotId() === slot.id) {
                                      <span class="spinner-border spinner-border-sm" style="width:0.75rem;height:0.75rem"></span>
                                    } @else {
                                      <i class="bi bi-trash3 small"></i>
                                    }
                                  </button>
                                </div>
                              </li>
                            }
                          </ul>
                        </div>
                      }
                    }
                  }
                </div>
              }

              <!-- Tab: Reviews moderation -->
              @if (activeTab() === 'reviews') {
                <div class="card-body">
                  <div class="d-flex align-items-center mb-3 gap-2">
                    <h6 class="fw-semibold mb-0">
                      <i class="bi bi-hourglass-split me-1 text-warning"></i>Avis en attente de validation
                    </h6>
                    @if (pendingTotal() > 0) {
                      <span class="badge bg-warning text-dark">{{ pendingTotal() }}</span>
                    }
                    <button class="btn btn-outline-secondary btn-sm ms-auto"
                      (click)="_loadPendingReviews()">
                      <i class="bi bi-arrow-clockwise"></i>
                    </button>
                  </div>

                  @if (loadingPending()) {
                    <div class="text-center py-4">
                      <div class="spinner-border spinner-border-sm text-primary"></div>
                    </div>
                  } @else if (pendingReviews().length === 0) {
                    <div class="text-center py-4 text-muted">
                      <i class="bi bi-check-circle display-5 text-success"></i>
                      <p class="mt-2 small">Aucun avis en attente.</p>
                    </div>
                  } @else {
                    @for (r of pendingReviews(); track r.id) {
                      <div class="card mb-2 border-warning border-opacity-50">
                        <div class="card-body py-2 px-3">
                          <div class="d-flex align-items-start gap-3">
                            <div class="flex-grow-1">
                              <div class="d-flex align-items-center gap-2 mb-1">
                                <dc-rating-stars [rating]="r.rating" size="sm" />
                                <span class="small fw-medium">{{ r.patientName }}</span>
                                <span class="text-muted small ms-auto">
                                  {{ r.createdAt | date:'dd/MM/yyyy' }}
                                </span>
                              </div>
                              @if (r.comment) {
                                <p class="mb-0 small">{{ r.comment }}</p>
                              } @else {
                                <p class="mb-0 small text-muted fst-italic">Sans commentaire</p>
                              }
                            </div>
                            <div class="d-flex flex-column gap-1 flex-shrink-0">
                              <button class="btn btn-success btn-sm"
                                title="Publier"
                                [disabled]="moderatingId() === r.id"
                                (click)="doctorModerate(r, true)">
                                @if (moderatingId() === r.id) {
                                  <span class="spinner-border spinner-border-sm"></span>
                                } @else {
                                  <i class="bi bi-check-lg"></i>
                                }
                              </button>
                              <button class="btn btn-danger btn-sm"
                                title="Supprimer"
                                [disabled]="moderatingId() === r.id"
                                (click)="doctorModerate(r, false)">
                                <i class="bi bi-trash3"></i>
                              </button>
                            </div>
                          </div>
                        </div>
                      </div>
                    }

                    @if (pendingTotalPages() > 1) {
                      <div class="d-flex justify-content-center gap-2 mt-3">
                        <button class="btn btn-sm btn-outline-secondary"
                          [disabled]="pendingPage() === 1"
                          (click)="changePendingPage(pendingPage() - 1)">
                          <i class="bi bi-chevron-left"></i>
                        </button>
                        <span class="small align-self-center">
                          {{ pendingPage() }} / {{ pendingTotalPages() }}
                        </span>
                        <button class="btn btn-sm btn-outline-secondary"
                          [disabled]="pendingPage() === pendingTotalPages()"
                          (click)="changePendingPage(pendingPage() + 1)">
                          <i class="bi bi-chevron-right"></i>
                        </button>
                      </div>
                    }
                  }
                </div>
              }

              <!-- Tab: Blocked Times -->
              @if (activeTab() === 'blocked') {
                <div class="card-body">

                  <!-- Add blocked time form -->
                  <h6 class="fw-semibold mb-3">
                    <i class="bi bi-calendar-x me-1"></i>Bloquer une période
                  </h6>
                  <form [formGroup]="blockedForm" (ngSubmit)="addBlockedTime()" class="mb-4">
                    <div class="row g-3">
                      <div class="col-sm-5">
                        <label class="form-label small fw-medium" for="startUtc">Début</label>
                        <input id="startUtc" type="datetime-local" class="form-control"
                          [class.is-invalid]="isFieldInvalid(blockedForm, 'startUtc')"
                          formControlName="startUtc" />
                        @if (isFieldInvalid(blockedForm, 'startUtc')) {
                          <div class="invalid-feedback">{{ getFieldMessage(blockedForm, 'startUtc') }}</div>
                        }
                      </div>
                      <div class="col-sm-5">
                        <label class="form-label small fw-medium" for="endUtc">Fin</label>
                        <input id="endUtc" type="datetime-local" class="form-control"
                          [class.is-invalid]="isFieldInvalid(blockedForm, 'endUtc')"
                          formControlName="endUtc" />
                        @if (isFieldInvalid(blockedForm, 'endUtc')) {
                          <div class="invalid-feedback">{{ getFieldMessage(blockedForm, 'endUtc') }}</div>
                        }
                      </div>
                      <div class="col-sm-2 d-flex align-items-end">
                        <button type="submit" class="btn btn-danger w-100"
                          [disabled]="addingBlock() || blockedForm.invalid">
                          @if (addingBlock()) {
                            <span class="spinner-border spinner-border-sm"></span>
                          } @else {
                            <i class="bi bi-plus-lg"></i>
                          }
                        </button>
                      </div>
                      <div class="col-12">
                        <input type="text" class="form-control" formControlName="reason"
                          placeholder="Motif (optionnel) — Congé annuel, Congrès médical…"
                          maxlength="500" />
                      </div>
                    </div>
                    @if (blockError()) {
                      <div class="alert alert-danger py-2 small mt-2">{{ blockError() }}</div>
                    }
                  </form>

                  <!-- Blocked times list -->
                  <h6 class="fw-semibold mb-3">Périodes bloquées</h6>
                  @if (loadingBlocked()) {
                    <div class="text-center py-2">
                      <div class="spinner-border spinner-border-sm text-primary"></div>
                    </div>
                  } @else if (!blockedTimes().length) {
                    <p class="text-muted small">Aucune période bloquée.</p>
                  } @else {
                    <ul class="list-group list-group-flush">
                      @for (bt of blockedTimes(); track bt.id) {
                        <li class="list-group-item d-flex justify-content-between align-items-start py-2">
                          <div>
                            <div class="small fw-medium">
                              <i class="bi bi-calendar-x text-danger me-1"></i>
                              {{ bt.startUtc | date:'dd/MM/yyyy HH:mm' : 'UTC' }}
                              &rarr;
                              {{ bt.endUtc | date:'dd/MM/yyyy HH:mm' : 'UTC' }}
                            </div>
                            @if (bt.reason) {
                              <div class="small text-muted">{{ bt.reason }}</div>
                            }
                          </div>
                          <button class="btn btn-outline-danger btn-sm ms-2"
                            (click)="deleteBlockedTime(bt.id)"
                            [disabled]="deletingBlockId() === bt.id">
                            @if (deletingBlockId() === bt.id) {
                              <span class="spinner-border spinner-border-sm"></span>
                            } @else {
                              <i class="bi bi-trash3"></i>
                            }
                          </button>
                        </li>
                      }
                    </ul>
                  }
                </div>
              }
            </div>
          }
            </div>
          </div>
          </div>
        } @else {
          <div class="dd-not-found">
            <i class="bi bi-exclamation-circle"></i>
            <p>Médecin introuvable.</p>
            <a class="btn btn-outline-primary" routerLink="/doctors">Retour à la liste</a>
          </div>
        }
      </main>

      <!-- ── Footer ──────────────────────────────────────────────────────── -->
      <footer class="dd-footer">
        <div class="dd-footer-inner">
          <div class="footer-brand">
            <div class="brand-icon-sm"><i class="bi bi-heart-pulse-fill"></i></div>
            <span>DoctorConnect</span>
          </div>
          <span class="footer-copy">© 2026 DoctorConnect. Tous droits réservés.</span>
          <div class="footer-links">
            <a routerLink="/doctors">Médecins</a>
            <a routerLink="/auth/register">S'inscrire</a>
            <a routerLink="/">Accueil</a>
          </div>
        </div>
      </footer>

    </div>

    @if (showReviewForm() && reviewAppointmentId()) {
      <dc-review-form
        [appointmentId]="reviewAppointmentId()!"
        (closed)="showReviewForm.set(false)"
        (submitted)="onReviewSubmitted()" />
    }
  `,
})
export class DoctorDetailComponent implements OnInit {
  @Input() id!: string;

  private readonly _doctorService      = inject(DoctorService);
  private readonly _appointmentService = inject(AppointmentService);
  private readonly _reviewService      = inject(ReviewService);
  private readonly _notifications      = inject(NotificationService);
  private readonly _router             = inject(Router);
  private readonly _fb                 = inject(FormBuilder);
  readonly auth                        = inject(AuthService);

  // ── State ─────────────────────────────────────────────────────────────────

  readonly loading          = signal(false);
  readonly booking          = signal(false);
  readonly saving           = signal(false);
  readonly loadingStats     = signal(false);
  readonly loadingBlocked   = signal(false);
  readonly addingBlock      = signal(false);
  readonly deletingBlockId  = signal<string | null>(null);
  readonly loadingSchedule  = signal(false);
  readonly savingSlot       = signal(false);
  readonly deletingSlotId   = signal<string | null>(null);
  readonly togglingSlotId   = signal<string | null>(null);
  readonly editingSlotId    = signal<string | null>(null);
  readonly loadingSlots     = signal(false);
  readonly selectedDate     = signal<string>('');
  readonly availableSlots   = signal<import('../../../core/models/doctor.model').TimeSlot[]>([]);
  readonly today            = new Date().toISOString().split('T')[0];

  readonly doctor       = signal<DoctorDetail | null>(null);
  readonly stats        = signal<DoctorStatistics | null>(null);
  readonly blockedTimes = signal<BlockedTime[]>([]);
  readonly schedule     = signal<Schedule | null>(null);

  readonly bookingError = signal<string | null>(null);
  readonly profileError = signal<string | null>(null);
  readonly blockError   = signal<string | null>(null);
  readonly slotError    = signal<string | null>(null);

  readonly activeTab            = signal<'edit' | 'stats' | 'blocked' | 'schedule' | 'reviews'>('edit');
  readonly showReviewForm       = signal(false);
  readonly reviewAppointmentId  = signal<string | null>(null);
  readonly loadingReviewForm    = signal(false);
  readonly reviewListKey        = signal(0);

  // ── Doctor review moderation ───────────────────────────────────────────────
  readonly pendingReviews       = signal<ReviewDto[]>([]);
  readonly pendingTotal         = signal(0);
  readonly pendingPage          = signal(1);
  readonly pendingTotalPages    = signal(0);
  readonly loadingPending       = signal(false);
  readonly moderatingId         = signal<string | null>(null);
  readonly activeRejectId       = signal<string | null>(null);

  // ── Derived ───────────────────────────────────────────────────────────────

  /**
   * True when the authenticated doctor is viewing their own profile.
   * Compares JWT sub (user account ID) against DoctorDetail.userId.
   */
  readonly isOwnProfile = computed(() => {
    const user = this.auth.currentUser();
    const doc  = this.doctor();
    return (
      user !== null &&
      doc  !== null &&
      this.auth.hasRole('Doctor') &&
      user.id === doc.userId
    );
  });

  readonly activeSchedule = computed(() =>
    (this.doctor()?.workingHours ?? []).filter((h) => h.isActive),
  );

  readonly doctorInitials = computed(() => {
    const name = this.doctor()?.fullName ?? '';
    return name.split(' ').slice(0, 2).map(w => w[0] ?? '').join('').toUpperCase();
  });

  /** Slots grouped by day-of-week, sorted by startTime within each day. */
  readonly scheduledDays = computed(() => {
    const slots = this.schedule()?.slots ?? [];
    const map = new Map<number, DoctorAvailability[]>();
    for (const s of slots) {
      const arr = map.get(s.dayOfWeek) ?? [];
      arr.push(s);
      map.set(s.dayOfWeek, arr);
    }
    return Array.from(map.entries())
      .sort(([a], [b]) => a - b)
      .map(([dow, daySlots]) => ({
        dow,
        slots: [...daySlots].sort((a, b) => a.startTime.localeCompare(b.startTime)),
      }));
  });

  // ── Tabs ──────────────────────────────────────────────────────────────────

  readonly tabs: { id: 'edit' | 'stats' | 'blocked' | 'schedule' | 'reviews'; label: string; icon: string }[] = [
    { id: 'edit',     label: 'Mon profil',        icon: 'bi bi-pencil' },
    { id: 'stats',    label: 'Statistiques',      icon: 'bi bi-bar-chart' },
    { id: 'schedule', label: 'Horaires',           icon: 'bi bi-calendar-week' },
    { id: 'blocked',  label: 'Périodes bloquées', icon: 'bi bi-calendar-x' },
    { id: 'reviews',  label: 'Avis',              icon: 'bi bi-star' },
  ];

  // ── Forms ─────────────────────────────────────────────────────────────────

  readonly bookingForm = this._fb.group({
    scheduledAt:  ['', [Validators.required, DcValidators.futureDate(30)]],
    reason:       ['', Validators.maxLength(500)],
    isFirstVisit: [false],
    isVirtual:    [false],
  });

  readonly profileForm = this._fb.group({
    bio:                        ['', Validators.maxLength(2000)],
    clinicName:                 ['', Validators.maxLength(200)],
    clinicAddress:              ['', Validators.maxLength(500)],
    city:                       ['', Validators.maxLength(100)],
    consultationFee:            [null as number | null, [Validators.min(0.01), Validators.max(10000)]],
    consultationDurationMinutes:[30 as number, Validators.required],
    isAvailable:                [true],
    yearsOfExperience:          [null as number | null, [Validators.min(0), Validators.max(60)]],
    latitude:                   [null as number | null, [Validators.min(-90), Validators.max(90)]],
    longitude:                  [null as number | null, [Validators.min(-180), Validators.max(180)]],
  });

  readonly blockedForm = this._fb.group({
    startUtc: ['', Validators.required],
    endUtc:   ['', Validators.required],
    reason:   ['', Validators.maxLength(500)],
  });

  readonly slotForm = this._fb.group({
    dayOfWeek: [0 as number, Validators.required],
    startTime: ['08:00', Validators.required],
    endTime:   ['17:00', Validators.required],
  });

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  ngOnInit(): void {
    this._loadDoctor();
  }

  // ── Tab switching ─────────────────────────────────────────────────────────

  setTab(tab: 'edit' | 'stats' | 'blocked' | 'schedule' | 'reviews'): void {
    this.activeTab.set(tab);
    if (tab === 'stats'    && !this.stats())               this._loadStats();
    if (tab === 'blocked'  && !this.blockedTimes().length) this._loadBlockedTimes();
    if (tab === 'schedule' && !this.schedule())            this._loadSchedule();
    if (tab === 'reviews')                                 this._loadPendingReviews();
  }

  // ── Slot picker (patient booking) ────────────────────────────────────────

  onGridSlotSelected(event: { date: string; slot: import('../../../core/models/doctor.model').TimeSlot }): void {
    this.bookingForm.patchValue({ scheduledAt: `${event.date}T${event.slot.startTime}` });
  }

  // ── Patient booking ───────────────────────────────────────────────────────

  book(): void {
    if (this.bookingForm.invalid) { this.bookingForm.markAllAsTouched(); return; }

    this.booking.set(true);
    this.bookingError.set(null);

    const v = this.bookingForm.value;
    this._appointmentService
      .create({
        doctorId:     this.id,
        scheduledAt:  new Date(v.scheduledAt!).toISOString(),
        reason:       v.reason || null,
        isFirstVisit: v.isFirstVisit ?? false,
        isVirtual:    v.isVirtual ?? false,
      })
      .subscribe({
        next: (apt) => {
          this.booking.set(false);
          this._notifications.success('Rendez-vous pris avec succès !');
          this._router.navigate(['/appointments', apt.id]);
        },
        error: (err) => {
          this.booking.set(false);
          this.bookingError.set(err.error?.message ?? 'Impossible de prendre ce rendez-vous.');
        },
      });
  }

  // ── Profile update ────────────────────────────────────────────────────────

  saveProfile(): void {
    if (this.profileForm.invalid || this.profileForm.pristine) return;

    this.saving.set(true);
    this.profileError.set(null);

    const v = this.profileForm.value;
    this._doctorService
      .updateProfile(this.id, {
        bio:                        v.bio        || null,
        clinicName:                 v.clinicName || null,
        clinicAddress:              v.clinicAddress || null,
        city:                       v.city       || null,
        consultationFee:            v.consultationFee ?? null,
        consultationDurationMinutes: v.consultationDurationMinutes ?? null,
        isAvailable:                v.isAvailable ?? null,
        yearsOfExperience:          v.yearsOfExperience ?? null,
        latitude:                   v.latitude  ?? null,
        longitude:                  v.longitude ?? null,
      })
      .subscribe({
        next: (updated) => {
          this.doctor.set(updated);
          this.saving.set(false);
          this.profileForm.markAsPristine();
          this._notifications.success('Profil mis à jour avec succès.');
        },
        error: (err) => {
          this.saving.set(false);
          this.profileError.set(err.error?.message ?? 'Impossible de sauvegarder le profil.');
        },
      });
  }

  resetProfileForm(): void {
    const d = this.doctor();
    if (!d) return;
    this.profileForm.reset({
      bio:                        d.bio ?? '',
      clinicName:                 d.clinicName ?? '',
      clinicAddress:              d.address ?? '',
      city:                       d.city ?? '',
      consultationFee:            d.consultationFee,
      consultationDurationMinutes: d.consultationDurationMinutes,
      isAvailable:                d.isAvailable,
      yearsOfExperience:          d.yearsOfExperience || null,
      latitude:                   null,
      longitude:                  null,
    });
  }

  // ── Blocked times ─────────────────────────────────────────────────────────

  addBlockedTime(): void {
    if (this.blockedForm.invalid) { this.blockedForm.markAllAsTouched(); return; }

    const v = this.blockedForm.value;
    const start = new Date(v.startUtc!);
    const end   = new Date(v.endUtc!);

    if (end <= start) {
      this.blockError.set('La date de fin doit être postérieure à la date de début.');
      return;
    }

    this.addingBlock.set(true);
    this.blockError.set(null);

    this._doctorService
      .addBlockedTime(this.id, {
        startUtc: start.toISOString(),
        endUtc:   end.toISOString(),
        reason:   v.reason || null,
      })
      .subscribe({
        next: (bt) => {
          this.blockedTimes.update((list) =>
            [...list, bt].sort((a, b) => a.startUtc.localeCompare(b.startUtc)),
          );
          this.addingBlock.set(false);
          this.blockedForm.reset();
          this._notifications.success('Période bloquée ajoutée.');
        },
        error: (err) => {
          this.addingBlock.set(false);
          this.blockError.set(err.error?.message ?? 'Impossible de bloquer cette période.');
        },
      });
  }

  deleteBlockedTime(blockedTimeId: string): void {
    this.deletingBlockId.set(blockedTimeId);

    this._doctorService.deleteBlockedTime(this.id, blockedTimeId).subscribe({
      next: () => {
        this.blockedTimes.update((list) => list.filter((bt) => bt.id !== blockedTimeId));
        this.deletingBlockId.set(null);
        this._notifications.success('Période bloquée supprimée.');
      },
      error: (err) => {
        this.deletingBlockId.set(null);
        this._notifications.error(err.error?.message ?? 'Impossible de supprimer cette période.');
      },
    });
  }

  // ── Avatar ────────────────────────────────────────────────────────────────

  onAvatarUploaded(newUrl: string): void {
    // Patch the doctor signal so the profile card reflects the new avatar immediately
    const current = this.doctor();
    if (current) this.doctor.set({ ...current, profilePictureUrl: newUrl });
  }

  onAvatarDeleted(): void {
    const current = this.doctor();
    if (current) this.doctor.set({ ...current, profilePictureUrl: null });
  }

  // ── Form helpers ──────────────────────────────────────────────────────────

  isFieldInvalid(form: FormGroup, field: string): boolean {
    const c = form.get(field);
    return !!(c?.invalid && c.touched);
  }

  getFieldMessage(form: FormGroup, field: string): string {
    return DcValidators.getMessage(form.get(field)?.errors ?? null);
  }

  // ── Day label ─────────────────────────────────────────────────────────────

  readonly DAY_NAMES = DAY_NAMES_FULL;

  dayLabel(dow: number): string {
    return DAY_LABELS[dow] ?? String(dow);
  }

  // ── Slot form helpers ─────────────────────────────────────────────────────

  isSlotInvalid(field: string): boolean {
    const c = this.slotForm.get(field);
    return !!(c?.invalid && c.touched);
  }

  startEditSlot(slot: DoctorAvailability): void {
    this.editingSlotId.set(slot.id);
    this.slotError.set(null);
    this.slotForm.setValue({
      dayOfWeek: slot.dayOfWeek,
      startTime: slot.startTime,
      endTime:   slot.endTime,
    });
  }

  cancelEditSlot(): void {
    this.editingSlotId.set(null);
    this.slotError.set(null);
    this.slotForm.reset({ dayOfWeek: 0, startTime: '08:00', endTime: '17:00' });
  }

  submitSlot(): void {
    if (this.slotForm.invalid) { this.slotForm.markAllAsTouched(); return; }

    const v = this.slotForm.value;
    const req: ScheduleSlotRequest = {
      dayOfWeek: v.dayOfWeek!,
      startTime: v.startTime!,
      endTime:   v.endTime!,
    };

    const editId = this.editingSlotId();
    this.savingSlot.set(true);
    this.slotError.set(null);

    const obs = editId
      ? this._doctorService.updateSlot(this.id, editId, req)
      : this._doctorService.addSlot(this.id, req);

    obs.subscribe({
      next: (slot) => {
        this.schedule.update((s) => {
          if (!s) return s;
          const slots = editId
            ? s.slots.map((x) => (x.id === editId ? slot : x))
            : [...s.slots, slot];
          return { ...s, slots };
        });
        this.savingSlot.set(false);
        this.cancelEditSlot();
        this._notifications.success(editId ? 'Créneau modifié.' : 'Créneau ajouté.');
      },
      error: (err) => {
        this.savingSlot.set(false);
        this.slotError.set(err.error?.message ?? 'Impossible de sauvegarder le créneau.');
      },
    });
  }

  toggleSlot(slotId: string): void {
    this.togglingSlotId.set(slotId);
    this._doctorService.toggleSlot(this.id, slotId).subscribe({
      next: (updated) => {
        this.schedule.update((s) =>
          s ? { ...s, slots: s.slots.map((x) => (x.id === slotId ? updated : x)) } : s,
        );
        this.togglingSlotId.set(null);
      },
      error: (err) => {
        this.togglingSlotId.set(null);
        this._notifications.error(err.error?.message ?? 'Impossible de modifier le créneau.');
      },
    });
  }

  deleteSlot(slotId: string): void {
    this.deletingSlotId.set(slotId);
    this._doctorService.deleteSlot(this.id, slotId).subscribe({
      next: () => {
        this.schedule.update((s) =>
          s ? { ...s, slots: s.slots.filter((x) => x.id !== slotId) } : s,
        );
        this.deletingSlotId.set(null);
        this._notifications.success('Créneau supprimé.');
      },
      error: (err) => {
        this.deletingSlotId.set(null);
        this._notifications.error(err.error?.message ?? 'Impossible de supprimer le créneau.');
      },
    });
  }

  canWriteReview(): boolean {
    return this.auth.hasRole('Patient');
  }

  openReviewForm(): void {
    this.loadingReviewForm.set(true);
    this._appointmentService
      .getMyAppointments({ status: 'Completed', pageSize: 50 })
      .subscribe({
        next: ({ result }) => {
          const apt = result.items.find((a) => a.doctor.id === this.id);
          this.loadingReviewForm.set(false);
          if (!apt) {
            this._notifications.error(
              'Vous devez avoir une consultation terminée avec ce médecin pour laisser un avis.',
            );
            return;
          }
          this.reviewAppointmentId.set(apt.id);
          this.showReviewForm.set(true);
        },
        error: () => {
          this.loadingReviewForm.set(false);
          this._notifications.error('Impossible de charger vos rendez-vous.');
        },
      });
  }

  onReviewSubmitted(): void {
    this.showReviewForm.set(false);
    this.reviewAppointmentId.set(null);
    this.reviewListKey.update((k) => k + 1);
  }

  changePendingPage(p: number): void {
    this.pendingPage.set(p);
    this._loadPendingReviews();
  }

  doctorModerate(review: ReviewDto, approve: boolean): void {
    this.moderatingId.set(review.id);
    this._reviewService.doctorModerate(review.id, approve).subscribe({
      next: () => {
        this.moderatingId.set(null);
        this.activeRejectId.set(null);
        this.pendingReviews.update((list) => list.filter((r) => r.id !== review.id));
        this.pendingTotal.update((n) => n - 1);
        this._notifications.success(approve ? 'Avis publié sur votre profil.' : 'Avis supprimé.');
      },
      error: (err) => {
        this.moderatingId.set(null);
        this._notifications.error(err.error?.message ?? 'Impossible de modérer cet avis.');
      },
    });
  }

  // ── Private loaders ───────────────────────────────────────────────────────

  private _loadDoctor(): void {
    this.loading.set(true);
    this._doctorService.getById(this.id).subscribe({
      next: (d) => {
        this.doctor.set(d);
        this.loading.set(false);
        if (this.isOwnProfile()) this._patchProfileForm(d);
      },
      error: () => {
        this.loading.set(false);
        this._notifications.error('Médecin introuvable.');
      },
    });
  }

  private _loadStats(): void {
    this.loadingStats.set(true);
    this._doctorService.getStatistics(this.id).subscribe({
      next:  (s) => { this.stats.set(s);         this.loadingStats.set(false); },
      error: ()  => {                             this.loadingStats.set(false); },
    });
  }

  private _loadBlockedTimes(): void {
    this.loadingBlocked.set(true);
    this._doctorService.getBlockedTimes(this.id).subscribe({
      next:  (list) => { this.blockedTimes.set(list); this.loadingBlocked.set(false); },
      error: ()     => {                               this.loadingBlocked.set(false); },
    });
  }

  private _loadSchedule(): void {
    this.loadingSchedule.set(true);
    this._doctorService.getSchedule(this.id).subscribe({
      next:  (s) => { this.schedule.set(s); this.loadingSchedule.set(false); },
      error: ()  => {                        this.loadingSchedule.set(false); },
    });
  }

  _loadPendingReviews(): void {
    this.loadingPending.set(true);
    this._reviewService
      .getPendingForDoctor({ page: this.pendingPage(), pageSize: 10 })
      .subscribe({
        next: ({ result, meta }) => {
          this.pendingReviews.set(result.items);
          this.pendingTotal.set(meta.totalCount);
          this.pendingTotalPages.set(meta.totalPages);
          this.loadingPending.set(false);
        },
        error: () => this.loadingPending.set(false),
      });
  }

  private _patchProfileForm(d: DoctorDetail): void {
    this.profileForm.patchValue({
      bio:                        d.bio ?? '',
      clinicName:                 d.clinicName ?? '',
      clinicAddress:              d.address ?? '',
      city:                       d.city ?? '',
      consultationFee:            d.consultationFee,
      consultationDurationMinutes: d.consultationDurationMinutes || 30,
      isAvailable:                d.isAvailable,
      yearsOfExperience:          d.yearsOfExperience || null,
    });
    this.profileForm.markAsPristine();
  }
}
