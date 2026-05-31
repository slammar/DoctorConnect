import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  HostListener,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Subject, merge, of, EMPTY, debounceTime, switchMap, catchError } from 'rxjs';
import { DoctorService } from '../../../core/services/doctor.service';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { Doctor, SearchDoctorsQuery, Specialty } from '../../../core/models/doctor.model';
import { ApiUrlPipe } from '../../../shared/pipes/api-url.pipe';
import { RatingStarsComponent } from '../../../shared/components/rating-stars/rating-stars.component';

const CITIES = [
  'Tunis', 'Sfax', 'Sousse', 'Kairouan', 'Bizerte', 'Gabès', 'Ariana',
  'Gafsa', 'Monastir', 'Ben Arous', 'Kasserine', 'Médenine', 'Nabeul',
  'Tataouine', 'Béja', 'Jendouba', 'Mahdia', 'Siliana', 'Le Kef',
  'Sidi Bouzid', 'Tozeur', 'Zaghouan', 'Kébili', 'Manouba',
];

@Component({
  selector: 'dc-doctors-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, RouterModule, FormsModule, ApiUrlPipe, RatingStarsComponent],
  template: `
    <div class="dl-page">

      <!-- ── Navbar ──────────────────────────────────────────────────────────── -->
      <header class="dl-nav">
        <div class="dl-nav-inner">
          <a class="dl-brand" routerLink="/">
            <div class="brand-icon"><i class="bi bi-heart-pulse-fill"></i></div>
            <span>DoctorConnect</span>
          </a>
          <nav class="dl-nav-links" aria-label="Navigation principale">
            <a routerLink="/" class="nav-lnk">Accueil</a>
            <a routerLink="/doctors" class="nav-lnk active" aria-current="page">Médecins</a>
          </nav>
          <div class="dl-nav-end">
            @if (isAuth()) {
              <a routerLink="/dashboard" class="btn-user">
                <div class="user-av">{{ currentUser()?.firstName?.charAt(0) ?? '?' }}</div>
                <span>{{ currentUser()?.firstName }}</span>
              </a>
            } @else {
              <a routerLink="/auth/login" class="btn-ghost-nav">Se connecter</a>
              <a routerLink="/auth/register" class="btn-solid-nav">S'inscrire</a>
            }
          </div>
          <button class="nav-mobile-btn" (click)="mobileMenuOpen.set(!mobileMenuOpen())" aria-label="Menu">
            <i [class]="mobileMenuOpen() ? 'bi bi-x-lg' : 'bi bi-list'"></i>
          </button>
        </div>
        @if (mobileMenuOpen()) {
          <div class="mobile-nav-dropdown">
            <a routerLink="/" class="mob-link" (click)="mobileMenuOpen.set(false)">
              <i class="bi bi-house"></i> Accueil
            </a>
            <a routerLink="/doctors" class="mob-link active" (click)="mobileMenuOpen.set(false)">
              <i class="bi bi-search"></i> Médecins
            </a>
            <div class="mob-divider"></div>
            @if (isAuth()) {
              <a routerLink="/dashboard" class="mob-link" (click)="mobileMenuOpen.set(false)">
                <i class="bi bi-grid"></i> Tableau de bord
              </a>
            } @else {
              <a routerLink="/auth/login" class="mob-link" (click)="mobileMenuOpen.set(false)">
                <i class="bi bi-box-arrow-in-right"></i> Se connecter
              </a>
              <a routerLink="/auth/register" class="mob-cta" (click)="mobileMenuOpen.set(false)">
                <i class="bi bi-calendar-plus"></i> S'inscrire gratuitement
              </a>
            }
          </div>
        }
      </header>

      <!-- ── Search hero ──────────────────────────────────────────────────────── -->
      <section class="search-hero">
        <div class="search-hero-inner">
          <div class="search-hero-text">
            <h1 class="search-hero-title">Trouver votre médecin</h1>
            <p class="search-hero-sub">
              @if (loading()) {
                Recherche en cours…
              } @else if (totalCount() > 0) {
                <strong>{{ totalCount() }}</strong> médecin(s) disponible(s) en Tunisie
              } @else {
                Trouvez le spécialiste qu'il vous faut parmi nos médecins vérifiés
              }
            </p>
          </div>
          <div class="search-bar-row">
            <div class="sf sf-text">
              <i class="bi bi-search sf-icon"></i>
              <input
                type="text"
                [(ngModel)]="searchText"
                (keydown.enter)="triggerSearch()"
                (input)="onInput()"
                placeholder="Médecin, spécialité, clinique…"
                class="sf-input"
                aria-label="Rechercher un médecin"
              />
              @if (searchText) {
                <button class="sf-clear" (click)="searchText = ''; triggerSearch()" aria-label="Effacer">
                  <i class="bi bi-x"></i>
                </button>
              }
            </div>
            <div class="sf sf-sel">
              <i class="bi bi-geo-alt sf-icon"></i>
              <select [(ngModel)]="selectedCity" (ngModelChange)="triggerSearch()" class="sf-select" aria-label="Ville">
                <option value="">Toutes les villes</option>
                @for (c of cities; track c) {
                  <option [value]="c">{{ c }}</option>
                }
              </select>
            </div>
            <div class="sf sf-sel">
              <i class="bi bi-stethoscope sf-icon"></i>
              <select [(ngModel)]="selectedSpecialtyId" (ngModelChange)="triggerSearch()" class="sf-select" aria-label="Spécialité">
                <option value="">Toutes les spécialités</option>
                @for (s of specialties(); track s.id) {
                  <option [value]="s.id">{{ s.nameFr }}</option>
                }
              </select>
            </div>
            <button class="btn-search-hero" (click)="triggerSearch()">
              <i class="bi bi-search"></i>
              <span>Rechercher</span>
            </button>
          </div>
        </div>
      </section>

      <!-- ── Results ──────────────────────────────────────────────────────────── -->
      <main class="results-section">
        <div class="results-inner">

          <!-- Toolbar -->
          <div class="results-toolbar">
            <div class="toolbar-left">
              @if (!loading()) {
                <span class="result-count">
                  <strong>{{ totalCount() }}</strong> médecin(s) trouvé(s)
                </span>
              }
              @for (chip of getActiveFilters(); track chip.key) {
                <span class="filter-chip">
                  <i class="bi bi-x-circle chip-icon" (click)="clearFilter(chip.key)"></i>
                  {{ chip.label }}
                </span>
              }
              @if (getActiveFilters().length > 1) {
                <button class="btn-clear-all" (click)="resetFilters()">Tout effacer</button>
              }
            </div>
            <div class="toolbar-right">
              <label class="virtual-toggle" title="Consultations virtuelles uniquement">
                <input type="checkbox" [(ngModel)]="isVirtual" (ngModelChange)="triggerSearch()" />
                <i class="bi bi-camera-video"></i>
                <span>Virtuel</span>
              </label>
              <select [(ngModel)]="sortBy" (ngModelChange)="triggerSearch()" class="sort-select" aria-label="Trier par">
                <option value="">Pertinence</option>
                <option value="Rating">Mieux notés</option>
                <option value="Fee">Tarif croissant</option>
              </select>
            </div>
          </div>

          <!-- Loading skeletons -->
          @if (loading()) {
            <div class="doctors-grid">
              @for (i of skeletons; track i) {
                <div class="doctor-card skel-card">
                  <div class="skel-header">
                    <div class="skel skel-avatar"></div>
                    <div class="skel-text">
                      <div class="skel skel-name"></div>
                      <div class="skel skel-spec"></div>
                    </div>
                  </div>
                  <div class="skel skel-rating"></div>
                  <div class="skel skel-meta"></div>
                  <div class="skel skel-btn"></div>
                </div>
              }
            </div>

          <!-- Empty state -->
          } @else if (!doctors().length) {
            <div class="empty-state">
              <div class="empty-icon"><i class="bi bi-search"></i></div>
              <h3>Aucun médecin trouvé</h3>
              <p>Essayez de modifier vos critères ou de réinitialiser les filtres.</p>
              <button class="btn-reset" (click)="resetFilters()">
                <i class="bi bi-arrow-counterclockwise"></i>
                Réinitialiser les filtres
              </button>
            </div>

          <!-- Results grid -->
          } @else {
            <div class="doctors-grid">
              @for (doc of doctors(); track doc.id) {
                <article class="doctor-card" [class.card-verified]="doc.isVerified">
                  <div class="card-head">
                    <div class="avatar-wrap">
                      @if (doc.profilePictureUrl | apiUrl) {
                        <img [src]="doc.profilePictureUrl | apiUrl" [alt]="doc.fullName"
                          class="doc-avatar-img" loading="lazy" />
                      } @else {
                        <div class="doc-avatar-placeholder">
                          {{ doc.fullName.charAt(0).toUpperCase() }}
                        </div>
                      }
                      @if (doc.isVerified) {
                        <span class="verified-badge" title="Médecin vérifié">
                          <i class="bi bi-patch-check-fill"></i>
                        </span>
                      }
                    </div>
                    <div class="card-info">
                      <h3 class="doc-name">{{ doc.fullName }}</h3>
                      <span class="doc-specialty-pill">{{ doc.speciality }}</span>
                      @if (doc.yearsOfExperience > 0) {
                        <div class="doc-exp">{{ doc.yearsOfExperience }} ans d'expérience</div>
                      }
                    </div>
                  </div>

                  <div class="card-rating">
                    <dc-rating-stars
                      [rating]="doc.averageRating"
                      [count]="doc.totalReviews"
                      size="sm"
                      [showLabel]="true"
                      [showCount]="true" />
                  </div>

                  @if (doc.city || doc.clinicName) {
                    <div class="card-meta-row">
                      @if (doc.city) {
                        <span class="meta-tag">
                          <i class="bi bi-geo-alt"></i> {{ doc.city }}
                        </span>
                      }
                      @if (doc.clinicName) {
                        <span class="meta-tag">
                          <i class="bi bi-building"></i> {{ doc.clinicName }}
                        </span>
                      }
                    </div>
                  }

                  <div class="card-footer-row">
                    <span class="doc-fee">
                      @if (doc.consultationFee) {
                        <strong>{{ doc.consultationFee | number:'1.0-0' }}</strong>&nbsp;TND
                      } @else {
                        <span class="fee-na">Sur demande</span>
                      }
                    </span>
                    @if (doc.isAvailable) {
                      <span class="avail-dot">
                        <i class="bi bi-circle-fill"></i> Disponible
                      </span>
                    }
                  </div>

                  <a [routerLink]="['/doctors', doc.id]" class="btn-book">
                    Voir le profil & Prendre RDV
                    <i class="bi bi-arrow-right"></i>
                  </a>
                </article>
              }
            </div>
          }

        </div>
      </main>

      <!-- ── Footer ──────────────────────────────────────────────────────────── -->
      <footer class="dl-footer">
        <div class="dl-footer-inner">
          <div class="footer-brand">
            <div class="brand-icon-sm"><i class="bi bi-heart-pulse-fill"></i></div>
            <span>DoctorConnect</span>
          </div>
          <span class="footer-copy">© 2026 DoctorConnect. Tous droits réservés.</span>
          <div class="footer-links">
            <a routerLink="/auth/register">S'inscrire</a>
            <a routerLink="/">Accueil</a>
          </div>
        </div>
      </footer>

    </div>
  `,
  styles: [`
    /* ── Host & base ──────────────────────────────────────────────────── */
    :host {
      display: block;
      min-height: 100vh;
      background: #F8FAFC;
      font-family: 'Inter', system-ui, sans-serif;
      color: #0F172A;
    }
    .dl-page {
      display: flex;
      flex-direction: column;
      min-height: 100vh;
    }

    /* ── Navbar ────────────────────────────────────────────────────────── */
    .dl-nav {
      position: fixed; top: 0; left: 0; right: 0;
      height: 62px;
      background: #fff;
      border-bottom: 1px solid #E2E8F0;
      box-shadow: 0 1px 8px rgba(0,0,0,0.06);
      z-index: 200;
    }
    .dl-nav-inner {
      padding: 0 2rem;
      height: 62px;
      display: flex;
      align-items: center;
      gap: 1.5rem;
    }
    .dl-brand {
      display: flex; align-items: center; gap: 0.5rem;
      font-weight: 700; font-size: 1.125rem;
      color: #0F766E; text-decoration: none;
      letter-spacing: -0.02em; flex-shrink: 0;
    }
    .brand-icon {
      width: 34px; height: 34px;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border-radius: 8px;
      display: flex; align-items: center; justify-content: center;
      color: #fff; font-size: 0.9375rem; flex-shrink: 0;
    }
    .dl-nav-links {
      display: flex; align-items: center; gap: 0.125rem; flex: 1;
    }
    .nav-lnk {
      padding: 0.375rem 0.875rem; border-radius: 6px;
      color: #64748B; font-size: 0.9rem; font-weight: 500;
      text-decoration: none; transition: all 0.15s ease;
    }
    .nav-lnk:hover { color: #0F766E; background: #F0FDFA; }
    .nav-lnk.active { color: #0F766E; font-weight: 600; background: #F0FDFA; }
    .dl-nav-end {
      margin-left: auto; display: flex; align-items: center; gap: 0.625rem;
    }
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
      transition: background 0.15s ease;
    }
    .btn-user:hover { background: #CCFBF1; }
    .user-av {
      width: 28px; height: 28px; border-radius: 50%;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      display: flex; align-items: center; justify-content: center;
      font-size: 0.8125rem; font-weight: 700; color: #fff;
    }
    .nav-mobile-btn {
      display: none;
      margin-left: auto;
      background: none; border: 1.5px solid #E2E8F0;
      border-radius: 8px; padding: 0.375rem 0.625rem;
      color: #475569; font-size: 1.125rem; cursor: pointer;
      transition: all 0.15s ease;
    }
    .nav-mobile-btn:hover { background: #F1F5F9; color: #0F766E; }
    .mobile-nav-dropdown {
      background: #fff; border-top: 1px solid #E2E8F0;
      padding: 0.75rem 1.25rem 1rem;
      display: flex; flex-direction: column; gap: 0.25rem;
    }
    .mob-link {
      display: flex; align-items: center; gap: 0.75rem;
      padding: 0.7rem 1rem; border-radius: 8px;
      color: #475569; font-size: 0.9375rem; font-weight: 500;
      text-decoration: none; transition: all 0.15s ease;
    }
    .mob-link:hover { background: #F0FDFA; color: #0F766E; }
    .mob-link.active { color: #0F766E; background: #F0FDFA; }
    .mob-link i { font-size: 1rem; color: #94A3B8; }
    .mob-link.active i { color: #0F766E; }
    .mob-divider { height: 1px; background: #E2E8F0; margin: 0.5rem 0; }
    .mob-cta {
      display: flex; align-items: center; justify-content: center; gap: 0.5rem;
      padding: 0.8125rem 1.5rem; border-radius: 10px;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      color: #fff; font-size: 0.9375rem; font-weight: 600;
      text-decoration: none; margin-top: 0.375rem;
    }

    /* ── Search hero ──────────────────────────────────────────────────── */
    .search-hero {
      padding: calc(62px + 2.5rem) 2rem 2.5rem;
      background: linear-gradient(135deg, #0F172A 0%, #0F766E 55%, #115E59 100%);
      position: relative;
      overflow: hidden;
    }
    .search-hero::before {
      content: '';
      position: absolute; inset: 0;
      background-image:
        linear-gradient(rgba(255,255,255,0.03) 1px, transparent 1px),
        linear-gradient(90deg, rgba(255,255,255,0.03) 1px, transparent 1px);
      background-size: 48px 48px;
      pointer-events: none;
    }
    .search-hero-inner {
      position: relative; z-index: 1;
    }
    .search-hero-title {
      font-size: clamp(1.625rem, 3.5vw, 2.375rem);
      font-weight: 800;
      color: #fff;
      margin: 0 0 0.375rem;
      letter-spacing: -0.03em;
    }
    .search-hero-sub {
      color: rgba(255,255,255,0.65);
      font-size: 0.9375rem;
      margin: 0 0 1.5rem;
    }
    .search-hero-sub strong { color: rgba(255,255,255,0.90); }
    .search-bar-row {
      display: flex;
      align-items: stretch;
      background: #fff;
      border-radius: 12px;
      overflow: hidden;
      box-shadow: 0 8px 40px rgba(0,0,0,0.28);
    }
    .sf {
      display: flex; align-items: center; gap: 0.5rem;
      padding: 0 1rem;
      border-right: 1px solid #E2E8F0;
    }
    .sf:last-of-type { border-right: none; }
    .sf-icon { color: #94A3B8; font-size: 0.9375rem; flex-shrink: 0; }
    .sf-text { flex: 2; min-width: 0; }
    .sf-sel { flex: 1; min-width: 120px; }
    .sf-input {
      flex: 1; min-width: 0;
      background: transparent; border: none; outline: none;
      font-size: 0.9375rem; color: #1E293B;
      padding: 1rem 0;
    }
    .sf-input::placeholder { color: #94A3B8; }
    .sf-clear {
      background: none; border: none; cursor: pointer;
      color: #94A3B8; padding: 0.25rem; border-radius: 4px;
      display: flex; align-items: center;
      transition: color 0.15s ease;
      flex-shrink: 0;
    }
    .sf-clear:hover { color: #EF4444; }
    .sf-select {
      flex: 1; min-width: 0;
      background: transparent; border: none; outline: none;
      font-size: 0.9rem; color: #1E293B;
      cursor: pointer; padding: 1rem 0;
      appearance: auto;
    }
    .btn-search-hero {
      padding: 0 2rem;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border: none; border-radius: 0;
      color: #fff; font-size: 0.9375rem; font-weight: 600;
      cursor: pointer;
      display: flex; align-items: center; gap: 0.5rem;
      white-space: nowrap; flex-shrink: 0;
      transition: opacity 0.2s ease;
    }
    .btn-search-hero:hover { opacity: 0.88; }

    /* ── Results section ──────────────────────────────────────────────── */
    .results-section { flex: 1; }
    .results-inner {
      padding: 1.75rem 2rem 3rem;
    }

    /* ── Toolbar ──────────────────────────────────────────────────────── */
    .results-toolbar {
      display: flex; align-items: center; flex-wrap: wrap;
      gap: 0.75rem; margin-bottom: 1.5rem;
    }
    .toolbar-left {
      display: flex; align-items: center; flex-wrap: wrap; gap: 0.5rem; flex: 1;
    }
    .result-count { font-size: 0.9rem; color: #64748B; }
    .result-count strong { color: #0F172A; }
    .filter-chip {
      display: inline-flex; align-items: center; gap: 0.375rem;
      padding: 0.25rem 0.75rem;
      background: #F0FDFA; border: 1px solid #99F6E4;
      border-radius: 9999px;
      font-size: 0.8125rem; color: #0F766E; font-weight: 500;
    }
    .chip-icon { cursor: pointer; font-size: 0.875rem; transition: color 0.15s ease; }
    .chip-icon:hover { color: #DC2626; }
    .btn-clear-all {
      background: none; border: none; cursor: pointer;
      font-size: 0.8125rem; color: #94A3B8; font-weight: 500;
      padding: 0.25rem 0.5rem; border-radius: 4px;
      transition: color 0.15s ease;
    }
    .btn-clear-all:hover { color: #DC2626; }
    .toolbar-right {
      display: flex; align-items: center; gap: 0.75rem; flex-shrink: 0;
    }
    .virtual-toggle {
      display: flex; align-items: center; gap: 0.375rem;
      cursor: pointer; font-size: 0.875rem; color: #64748B; font-weight: 500;
      user-select: none;
    }
    .virtual-toggle input[type="checkbox"] { accent-color: #0F766E; cursor: pointer; }
    .sort-select {
      padding: 0.4rem 0.75rem;
      border: 1.5px solid #CBD5E1; border-radius: 8px;
      background: #fff; font-size: 0.875rem; color: #475569;
      outline: none; cursor: pointer;
    }
    .sort-select:focus { border-color: #0F766E; }

    /* ── Doctors grid ─────────────────────────────────────────────────── */
    .doctors-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
      gap: 1.25rem;
    }

    /* ── Doctor card ──────────────────────────────────────────────────── */
    .doctor-card {
      background: #fff;
      border: 1.5px solid #E2E8F0; border-radius: 14px;
      padding: 1.375rem 1.25rem;
      display: flex; flex-direction: column; gap: 0.875rem;
      transition: border-color 0.2s ease, box-shadow 0.2s ease, transform 0.2s ease;
    }
    .doctor-card:hover {
      border-color: #5EEAD4;
      box-shadow: 0 8px 28px rgba(15,118,110,0.12);
      transform: translateY(-2px);
    }
    .card-verified { border-color: #CCFBF1; }
    .card-head { display: flex; gap: 1rem; align-items: flex-start; }
    .avatar-wrap { position: relative; flex-shrink: 0; }
    .doc-avatar-img {
      width: 72px; height: 72px; border-radius: 12px;
      object-fit: cover;
    }
    .doc-avatar-placeholder {
      width: 72px; height: 72px; border-radius: 12px;
      background: linear-gradient(135deg, #CCFBF1, #5EEAD4);
      display: flex; align-items: center; justify-content: center;
      font-size: 1.875rem; font-weight: 700; color: #0F766E;
    }
    .verified-badge {
      position: absolute; bottom: -5px; right: -5px;
      width: 22px; height: 22px; border-radius: 50%;
      background: #0F766E; border: 2.5px solid #fff;
      display: flex; align-items: center; justify-content: center;
      color: #fff; font-size: 0.625rem;
    }
    .card-info { flex: 1; min-width: 0; }
    .doc-name {
      font-size: 1rem; font-weight: 700; color: #0F172A;
      margin: 0 0 0.3125rem;
      white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
    }
    .doc-specialty-pill {
      display: inline-block; font-size: 0.775rem; font-weight: 500;
      color: #0F766E; background: #F0FDFA;
      padding: 0.15rem 0.5rem; border-radius: 4px;
    }
    .doc-exp {
      font-size: 0.75rem; color: #94A3B8; margin-top: 0.3rem;
    }
    .card-rating { /* dc-rating-stars already has its own layout */ }
    .card-meta-row {
      display: flex; gap: 0.625rem; flex-wrap: wrap;
    }
    .meta-tag {
      display: inline-flex; align-items: center; gap: 0.25rem;
      font-size: 0.8rem; color: #64748B;
    }
    .meta-tag i { font-size: 0.75rem; color: #94A3B8; }
    .card-footer-row {
      display: flex; align-items: center; justify-content: space-between;
      padding-top: 0.5rem; border-top: 1px solid #F1F5F9;
    }
    .doc-fee { font-size: 0.875rem; color: #64748B; }
    .doc-fee strong { font-size: 1.0625rem; color: #0F172A; font-weight: 700; }
    .fee-na { color: #94A3B8; font-style: italic; }
    .avail-dot {
      display: flex; align-items: center; gap: 0.3rem;
      font-size: 0.75rem; color: #059669; font-weight: 600;
    }
    .avail-dot i { font-size: 0.45rem; }
    .btn-book {
      display: flex; align-items: center; justify-content: center; gap: 0.375rem;
      padding: 0.6875rem 1rem; border-radius: 9px;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      color: #fff; font-size: 0.875rem; font-weight: 600;
      text-decoration: none;
      transition: opacity 0.2s ease, transform 0.15s ease;
      margin-top: auto;
    }
    .btn-book:hover { opacity: 0.9; transform: translateY(-1px); color: #fff; }

    /* ── Skeleton loading ────────────────────────────────────────────── */
    @keyframes shimmer {
      0%   { background-position: -600px 0; }
      100% { background-position: 600px 0; }
    }
    .skel {
      background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
      background-size: 1200px 100%;
      animation: shimmer 1.5s infinite;
      border-radius: 6px;
    }
    .skel-card {
      pointer-events: none;
    }
    .skel-header { display: flex; gap: 1rem; margin-bottom: 0.5rem; }
    .skel-avatar { width: 72px; height: 72px; border-radius: 12px; flex-shrink: 0; }
    .skel-text { flex: 1; display: flex; flex-direction: column; gap: 0.5rem; padding-top: 0.25rem; }
    .skel-name { height: 14px; width: 65%; }
    .skel-spec { height: 11px; width: 45%; }
    .skel-rating { height: 12px; width: 55%; }
    .skel-meta { height: 12px; width: 75%; }
    .skel-btn { height: 42px; border-radius: 9px; margin-top: 0.25rem; }

    /* ── Empty state ─────────────────────────────────────────────────── */
    .empty-state {
      text-align: center; padding: 4rem 2rem;
      max-width: 380px; margin: 0 auto;
    }
    .empty-icon {
      width: 72px; height: 72px; border-radius: 50%;
      background: #F1F5F9;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.875rem; color: #CBD5E1;
      margin: 0 auto 1.25rem;
    }
    .empty-state h3 { font-size: 1.125rem; font-weight: 700; color: #1E293B; margin: 0 0 0.5rem; }
    .empty-state p { color: #64748B; font-size: 0.9375rem; margin: 0 0 1.5rem; }
    .btn-reset {
      display: inline-flex; align-items: center; gap: 0.5rem;
      padding: 0.6875rem 1.5rem; border-radius: 8px;
      background: #0F766E; border: none;
      color: #fff; font-size: 0.875rem; font-weight: 600;
      cursor: pointer; transition: background 0.15s ease;
    }
    .btn-reset:hover { background: #115E59; }

    /* ── Footer ──────────────────────────────────────────────────────── */
    .dl-footer {
      background: #0F172A;
      border-top: 1px solid #1E293B;
      margin-top: auto;
    }
    .dl-footer-inner {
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
    .footer-links {
      margin-left: auto;
      display: flex; align-items: center; gap: 1.25rem;
    }
    .footer-links a { font-size: 0.8125rem; color: #475569; text-decoration: none; }
    .footer-links a:hover { color: #94A3B8; }

    /* ── Responsive ──────────────────────────────────────────────────── */
    @media (max-width: 900px) {
      .sf-sel { display: none; }
    }
    @media (max-width: 640px) {
      .dl-nav-links { display: none; }
      .dl-nav-end    { display: none; }
      .nav-mobile-btn { display: flex; }
      .dl-nav-inner  { padding: 0 1rem; gap: 0.5rem; }
      .search-hero   { padding: calc(62px + 1.5rem) 1rem 1.5rem; }
      .search-bar-row { flex-direction: column; }
      .sf { border-right: none; border-bottom: 1px solid #E2E8F0; }
      .sf:last-child  { border-bottom: none; }
      .sf-sel { display: flex; }
      .btn-search-hero { padding: 1rem; justify-content: center; }
      .results-inner  { padding: 1.25rem 1rem 2rem; }
      .doctors-grid   { grid-template-columns: 1fr; }
      .toolbar-right  { display: none; }
      .dl-footer-inner { padding: 1rem; justify-content: center; text-align: center; }
      .footer-links   { margin-left: 0; width: 100%; justify-content: center; }
    }

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      :host { background: var(--dc-bg); color: var(--dc-text); }
      .dl-nav { background: var(--dc-surface); border-bottom-color: var(--dc-border); }
      .nav-lnk { color: var(--dc-text-muted); &:hover { color: var(--dc-text); background: var(--dc-surface-alt); } &.active { color: var(--dc-primary-light); background: rgba(20,184,166,0.1); } }
      .btn-ghost-nav { border-color: var(--dc-border); color: var(--dc-text-secondary); &:hover { background: var(--dc-surface-alt); color: var(--dc-primary-light); border-color: var(--dc-primary-light); } }
      .btn-user { background: rgba(20,184,166,0.1); color: var(--dc-primary-light); &:hover { background: rgba(20,184,166,0.2); } }
      .nav-mobile-btn { border-color: var(--dc-border); color: var(--dc-text-secondary); &:hover { background: var(--dc-surface-alt); } }
      .mobile-nav-dropdown { background: var(--dc-surface); border-top-color: var(--dc-border); }
      .mob-link { color: var(--dc-text-secondary); &:hover { background: rgba(20,184,166,0.1); color: var(--dc-primary-light); } &.active { color: var(--dc-primary-light); background: rgba(20,184,166,0.1); } }
      .mob-divider { background: var(--dc-border); }
      .search-bar-row { background: var(--dc-surface); }
      .sf { border-right-color: var(--dc-border); border-bottom-color: var(--dc-border); }
      .sf-icon { color: var(--dc-text-disabled); }
      .sf-input { color: var(--dc-text); &::placeholder { color: var(--dc-text-disabled); } }
      .sf-select { color: var(--dc-text); }
      .result-count { color: var(--dc-text-muted); strong { color: var(--dc-text); } }
      .virtual-toggle { color: var(--dc-text-muted); }
      .sort-select { background: var(--dc-surface); border-color: var(--dc-border); color: var(--dc-text-secondary); &:focus { border-color: var(--dc-primary); } }
      .doctor-card { background: var(--dc-surface); border-color: var(--dc-border); }
      .doc-name { color: var(--dc-text); }
      .doc-specialty-pill { background: rgba(20,184,166,0.1); color: var(--dc-primary-light); }
      .doc-exp { color: var(--dc-text-disabled); }
      .meta-tag { color: var(--dc-text-muted); i { color: var(--dc-text-disabled); } }
      .card-footer-row { border-top-color: var(--dc-border); }
      .doc-fee { color: var(--dc-text-muted); strong { color: var(--dc-text); } }
      .skel { background: linear-gradient(90deg, var(--dc-surface-alt) 25%, var(--dc-surface-raised) 50%, var(--dc-surface-alt) 75%); }
      .empty-icon { background: var(--dc-surface-alt); color: var(--dc-text-disabled); }
      .empty-state { h3 { color: var(--dc-text); } p { color: var(--dc-text-muted); } }
    }
  `],
})
export class DoctorsListComponent implements OnInit {
  private readonly _svc           = inject(DoctorService);
  private readonly _auth          = inject(AuthService);
  private readonly _notifications = inject(NotificationService);
  private readonly _route         = inject(ActivatedRoute);
  private readonly _router        = inject(Router);
  private readonly _destroyRef    = inject(DestroyRef);

  readonly loading     = signal(false);
  readonly doctors     = signal<Doctor[]>([]);
  readonly totalCount  = signal(0);
  readonly specialties = signal<Specialty[]>([]);
  readonly mobileMenuOpen = signal(false);

  readonly isAuth      = this._auth.isAuthenticated;
  readonly currentUser = this._auth.currentUser;

  readonly cities  = CITIES;
  readonly skeletons = [1, 2, 3, 4, 5, 6];

  searchText          = '';
  selectedCity        = '';
  selectedSpecialtyId = '';
  isVirtual           = false;
  sortBy: 'Rating' | 'Fee' | '' = '';

  private readonly _searchTrigger$ = new Subject<void>();

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: Event): void {
    const target = event.target as HTMLElement;
    if (!target.closest?.('.dl-nav') && this.mobileMenuOpen()) {
      this.mobileMenuOpen.set(false);
    }
  }

  ngOnInit(): void {
    const params = this._route.snapshot.queryParams;
    this.searchText          = params['q']        ?? '';
    this.selectedCity        = params['city']     ?? '';
    this.selectedSpecialtyId = params['specialty'] ?? '';

    this._svc.getSpecialties()
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe(list => this.specialties.set(list));

    merge(
      of(undefined as void),
      this._searchTrigger$.pipe(debounceTime(350)),
    ).pipe(
      switchMap(() => {
        this.loading.set(true);
        return this._svc.search(this._buildQuery()).pipe(
          catchError(() => {
            this._notifications.error('Impossible de charger les médecins.');
            this.loading.set(false);
            return EMPTY;
          }),
        );
      }),
      takeUntilDestroyed(this._destroyRef),
    ).subscribe(({ result, meta }) => {
      this.doctors.set(result.items);
      this.totalCount.set(meta.totalCount);
      this.loading.set(false);
    });
  }

  onInput(): void {
    this._searchTrigger$.next();
  }

  triggerSearch(): void {
    this._router.navigate([], {
      relativeTo: this._route,
      queryParams: this._buildQueryParams(),
      replaceUrl: true,
    });
    this._searchTrigger$.next();
  }

  clearFilter(key: string): void {
    if (key === 'q')        this.searchText = '';
    if (key === 'city')     this.selectedCity = '';
    if (key === 'specialty') this.selectedSpecialtyId = '';
    if (key === 'virtual')  this.isVirtual = false;
    this.triggerSearch();
  }

  resetFilters(): void {
    this.searchText = '';
    this.selectedCity = '';
    this.selectedSpecialtyId = '';
    this.isVirtual = false;
    this.sortBy = '';
    this.triggerSearch();
  }

  getActiveFilters(): { key: string; label: string }[] {
    const chips: { key: string; label: string }[] = [];
    if (this.searchText.trim())      chips.push({ key: 'q',        label: this.searchText.trim() });
    if (this.selectedCity)           chips.push({ key: 'city',     label: this.selectedCity });
    if (this.selectedSpecialtyId)    chips.push({ key: 'specialty', label: this._specialtyName() });
    if (this.isVirtual)              chips.push({ key: 'virtual',  label: 'Virtuel uniquement' });
    return chips;
  }

  private _specialtyName(): string {
    return this.specialties().find(s => s.id === this.selectedSpecialtyId)?.nameFr ?? 'Spécialité';
  }

  private _buildQuery(): SearchDoctorsQuery {
    const q: SearchDoctorsQuery = { page: 1, pageSize: 12 };
    if (this.searchText.trim())   q.name = this.searchText.trim();
    if (this.selectedCity)        q.city = this.selectedCity;
    if (this.selectedSpecialtyId) q.specialtyId = this.selectedSpecialtyId;
    if (this.isVirtual)           q.isVirtual = true;
    if (this.sortBy)              q.sortBy = this.sortBy;
    return q;
  }

  private _buildQueryParams(): Record<string, string> {
    const p: Record<string, string> = {};
    if (this.searchText.trim())   p['q']        = this.searchText.trim();
    if (this.selectedCity)        p['city']     = this.selectedCity;
    if (this.selectedSpecialtyId) p['specialty'] = this.selectedSpecialtyId;
    return p;
  }
}
