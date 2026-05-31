import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  OnDestroy,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router, RouterModule } from '@angular/router';
import { take } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';

interface SpecialtyEntry { name: string; code: string; icon: string; bg: string; color: string; count: number; }
interface HomeStatsData { doctorCount: number; patientCount: number; specialtyCount: number; governorateCount: number; }
interface ApiSpecialty { id: string; code: string; nameFr: string; nameAr: string; iconUrl?: string; doctorCount: number; }

@Component({
  selector: 'dc-landing',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterModule],
  styles: [`
    /* ── Reset & base ─────────────────────────────────────────────────────── */
    :host {
      display: block;
      font-family: 'Inter', system-ui, sans-serif;
      color: #0F172A;
      overflow-x: hidden;
    }

    /* ── Accessibility ────────────────────────────────────────────────────── */
    .skip-link {
      position: absolute;
      top: -100%;
      left: 1rem;
      background: #0F766E;
      color: #fff;
      padding: 0.5rem 1rem;
      border-radius: 0 0 8px 8px;
      font-size: 0.875rem;
      font-weight: 600;
      z-index: 9999;
      text-decoration: none;
      transition: top 0.2s ease;
    }
    .skip-link:focus { top: 0; }

    /* ── Scroll animations ────────────────────────────────────────────────── */
    .animate-on-scroll {
      opacity: 0;
      transform: translateY(32px);
      transition: opacity 0.6s ease calc(var(--delay, 0) * 1ms),
                  transform 0.6s ease calc(var(--delay, 0) * 1ms);
    }
    .animate-on-scroll.visible {
      opacity: 1;
      transform: translateY(0);
    }

    /* ── Navbar ───────────────────────────────────────────────────────────── */
    .lp-nav {
      position: fixed;
      top: 0; left: 0; right: 0;
      z-index: 999;
      padding: 0 2rem;
      height: 68px;
      display: flex;
      align-items: center;
      gap: 2rem;
      transition: all 0.3s ease;
    }
    .lp-nav.scrolled {
      background: rgba(255,255,255,0.95);
      backdrop-filter: blur(12px);
      border-bottom: 1px solid #E2E8F0;
      box-shadow: 0 1px 12px rgba(0,0,0,0.06);
    }
    .nav-brand {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-weight: 700;
      font-size: 1.1875rem;
      color: #fff;
      text-decoration: none;
      letter-spacing: -0.02em;
      flex-shrink: 0;
    }
    .lp-nav.scrolled .nav-brand { color: #0F766E; }
    .brand-icon {
      width: 34px; height: 34px;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border-radius: 8px;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1rem;
      color: #fff;
    }
    .nav-links {
      display: flex;
      align-items: center;
      gap: 0.25rem;
      flex: 1;
    }
    .nav-link-item {
      padding: 0.4rem 0.875rem;
      border-radius: 6px;
      color: rgba(255,255,255,0.80);
      text-decoration: none;
      font-size: 0.9rem;
      font-weight: 500;
      transition: all 0.15s ease;
    }
    .nav-link-item:hover { color: #fff; background: rgba(255,255,255,0.10); }
    .lp-nav.scrolled .nav-link-item { color: #475569; }
    .lp-nav.scrolled .nav-link-item:hover { color: #0F766E; background: #F0FDFA; }
    .nav-actions {
      display: flex;
      align-items: center;
      gap: 0.625rem;
      margin-left: auto;
      flex-shrink: 0;
    }
    .btn-nav-ghost {
      padding: 0.4375rem 1rem;
      border-radius: 6px;
      border: 1.5px solid rgba(255,255,255,0.40);
      background: transparent;
      color: #fff;
      font-size: 0.875rem;
      font-weight: 500;
      cursor: pointer;
      text-decoration: none;
      transition: all 0.15s ease;
    }
    .btn-nav-ghost:hover { background: rgba(255,255,255,0.12); border-color: rgba(255,255,255,0.70); color: #fff; }
    .lp-nav.scrolled .btn-nav-ghost { border-color: #CBD5E1; color: #475569; }
    .lp-nav.scrolled .btn-nav-ghost:hover { background: #F1F5F9; color: #0F766E; }
    .btn-nav-solid {
      padding: 0.4375rem 1.25rem;
      border-radius: 6px;
      background: #fff;
      border: none;
      color: #0F766E;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      text-decoration: none;
      transition: all 0.15s ease;
      box-shadow: 0 1px 4px rgba(0,0,0,0.12);
    }
    .btn-nav-solid:hover { background: #F0FDFA; color: #0D9488; transform: translateY(-1px); }
    .lp-nav.scrolled .btn-nav-solid { background: #0F766E; color: #fff; }
    .lp-nav.scrolled .btn-nav-solid:hover { background: #115E59; color: #fff; }

    /* ── Mobile hamburger ─────────────────────────────────────────────────── */
    .nav-hamburger {
      display: none;
      flex-direction: column;
      justify-content: center;
      gap: 5px;
      width: 38px; height: 38px;
      padding: 6px;
      background: rgba(255,255,255,0.12);
      border: 1.5px solid rgba(255,255,255,0.25);
      border-radius: 8px;
      cursor: pointer;
      margin-left: auto;
      transition: background 0.15s ease;
    }
    .lp-nav.scrolled .nav-hamburger { background: #F1F5F9; border-color: #CBD5E1; }
    .nav-hamburger:hover { background: rgba(255,255,255,0.22); }
    .lp-nav.scrolled .nav-hamburger:hover { background: #E2E8F0; }
    .hamburger-line {
      width: 100%; height: 2px;
      background: #fff;
      border-radius: 2px;
      transition: all 0.25s ease;
      transform-origin: center;
      display: block;
    }
    .lp-nav.scrolled .hamburger-line { background: #475569; }
    .nav-hamburger.open .hamburger-line:nth-child(1) { transform: translateY(7px) rotate(45deg); }
    .nav-hamburger.open .hamburger-line:nth-child(2) { opacity: 0; transform: scaleX(0); }
    .nav-hamburger.open .hamburger-line:nth-child(3) { transform: translateY(-7px) rotate(-45deg); }

    /* ── Mobile drawer ────────────────────────────────────────────────────── */
    .mobile-drawer {
      position: fixed;
      top: 68px; left: 0; right: 0;
      background: rgba(15,23,42,0.97);
      backdrop-filter: blur(16px);
      z-index: 998;
      border-bottom: 1px solid rgba(255,255,255,0.08);
      transform: translateY(-8px);
      opacity: 0;
      pointer-events: none;
      transition: transform 0.28s cubic-bezier(0.4,0,0.2,1),
                  opacity   0.28s ease;
    }
    .mobile-drawer.open {
      transform: translateY(0);
      opacity: 1;
      pointer-events: all;
    }
    .mobile-drawer.scrolled-nav {
      background: rgba(255,255,255,0.98);
      border-bottom-color: #E2E8F0;
    }
    .drawer-inner {
      padding: 1.25rem 1.5rem 1.75rem;
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
    }
    .drawer-link {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.8125rem 1rem;
      border-radius: 10px;
      color: rgba(255,255,255,0.80);
      font-size: 1rem;
      font-weight: 500;
      text-decoration: none;
      transition: all 0.15s ease;
    }
    .mobile-drawer.scrolled-nav .drawer-link { color: #475569; }
    .drawer-link:hover { background: rgba(255,255,255,0.08); color: #fff; }
    .mobile-drawer.scrolled-nav .drawer-link:hover { background: #F0FDFA; color: #0F766E; }
    .drawer-link i { font-size: 1.125rem; color: #5EEAD4; }
    .mobile-drawer.scrolled-nav .drawer-link i { color: #0F766E; }
    .drawer-divider { height: 1px; background: rgba(255,255,255,0.08); margin: 0.75rem 0; }
    .mobile-drawer.scrolled-nav .drawer-divider { background: #E2E8F0; }
    .drawer-actions { display: flex; flex-direction: column; gap: 0.625rem; margin-top: 0.5rem; }
    .btn-drawer-ghost {
      display: flex; align-items: center; justify-content: center; gap: 0.5rem;
      padding: 0.8125rem 1.5rem; border-radius: 10px;
      border: 1.5px solid rgba(255,255,255,0.25);
      background: transparent; color: rgba(255,255,255,0.85);
      font-size: 0.9375rem; font-weight: 500; text-decoration: none;
      transition: all 0.15s ease;
    }
    .mobile-drawer.scrolled-nav .btn-drawer-ghost { border-color: #CBD5E1; color: #475569; }
    .btn-drawer-ghost:hover { background: rgba(255,255,255,0.08); color: #fff; }
    .mobile-drawer.scrolled-nav .btn-drawer-ghost:hover { background: #F1F5F9; color: #0F766E; }
    .btn-drawer-solid {
      display: flex; align-items: center; justify-content: center; gap: 0.5rem;
      padding: 0.875rem 1.5rem; border-radius: 10px;
      background: linear-gradient(135deg, #14B8A6, #0F766E); border: none;
      color: #fff; font-size: 0.9375rem; font-weight: 600; text-decoration: none;
      box-shadow: 0 4px 16px rgba(15,118,110,0.35); transition: all 0.15s ease;
    }
    .btn-drawer-solid:hover { transform: translateY(-1px); box-shadow: 0 6px 20px rgba(15,118,110,0.45); color: #fff; }

    @media (max-width: 768px) {
      .nav-hamburger { display: flex; }
      .nav-links     { display: none; }
      .nav-actions   { display: none; }
      .lp-nav        { padding: 0 1.25rem; }
    }

    /* ── Hero ─────────────────────────────────────────────────────────────── */
    .hero {
      min-height: 100dvh;
      background: linear-gradient(135deg, #0F172A 0%, #0F766E 45%, #115E59 100%);
      position: relative;
      display: flex;
      flex-direction: column;
      overflow: hidden;
    }
    .blob {
      position: absolute;
      border-radius: 50%;
      filter: blur(80px);
      pointer-events: none;
    }
    .blob-1 {
      width: 520px; height: 520px;
      background: radial-gradient(circle, rgba(20,184,166,0.30), transparent 70%);
      top: -120px; right: -80px;
    }
    .blob-2 {
      width: 380px; height: 380px;
      background: radial-gradient(circle, rgba(59,130,246,0.18), transparent 70%);
      bottom: 80px; left: -60px;
    }
    .blob-3 {
      width: 240px; height: 240px;
      background: radial-gradient(circle, rgba(255,255,255,0.07), transparent 70%);
      top: 40%; right: 28%;
    }
    .hero::before {
      content: '';
      position: absolute; inset: 0;
      background-image:
        linear-gradient(rgba(255,255,255,0.03) 1px, transparent 1px),
        linear-gradient(90deg, rgba(255,255,255,0.03) 1px, transparent 1px);
      background-size: 60px 60px;
      pointer-events: none;
    }
    .hero-inner {
      flex: 1;
      display: flex;
      align-items: center;
      width: 100%;
      padding: 7rem 2rem 4rem;
      gap: 4rem;
      position: relative;
      z-index: 1;
    }
    .hero-left { flex: 1; min-width: 0; }
    .hero-right {
      flex: 0 0 420px;
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }
    .hero-pill {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.375rem 0.875rem;
      background: rgba(255,255,255,0.12);
      backdrop-filter: blur(8px);
      border: 1px solid rgba(255,255,255,0.20);
      border-radius: 9999px;
      color: rgba(255,255,255,0.90);
      font-size: 0.8125rem;
      font-weight: 500;
      margin-bottom: 1.5rem;
    }
    .pill-dot {
      width: 6px; height: 6px;
      background: #34D399;
      border-radius: 50%;
      animation: pulse-dot 2s ease-in-out infinite;
      flex-shrink: 0;
    }
    @keyframes pulse-dot {
      0%, 100% { opacity: 1; transform: scale(1); }
      50%       { opacity: 0.5; transform: scale(1.4); }
    }
    .pill-badge {
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      padding: 0.125rem 0.5rem;
      background: rgba(52,211,153,0.20);
      border: 1px solid rgba(52,211,153,0.35);
      border-radius: 9999px;
      font-size: 0.6875rem;
      font-weight: 700;
      color: #34D399;
      letter-spacing: 0.04em;
      animation: badge-pulse 2.5s ease-in-out infinite;
    }
    @keyframes badge-pulse {
      0%, 100% { box-shadow: 0 0 0 0 rgba(52,211,153,0.40); }
      50%       { box-shadow: 0 0 0 6px rgba(52,211,153,0); }
    }
    .hero-title {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: clamp(2.25rem, 5vw, 3.625rem);
      font-weight: 800;
      line-height: 1.1;
      letter-spacing: -0.03em;
      color: #fff;
      margin: 0 0 1.25rem;
    }
    .hero-title .accent {
      background: linear-gradient(90deg, #34D399, #67E8F9);
      -webkit-background-clip: text;
      -webkit-text-fill-color: transparent;
      background-clip: text;
    }
    .hero-sub {
      font-size: 1.0625rem;
      line-height: 1.65;
      color: rgba(255,255,255,0.70);
      margin: 0 0 2.25rem;
      max-width: 520px;
    }
    .hero-search-box {
      background: rgba(255,255,255,0.10);
      backdrop-filter: blur(12px);
      border: 1.5px solid rgba(255,255,255,0.28);
      border-radius: 14px;
      padding: 0.5rem;
      display: flex;
      align-items: stretch;
      gap: 0.5rem;
      margin-bottom: 1.5rem;
      box-shadow: 0 0 0 4px rgba(20,184,166,0.08), 0 8px 32px rgba(0,0,0,0.20);
      transition: border-color 0.2s ease, box-shadow 0.2s ease;
    }
    .hero-search-box:focus-within {
      border-color: rgba(52,211,153,0.60);
      box-shadow: 0 0 0 4px rgba(52,211,153,0.15), 0 8px 32px rgba(0,0,0,0.24);
    }
    .search-field {
      flex: 1;
      display: flex;
      align-items: center;
      gap: 0.625rem;
      padding: 0.5rem 0.75rem;
      border-right: 1px solid rgba(255,255,255,0.15);
    }
    .search-field i { color: rgba(255,255,255,0.55); font-size: 1rem; flex-shrink: 0; }
    .search-field input {
      background: transparent;
      border: none;
      outline: none;
      color: #fff;
      font-size: 0.9375rem;
      width: 100%;
      min-width: 0;
    }
    .search-field input::placeholder { color: rgba(255,255,255,0.45); }
    .search-kbd {
      display: flex;
      align-items: center;
      gap: 0.2rem;
      flex-shrink: 0;
    }
    .kbd {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      padding: 0.1rem 0.4rem;
      background: rgba(255,255,255,0.10);
      border: 1px solid rgba(255,255,255,0.18);
      border-radius: 4px;
      font-size: 0.6875rem;
      color: rgba(255,255,255,0.45);
      font-family: monospace;
      line-height: 1.4;
    }
    .search-select {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.5rem 0.75rem;
    }
    .search-select i { color: rgba(255,255,255,0.55); font-size: 0.875rem; }
    .search-select select {
      background: transparent;
      border: none;
      outline: none;
      color: rgba(255,255,255,0.80);
      font-size: 0.875rem;
      cursor: pointer;
    }
    .search-select select option { background: #0F172A; color: #fff; }
    .btn-search {
      padding: 0.625rem 1.375rem;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border: none;
      border-radius: 10px;
      color: #fff;
      font-size: 0.9375rem;
      font-weight: 600;
      cursor: pointer;
      white-space: nowrap;
      transition: all 0.2s ease;
      box-shadow: 0 4px 16px rgba(15,118,110,0.40);
      display: flex;
      align-items: center;
      gap: 0.5rem;
      text-decoration: none;
    }
    .btn-search:hover { transform: translateY(-1px); box-shadow: 0 6px 20px rgba(15,118,110,0.50); color: #fff; }
    .hero-ctas {
      display: flex;
      align-items: center;
      gap: 1rem;
      flex-wrap: wrap;
    }
    .btn-hero-primary {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.8125rem 1.75rem;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border: none;
      border-radius: 10px;
      color: #fff;
      font-size: 1rem;
      font-weight: 600;
      text-decoration: none;
      cursor: pointer;
      transition: all 0.2s ease;
      box-shadow: 0 6px 24px rgba(15,118,110,0.45);
      letter-spacing: -0.01em;
    }
    .btn-hero-primary:hover { transform: translateY(-2px); box-shadow: 0 8px 28px rgba(15,118,110,0.55); color: #fff; }
    .btn-hero-ghost {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.8125rem 1.75rem;
      background: rgba(255,255,255,0.10);
      border: 1.5px solid rgba(255,255,255,0.30);
      border-radius: 10px;
      color: rgba(255,255,255,0.90);
      font-size: 1rem;
      font-weight: 500;
      text-decoration: none;
      cursor: pointer;
      transition: all 0.2s ease;
      letter-spacing: -0.01em;
    }
    .btn-hero-ghost:hover { background: rgba(255,255,255,0.16); color: #fff; transform: translateY(-2px); }
    .hero-trust {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      margin-top: 1.75rem;
    }
    .trust-avatars { display: flex; margin-right: 0.25rem; }
    .trust-avatar {
      width: 32px; height: 32px;
      border-radius: 50%;
      border: 2px solid rgba(255,255,255,0.5);
      margin-left: -10px;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 0.75rem;
      font-weight: 600;
      color: #fff;
    }
    .trust-avatar:first-child { margin-left: 0; }
    .ta-1 { background: linear-gradient(135deg, #3B82F6, #6366F1); }
    .ta-2 { background: linear-gradient(135deg, #10B981, #059669); }
    .ta-3 { background: linear-gradient(135deg, #F59E0B, #EF4444); }
    .ta-4 { background: linear-gradient(135deg, #8B5CF6, #7C3AED); }
    .trust-text { font-size: 0.8125rem; color: rgba(255,255,255,0.65); line-height: 1.3; }
    .trust-text strong { color: rgba(255,255,255,0.90); font-weight: 600; }

    /* Mobile mini-stats bar */
    .hero-mini-stats {
      display: none;
      align-items: center;
      justify-content: center;
      gap: 1.5rem;
      padding: 1rem 1.25rem;
      background: rgba(255,255,255,0.08);
      backdrop-filter: blur(8px);
      border: 1px solid rgba(255,255,255,0.12);
      border-radius: 14px;
      margin-top: 1.75rem;
    }
    .mini-stat { text-align: center; }
    .mini-stat-num {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 1.25rem;
      font-weight: 800;
      color: #34D399;
      line-height: 1;
    }
    .mini-stat-label { font-size: 0.6875rem; color: rgba(255,255,255,0.60); margin-top: 2px; }
    .mini-stat-divider { width: 1px; height: 30px; background: rgba(255,255,255,0.12); }
    @media (max-width: 992px) {
      .hero-mini-stats { display: flex; }
    }

    /* Hero right — floating cards */
    .float-card {
      background: rgba(255,255,255,0.10);
      backdrop-filter: blur(16px);
      border: 1px solid rgba(255,255,255,0.18);
      border-radius: 16px;
      padding: 1.125rem 1.25rem;
      color: #fff;
      transition: transform 0.3s ease;
    }
    .float-card:hover { transform: translateY(-4px); }
    .card-row { display: flex; align-items: center; gap: 0.875rem; }
    .card-icon {
      width: 42px; height: 42px;
      border-radius: 10px;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.1rem; flex-shrink: 0;
    }
    .ic-teal   { background: rgba(20,184,166,0.20); color: #5EEAD4; }
    .ic-blue   { background: rgba(59,130,246,0.20); color: #93C5FD; }
    .ic-purple { background: rgba(139,92,246,0.20); color: #C4B5FD; }
    .ic-green  { background: rgba(16,185,129,0.20); color: #6EE7B7; }
    .card-info { flex: 1; min-width: 0; }
    .card-label { font-size: 0.75rem; color: rgba(255,255,255,0.55); margin-bottom: 2px; }
    .card-value { font-size: 1rem; font-weight: 600; color: #fff; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    .card-sub { font-size: 0.75rem; color: rgba(255,255,255,0.55); margin-top: 2px; }
    .card-badge { padding: 0.2rem 0.6rem; border-radius: 9999px; font-size: 0.75rem; font-weight: 600; }
    .badge-green { background: rgba(16,185,129,0.20); color: #34D399; }
    .badge-blue  { background: rgba(59,130,246,0.20); color: #93C5FD; }
    .float-card-small {
      background: rgba(255,255,255,0.08);
      backdrop-filter: blur(12px);
      border: 1px solid rgba(255,255,255,0.12);
      border-radius: 12px;
      padding: 0.875rem 1rem;
      display: flex; align-items: center; gap: 0.75rem;
    }
    .mini-icon {
      width: 34px; height: 34px;
      border-radius: 8px;
      display: flex; align-items: center; justify-content: center;
      font-size: 0.9375rem; flex-shrink: 0;
    }
    .mini-text { font-size: 0.8125rem; color: rgba(255,255,255,0.80); font-weight: 500; }
    .mini-sub  { font-size: 0.6875rem; color: rgba(255,255,255,0.50); }
    .mini-check { margin-left: auto; color: #34D399; font-size: 1rem; }

    .hero-wave { position: absolute; bottom: -1px; left: 0; right: 0; z-index: 1; }

    @media (max-width: 992px) {
      .hero-right { display: none; }
      .hero-inner { justify-content: center; text-align: center; padding: 6.5rem 1.25rem 3rem; }
      .hero-sub { margin: 0 auto 2.25rem; }
      .hero-search-box { flex-direction: column; }
      .search-field { border-right: none; border-bottom: 1px solid rgba(255,255,255,0.15); }
      .search-kbd { display: none; }
      .hero-ctas { justify-content: center; }
      .hero-trust { justify-content: center; }
    }

    /* ── Partners strip ───────────────────────────────────────────────────── */
    .partners-strip {
      background: #F8FAFC;
      border-bottom: 1px solid #E2E8F0;
      padding: 1.625rem 2rem;
      position: relative;
      z-index: 2;
    }
    .partners-inner {
      display: flex;
      align-items: center;
      gap: 1.75rem;
      flex-wrap: wrap;
      justify-content: center;
    }
    .partners-label {
      font-size: 0.8125rem;
      font-weight: 600;
      color: #94A3B8;
      letter-spacing: 0.06em;
      text-transform: uppercase;
      white-space: nowrap;
      flex-shrink: 0;
    }
    .partner-logos { display: flex; align-items: center; gap: 0.75rem; flex-wrap: wrap; justify-content: center; }
    .partner-logo {
      display: inline-flex;
      align-items: center;
      gap: 0.4rem;
      padding: 0.4375rem 0.875rem;
      background: #fff;
      border: 1.5px solid #E2E8F0;
      border-radius: 8px;
      font-size: 0.8125rem;
      font-weight: 700;
      color: #475569;
      letter-spacing: -0.01em;
      transition: all 0.15s ease;
      white-space: nowrap;
      cursor: default;
    }
    .partner-logo:hover { border-color: #0F766E; color: #0F766E; box-shadow: 0 2px 8px rgba(15,118,110,0.10); }
    .partner-logo i { font-size: 0.9375rem; color: #94A3B8; transition: color 0.15s ease; }
    .partner-logo:hover i { color: #0F766E; }

    /* ── Stats ────────────────────────────────────────────────────────────── */
    .stats-section {
      background: #fff;
      padding: 4rem 2rem;
      position: relative;
      z-index: 2;
    }
    .stats-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 1.5rem;
    }
    .stat-item {
      text-align: center;
      padding: 2rem 1rem 1.75rem;
      border-radius: 20px;
      border: 1.5px solid #F1F5F9;
      background: #FAFAFA;
      position: relative;
      overflow: hidden;
      transition: all 0.25s ease;
    }
    .stat-item:hover {
      background: #F0FDFA;
      border-color: #99F6E4;
      transform: translateY(-4px);
      box-shadow: 0 8px 32px rgba(15,118,110,0.10);
    }
    .stat-accent {
      height: 3px;
      border-radius: 0 0 3px 3px;
      width: 48px;
      margin: 0 auto 1.25rem;
    }
    .stat-icon {
      width: 48px; height: 48px;
      border-radius: 14px;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.375rem;
      margin: 0 auto 1rem;
    }
    .stat-num {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 2.5rem;
      font-weight: 800;
      line-height: 1;
      margin-bottom: 0.5rem;
      letter-spacing: -0.03em;
    }
    .stat-label { font-size: 0.875rem; color: #64748B; font-weight: 500; line-height: 1.35; }
    @media (max-width: 640px) {
      .stats-grid { grid-template-columns: repeat(2, 1fr); }
    }

    /* ── Specialties ──────────────────────────────────────────────────────── */
    .section { padding: 5rem 2rem; }
    .section-alt { background: #F8FAFC; }
    .section-inner { }
    .section-header { text-align: center; margin-bottom: 3rem; }
    .section-pill {
      display: inline-flex;
      align-items: center;
      gap: 0.375rem;
      padding: 0.3rem 0.875rem;
      background: #CCFBF1;
      color: #0F766E;
      border-radius: 9999px;
      font-size: 0.8rem;
      font-weight: 600;
      letter-spacing: 0.04em;
      text-transform: uppercase;
      margin-bottom: 0.875rem;
    }
    .section-title {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: clamp(1.625rem, 3.5vw, 2.375rem);
      font-weight: 800;
      letter-spacing: -0.03em;
      color: #0F172A;
      margin: 0 0 0.75rem;
    }
    .section-sub {
      font-size: 1.0625rem;
      color: #64748B;
      max-width: 520px;
      margin: 0 auto;
      line-height: 1.65;
    }
    .specialties-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(155px, 1fr));
      gap: 1rem;
    }
    .specialty-chip {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 0.75rem;
      padding: 1.375rem 1rem;
      background: #fff;
      border: 1.5px solid #E2E8F0;
      border-left: 3px solid transparent;
      border-radius: 14px;
      cursor: pointer;
      transition: all 0.2s ease, border-left-color 0.2s ease;
      text-decoration: none;
      color: inherit;
    }
    .specialty-chip:hover {
      border-color: #0F766E;
      border-left-color: var(--chip-color, #0F766E);
      box-shadow: 0 4px 20px rgba(15,118,110,0.12);
      transform: translateY(-3px);
      color: inherit;
    }
    .spec-icon {
      width: 48px; height: 48px;
      border-radius: 12px;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.375rem;
    }
    .spec-name { font-size: 0.875rem; font-weight: 600; color: #1E293B; text-align: center; }
    .spec-count { font-size: 0.75rem; color: #94A3B8; }
    .specialties-footer { text-align: center; margin-top: 2.5rem; }
    .btn-view-all {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.75rem 1.75rem;
      border-radius: 10px;
      border: 1.5px solid #CBD5E1;
      background: #fff;
      color: #475569;
      font-size: 0.9375rem;
      font-weight: 600;
      text-decoration: none;
      transition: all 0.2s ease;
    }
    .btn-view-all:hover { border-color: #0F766E; color: #0F766E; background: #F0FDFA; transform: translateY(-1px); }

    /* ── Steps ────────────────────────────────────────────────────────────── */
    .steps-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 2rem;
      position: relative;
    }
    .steps-grid::before {
      content: '';
      position: absolute;
      top: 36px;
      left: calc(16.67% + 24px);
      right: calc(16.67% + 24px);
      height: 2px;
      background: linear-gradient(90deg, #0F766E, #14B8A6, #0F766E);
      z-index: 0;
    }
    .step-card {
      text-align: center;
      padding: 2rem 1.5rem;
      position: relative;
      z-index: 1;
    }
    .step-num {
      width: 72px; height: 72px;
      border-radius: 50%;
      display: flex; align-items: center; justify-content: center;
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 1.5rem;
      font-weight: 800;
      margin: 0 auto 1.375rem;
      position: relative;
      transition: transform 0.25s cubic-bezier(0.34,1.56,0.64,1);
    }
    .step-card:hover .step-num { transform: scale(1.10); }
    .step-num::before {
      content: '';
      position: absolute; inset: -4px;
      border-radius: 50%;
      background: linear-gradient(135deg, #0F766E, #14B8A6);
      z-index: -1;
      opacity: 0.15;
    }
    .sn-1 { background: linear-gradient(135deg, #0F766E, #14B8A6); color: #fff; box-shadow: 0 8px 24px rgba(15,118,110,0.30); }
    .sn-2 { background: linear-gradient(135deg, #3B82F6, #6366F1); color: #fff; box-shadow: 0 8px 24px rgba(59,130,246,0.30); }
    .sn-3 { background: linear-gradient(135deg, #10B981, #059669); color: #fff; box-shadow: 0 8px 24px rgba(16,185,129,0.30); }
    .step-title {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 1.125rem;
      font-weight: 700;
      color: #0F172A;
      margin-bottom: 0.625rem;
      letter-spacing: -0.01em;
    }
    .step-desc { font-size: 0.9rem; color: #64748B; line-height: 1.6; }
    @media (max-width: 768px) {
      .steps-grid { grid-template-columns: 1fr; gap: 0; }
      .steps-grid::before { display: none; }
    }

    /* ── Platform Preview ─────────────────────────────────────────────────── */
    .preview-section {
      background: linear-gradient(180deg, #F8FAFC 0%, #fff 100%);
      padding: 5rem 2rem;
      overflow: hidden;
    }
    .preview-layout {
      display: grid;
      grid-template-columns: 1fr 1.15fr;
      gap: 4rem;
      align-items: center;
    }
    .preview-bullets { margin-top: 2rem; display: flex; flex-direction: column; gap: 1.25rem; }
    .preview-bullet { display: flex; align-items: flex-start; gap: 1rem; }
    .bullet-icon {
      width: 40px; height: 40px;
      border-radius: 12px;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.125rem;
      flex-shrink: 0;
      margin-top: 2px;
    }
    .bullet-text h4 {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 0.9375rem;
      font-weight: 700;
      color: #0F172A;
      margin: 0 0 0.25rem;
    }
    .bullet-text p { font-size: 0.875rem; color: #64748B; line-height: 1.6; margin: 0; }

    /* Mock UI */
    .mock-ui {
      background: #fff;
      border-radius: 24px;
      box-shadow: 0 20px 60px rgba(0,0,0,0.12), 0 4px 16px rgba(0,0,0,0.06);
      overflow: hidden;
      border: 1.5px solid #E2E8F0;
    }
    .mock-header {
      background: linear-gradient(135deg, #0F172A, #0F766E);
      padding: 1rem 1.25rem;
      display: flex; align-items: center; gap: 0.625rem;
    }
    .mock-dots { display: flex; gap: 6px; }
    .mock-dot { width: 10px; height: 10px; border-radius: 50%; }
    .md-red { background: #EF4444; } .md-yellow { background: #F59E0B; } .md-green { background: #10B981; }
    .mock-title-bar {
      flex: 1;
      background: rgba(255,255,255,0.10);
      border-radius: 6px; height: 28px;
      display: flex; align-items: center;
      padding: 0 0.75rem; gap: 0.375rem;
    }
    .mock-title-bar i { color: rgba(255,255,255,0.50); font-size: 0.75rem; }
    .mock-title-bar span { font-size: 0.75rem; color: rgba(255,255,255,0.65); }
    .mock-body { padding: 1.25rem; }
    .mock-calendar-header {
      display: flex; align-items: center; justify-content: space-between; margin-bottom: 1rem;
    }
    .mock-month { font-family: 'Plus Jakarta Sans', sans-serif; font-size: 0.9375rem; font-weight: 700; color: #0F172A; }
    .mock-nav { display: flex; gap: 0.375rem; }
    .mock-nav-btn {
      width: 28px; height: 28px; border-radius: 6px;
      background: #F1F5F9; border: none;
      display: flex; align-items: center; justify-content: center;
      font-size: 0.75rem; color: #64748B; cursor: default;
    }
    .mock-weekdays { display: grid; grid-template-columns: repeat(7, 1fr); gap: 2px; margin-bottom: 4px; }
    .mock-wd { text-align: center; font-size: 0.6875rem; font-weight: 600; color: #94A3B8; padding: 4px 0; }
    .mock-days { display: grid; grid-template-columns: repeat(7, 1fr); gap: 2px; }
    .mock-day {
      text-align: center; padding: 6px 2px;
      font-size: 0.8125rem; color: #334155; border-radius: 8px; cursor: default;
    }
    .mock-day.empty { color: transparent; }
    .mock-day.today { background: linear-gradient(135deg, #14B8A6, #0F766E); color: #fff; font-weight: 700; }
    .mock-day.slot { background: #F0FDFA; color: #0F766E; font-weight: 600; }
    .mock-day.booked { background: #FEE2E2; color: #DC2626; }
    .mock-slots { margin-top: 1rem; }
    .mock-slots-title { font-size: 0.8125rem; font-weight: 600; color: #64748B; margin-bottom: 0.625rem; }
    .mock-slot-row { display: flex; gap: 0.5rem; flex-wrap: wrap; }
    .mock-slot {
      padding: 0.3125rem 0.75rem; border-radius: 6px;
      font-size: 0.75rem; font-weight: 600;
      border: 1.5px solid #E2E8F0; color: #475569; cursor: default;
    }
    .mock-slot.available { background: #F0FDFA; border-color: #5EEAD4; color: #0F766E; }
    .mock-slot.selected  { background: #0F766E; border-color: #0F766E; color: #fff; }
    .mock-confirm-btn {
      margin-top: 1rem; width: 100%; padding: 0.75rem;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border: none; border-radius: 10px; color: #fff;
      font-size: 0.875rem; font-weight: 700;
      display: flex; align-items: center; justify-content: center; gap: 0.5rem;
      cursor: default; box-shadow: 0 4px 16px rgba(15,118,110,0.30);
    }
    @media (max-width: 900px) {
      .preview-layout { grid-template-columns: 1fr; }
      .mock-ui { max-width: 420px; margin: 0 auto; }
    }

    /* ── Features ─────────────────────────────────────────────────────────── */
    .features-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 1.25rem;
    }
    .feature-card {
      background: #fff;
      border: 1.5px solid #E2E8F0;
      border-radius: 20px;
      padding: 1.75rem;
      display: flex;
      gap: 1.25rem;
      transition: all 0.2s ease;
      position: relative;
      overflow: hidden;
    }
    .feature-card::after {
      content: '';
      position: absolute; inset: 0;
      background: linear-gradient(105deg, transparent 40%, rgba(15,118,110,0.05) 50%, transparent 60%);
      transform: translateX(-100%);
      transition: transform 0.5s ease;
      pointer-events: none;
    }
    .feature-card:hover::after { transform: translateX(100%); }
    .feature-card:hover {
      border-color: #0F766E;
      box-shadow: 0 8px 32px rgba(15,118,110,0.09);
      transform: translateY(-2px);
    }
    .feature-card.featured {
      background: linear-gradient(135deg, #F0FDFA, #CCFBF1);
      border-color: #99F6E4;
      grid-column: span 2;
    }
    .feature-card.featured::before {
      content: '';
      position: absolute; top: -60px; right: -60px;
      width: 200px; height: 200px;
      background: radial-gradient(circle, rgba(20,184,166,0.15), transparent 70%);
      pointer-events: none;
    }
    .feat-icon {
      width: 52px; height: 52px;
      border-radius: 14px;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.375rem; flex-shrink: 0;
    }
    .fi-teal   { background: #CCFBF1; color: #0D9488; }
    .fi-blue   { background: #DBEAFE; color: #1D4ED8; }
    .fi-purple { background: #EDE9FE; color: #6D28D9; }
    .fi-green  { background: #D1FAE5; color: #065F46; }
    .fi-orange { background: #FEF3C7; color: #B45309; }
    .fi-rose   { background: #FFE4E6; color: #BE123C; }
    .fi-dark   { background: #0F766E; color: #fff; }
    .feat-body h3 {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 1.0625rem; font-weight: 700; color: #0F172A;
      margin: 0 0 0.5rem; letter-spacing: -0.01em;
    }
    .feat-body p { font-size: 0.9rem; color: #64748B; line-height: 1.6; margin: 0; }
    .feat-list { margin: 0.75rem 0 0; padding: 0; list-style: none; display: flex; flex-direction: column; gap: 0.375rem; }
    .feat-list li { display: flex; align-items: center; gap: 0.5rem; font-size: 0.875rem; color: #475569; }
    .feat-list li i { color: #0F766E; font-size: 0.875rem; }
    @media (max-width: 768px) {
      .features-grid { grid-template-columns: 1fr; }
      .feature-card.featured { grid-column: span 1; }
    }

    /* ── Testimonials ─────────────────────────────────────────────────────── */
    .rating-summary {
      background: linear-gradient(135deg, #F0FDFA, #CCFBF1);
      border: 1.5px solid #99F6E4;
      border-radius: 20px;
      padding: 2rem 2.5rem;
      display: flex;
      align-items: center;
      gap: 3rem;
      margin-bottom: 2rem;
      flex-wrap: wrap;
    }
    .rating-left { text-align: center; flex-shrink: 0; }
    .rating-big-num {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 3.5rem; font-weight: 900;
      color: #0F766E; line-height: 1; letter-spacing: -0.04em;
    }
    .rating-stars-row { display: flex; gap: 2px; justify-content: center; margin: 0.375rem 0; color: #F59E0B; font-size: 1.125rem; }
    .rating-base { font-size: 0.8125rem; color: #64748B; }
    .rating-bars { flex: 1; min-width: 200px; }
    .rating-bar-row { display: flex; align-items: center; gap: 0.75rem; margin-bottom: 0.5rem; }
    .rating-bar-label { font-size: 0.75rem; color: #64748B; width: 28px; flex-shrink: 0; text-align: right; }
    .rating-bar-track { flex: 1; height: 6px; background: #E2E8F0; border-radius: 9999px; overflow: hidden; }
    .rating-bar-fill { height: 100%; background: linear-gradient(90deg, #14B8A6, #0F766E); border-radius: 9999px; }
    .rating-bar-count { font-size: 0.75rem; color: #94A3B8; width: 36px; flex-shrink: 0; }
    .rating-badge { flex-shrink: 0; display: flex; flex-direction: column; align-items: center; gap: 0.375rem; }
    .rating-badge-icon {
      width: 56px; height: 56px; border-radius: 16px;
      background: #0F766E;
      display: flex; align-items: center; justify-content: center;
      font-size: 1.5rem; color: #fff;
      box-shadow: 0 8px 24px rgba(15,118,110,0.30);
    }
    .rating-badge-text { font-size: 0.75rem; font-weight: 600; color: #0F766E; text-align: center; }
    @media (max-width: 640px) {
      .rating-summary { flex-direction: column; gap: 1.5rem; align-items: flex-start; padding: 1.5rem; }
    }

    .testimonials-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 1.25rem;
    }
    .testi-card {
      background: #fff;
      border: 1.5px solid #E2E8F0;
      border-radius: 20px;
      padding: 1.625rem;
      display: flex; flex-direction: column; gap: 1rem;
      transition: all 0.2s ease;
    }
    .testi-card:hover { box-shadow: 0 8px 32px rgba(0,0,0,0.08); transform: translateY(-3px); }
    .testi-stars { display: flex; gap: 2px; color: #F59E0B; font-size: 0.875rem; }
    .testi-text { font-size: 0.9375rem; color: #334155; line-height: 1.65; flex: 1; }
    .testi-text::before { content: '"'; font-size: 2rem; color: #0F766E; line-height: 0; vertical-align: -0.5rem; margin-right: 2px; font-family: Georgia, serif; }
    .testi-author { display: flex; align-items: center; gap: 0.75rem; }
    .testi-avatar {
      width: 40px; height: 40px; border-radius: 50%;
      display: flex; align-items: center; justify-content: center;
      font-weight: 700; font-size: 0.9375rem; color: #fff; flex-shrink: 0;
    }
    .av-1 { background: linear-gradient(135deg, #0F766E, #14B8A6); }
    .av-2 { background: linear-gradient(135deg, #6366F1, #8B5CF6); }
    .av-3 { background: linear-gradient(135deg, #0EA5E9, #2563EB); }
    .testi-name { font-weight: 600; font-size: 0.9rem; color: #0F172A; }
    .testi-meta { font-size: 0.8rem; color: #94A3B8; }
    @media (max-width: 900px) {
      .testimonials-grid { grid-template-columns: 1fr; max-width: 480px; margin: 0 auto; }
    }

    /* ── Doctor CTA ───────────────────────────────────────────────────────── */
    .doctor-cta {
      background: linear-gradient(135deg, #0F172A 0%, #0F766E 100%);
      padding: 5rem 2rem;
      position: relative;
      overflow: hidden;
    }
    .doctor-cta::before {
      content: '';
      position: absolute; inset: 0;
      background-image: linear-gradient(rgba(255,255,255,0.02) 1px, transparent 1px),
                        linear-gradient(90deg, rgba(255,255,255,0.02) 1px, transparent 1px);
      background-size: 50px 50px;
    }
    .cta-inner {
      display: flex; align-items: center; gap: 3rem;
      position: relative; z-index: 1;
    }
    .cta-text { flex: 1; }
    .cta-title {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: clamp(1.75rem, 3.5vw, 2.5rem);
      font-weight: 800; color: #fff; letter-spacing: -0.03em;
      margin: 0 0 0.875rem; line-height: 1.15;
    }
    .cta-sub { font-size: 1.0625rem; color: rgba(255,255,255,0.65); line-height: 1.6; margin: 0; max-width: 520px; }
    .cta-perks { display: flex; flex-wrap: wrap; gap: 0.75rem; margin-top: 1.5rem; }
    .cta-perk { display: flex; align-items: center; gap: 0.375rem; font-size: 0.875rem; color: rgba(255,255,255,0.75); }
    .cta-perk i { color: #34D399; }
    .cta-actions { display: flex; flex-direction: column; gap: 0.75rem; flex-shrink: 0; }
    .btn-cta-white {
      display: flex; align-items: center; justify-content: center; gap: 0.5rem;
      padding: 0.875rem 2rem; background: #fff; border: none; border-radius: 10px;
      color: #0F766E; font-size: 1rem; font-weight: 700; text-decoration: none;
      cursor: pointer; white-space: nowrap; transition: all 0.2s ease;
      box-shadow: 0 4px 20px rgba(0,0,0,0.20);
    }
    .btn-cta-white:hover { transform: translateY(-2px); box-shadow: 0 8px 28px rgba(0,0,0,0.28); color: #0F766E; }
    .btn-cta-outline {
      display: flex; align-items: center; justify-content: center; gap: 0.5rem;
      padding: 0.875rem 2rem; background: transparent;
      border: 1.5px solid rgba(255,255,255,0.35); border-radius: 10px;
      color: rgba(255,255,255,0.85); font-size: 0.9375rem; font-weight: 500;
      text-decoration: none; cursor: pointer; white-space: nowrap; transition: all 0.2s ease;
    }
    .btn-cta-outline:hover { border-color: rgba(255,255,255,0.70); color: #fff; background: rgba(255,255,255,0.08); }
    @media (max-width: 768px) {
      .cta-inner { flex-direction: column; text-align: center; gap: 2rem; }
      .cta-perks { justify-content: center; }
      .cta-actions { width: 100%; }
    }

    /* ── Newsletter ───────────────────────────────────────────────────────── */
    .newsletter-section {
      background: linear-gradient(135deg, #0F766E 0%, #134E4A 100%);
      padding: 4.5rem 2rem;
      position: relative;
      overflow: hidden;
    }
    .newsletter-section::before {
      content: '';
      position: absolute; inset: 0;
      background-image:
        linear-gradient(rgba(255,255,255,0.03) 1px, transparent 1px),
        linear-gradient(90deg, rgba(255,255,255,0.03) 1px, transparent 1px);
      background-size: 40px 40px;
      pointer-events: none;
    }
    .newsletter-inner {
      max-width: 560px; margin: 0 auto;
      text-align: center; position: relative; z-index: 1;
    }
    .newsletter-icon {
      width: 56px; height: 56px; border-radius: 16px;
      background: rgba(255,255,255,0.15);
      border: 1.5px solid rgba(255,255,255,0.25);
      display: flex; align-items: center; justify-content: center;
      font-size: 1.5rem; color: #fff;
      margin: 0 auto 1.25rem;
    }
    .newsletter-title {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: clamp(1.375rem, 3vw, 1.875rem);
      font-weight: 800; color: #fff; letter-spacing: -0.02em;
      margin: 0 0 0.625rem;
    }
    .newsletter-sub { font-size: 0.9375rem; color: rgba(255,255,255,0.70); line-height: 1.6; margin: 0 0 1.75rem; }
    .newsletter-form {
      display: flex; gap: 0.5rem;
      max-width: 440px; margin: 0 auto 0.875rem;
    }
    .newsletter-input {
      flex: 1; padding: 0.8125rem 1.125rem;
      background: rgba(255,255,255,0.10);
      border: 1.5px solid rgba(255,255,255,0.25);
      border-radius: 10px; color: #fff;
      font-size: 0.9375rem; outline: none;
      transition: border-color 0.15s ease;
    }
    .newsletter-input::placeholder { color: rgba(255,255,255,0.45); }
    .newsletter-input:focus { border-color: rgba(255,255,255,0.60); background: rgba(255,255,255,0.15); }
    .btn-newsletter {
      padding: 0.8125rem 1.5rem; border-radius: 10px;
      background: #fff; border: none; color: #0F766E;
      font-size: 0.9375rem; font-weight: 700; cursor: pointer;
      white-space: nowrap; transition: all 0.15s ease;
      box-shadow: 0 4px 16px rgba(0,0,0,0.15);
    }
    .btn-newsletter:hover { transform: translateY(-1px); box-shadow: 0 6px 20px rgba(0,0,0,0.22); }
    .newsletter-privacy {
      font-size: 0.75rem; color: rgba(255,255,255,0.45);
      display: flex; align-items: center; justify-content: center; gap: 0.375rem;
    }
    @media (max-width: 480px) { .newsletter-form { flex-direction: column; } }

    /* ── Footer ───────────────────────────────────────────────────────────── */
    .lp-footer {
      background: #0F172A;
      padding: 4rem 2rem 2rem;
      color: rgba(255,255,255,0.60);
    }
    .footer-inner { }
    .footer-top {
      display: grid;
      grid-template-columns: 1.5fr repeat(3, 1fr);
      gap: 3rem;
      padding-bottom: 3rem;
      border-bottom: 1px solid rgba(255,255,255,0.08);
    }
    .footer-brand-block .brand { color: #fff; margin-bottom: 0.875rem; }
    .footer-brand-block p { font-size: 0.875rem; line-height: 1.65; max-width: 260px; }
    .social-links { display: flex; gap: 0.625rem; margin-top: 1.25rem; }
    .social-btn {
      width: 34px; height: 34px; border-radius: 8px;
      background: rgba(255,255,255,0.07);
      border: 1px solid rgba(255,255,255,0.10);
      display: flex; align-items: center; justify-content: center;
      color: rgba(255,255,255,0.55);
      font-size: 0.875rem; text-decoration: none;
      transition: all 0.15s ease, transform 0.15s cubic-bezier(0.34,1.56,0.64,1);
    }
    .social-btn:hover { background: rgba(15,118,110,0.30); border-color: rgba(15,118,110,0.50); color: #5EEAD4; transform: scale(1.15); }
    .footer-col h4 {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 0.875rem; font-weight: 700; color: #fff;
      margin: 0 0 1rem; letter-spacing: 0.02em;
    }
    .footer-links { list-style: none; padding: 0; margin: 0; display: flex; flex-direction: column; gap: 0.5rem; }
    .footer-links a { color: rgba(255,255,255,0.55); text-decoration: none; font-size: 0.875rem; transition: color 0.15s ease; }
    .footer-links a:hover { color: #5EEAD4; }
    .footer-bottom {
      display: flex; align-items: center; justify-content: space-between;
      padding-top: 1.75rem; font-size: 0.8125rem;
    }
    .footer-bottom a { color: rgba(255,255,255,0.55); text-decoration: none; }
    .footer-bottom a:hover { color: #5EEAD4; }
    .footer-legal { display: flex; gap: 1.5rem; }
    @media (max-width: 768px) {
      .footer-top { grid-template-columns: 1fr 1fr; gap: 2rem; }
      .footer-bottom { flex-direction: column; gap: 1rem; text-align: center; }
    }
    @media (max-width: 480px) { .footer-top { grid-template-columns: 1fr; } }

    /* ── FAQ ─────────────────────────────────────────────────────────────── */
    .faq-section {
      background: #F8FAFC;
      padding: 5rem 2rem;
    }
    .faq-inner {
      max-width: 760px;
      margin: 0 auto;
    }
    .faq-inner .section-header { text-align: center; }
    .faq-list {
      display: flex;
      flex-direction: column;
      gap: 0;
      border: 1.5px solid #E2E8F0;
      border-radius: 20px;
      overflow: hidden;
    }
    .faq-item {
      border-bottom: 1px solid #E2E8F0;
      cursor: pointer;
      transition: background 0.15s ease;
    }
    .faq-item:last-child { border-bottom: none; }
    .faq-item:hover { background: #FAFAFA; }
    .faq-item.open { background: #F0FDFA; }
    .faq-q-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 1.25rem 1.5rem;
      gap: 1rem;
      user-select: none;
    }
    .faq-q {
      font-family: 'Plus Jakarta Sans', sans-serif;
      font-size: 1rem;
      font-weight: 600;
      color: #0F172A;
      line-height: 1.4;
    }
    .faq-item.open .faq-q { color: #0F766E; }
    .faq-toggle {
      width: 28px; height: 28px;
      border-radius: 8px;
      background: #F1F5F9;
      display: flex; align-items: center; justify-content: center;
      flex-shrink: 0;
      font-size: 1rem; color: #64748B;
      transition: all 0.25s ease;
    }
    .faq-item.open .faq-toggle { background: #0F766E; color: #fff; transform: rotate(45deg); }
    .faq-a {
      padding: 0 1.5rem;
      max-height: 0;
      overflow: hidden;
      font-size: 0.9375rem;
      color: #475569;
      line-height: 1.7;
      transition: max-height 0.35s cubic-bezier(0.4,0,0.2,1),
                  padding   0.35s ease;
    }
    .faq-item.open .faq-a {
      max-height: 300px;
      padding: 0 1.5rem 1.25rem;
    }

    /* ── Sticky mobile CTA ────────────────────────────────────────────────── */
    .sticky-mobile-cta {
      display: none;
      position: fixed;
      bottom: 0; left: 0; right: 0;
      z-index: 997;
      padding: 0.875rem 1.25rem;
      background: rgba(255,255,255,0.97);
      backdrop-filter: blur(12px);
      border-top: 1px solid #E2E8F0;
      box-shadow: 0 -4px 20px rgba(0,0,0,0.08);
      transform: translateY(100%);
      transition: transform 0.35s cubic-bezier(0.4,0,0.2,1);
    }
    .sticky-mobile-cta.visible { transform: translateY(0); }
    .sticky-cta-btn {
      display: flex; align-items: center; justify-content: center; gap: 0.5rem;
      width: 100%; padding: 0.875rem 1.5rem;
      background: linear-gradient(135deg, #14B8A6, #0F766E);
      border: none; border-radius: 12px; color: #fff;
      font-size: 1rem; font-weight: 700; text-decoration: none;
      box-shadow: 0 4px 16px rgba(15,118,110,0.35);
      transition: transform 0.15s ease, box-shadow 0.15s ease;
    }
    .sticky-cta-btn:hover { transform: translateY(-1px); box-shadow: 0 6px 20px rgba(15,118,110,0.45); color: #fff; }
    @media (max-width: 768px) { .sticky-mobile-cta { display: block; } }

    /* ── Dark mode ───────────────────────────────────────────────────────────── */
    :host-context([data-theme="dark"]) {
      :host { color: var(--dc-text); }
      /* Scrolled navbar */
      .lp-nav.scrolled {
        background: rgba(30,41,59,0.97);
        border-bottom-color: var(--dc-border);
        .nav-brand { color: var(--dc-primary-light); }
        .nav-link-item { color: var(--dc-text-muted); &:hover { color: var(--dc-text); background: var(--dc-surface-alt); } }
        .btn-nav-ghost { border-color: var(--dc-border); color: var(--dc-text-secondary); &:hover { background: var(--dc-surface-alt); color: var(--dc-primary-light); } }
        .btn-nav-solid { background: var(--dc-primary); color: #fff; &:hover { background: var(--dc-primary-dark); } }
        .nav-hamburger { background: var(--dc-surface-alt); border-color: var(--dc-border); }
        .hamburger-line { background: var(--dc-text-secondary); }
      }
      .mobile-drawer.scrolled-nav {
        background: rgba(30,41,59,0.98);
        border-bottom-color: var(--dc-border);
        .drawer-link { color: var(--dc-text-muted); &:hover { background: var(--dc-surface-alt); color: var(--dc-text); } }
        .drawer-link i { color: var(--dc-primary-light); }
        .drawer-divider { background: var(--dc-border); }
        .btn-drawer-ghost { border-color: var(--dc-border); color: var(--dc-text-secondary); &:hover { background: var(--dc-surface-alt); } }
      }
      /* Partners strip */
      .partners-strip { background: var(--dc-surface-alt); border-bottom-color: var(--dc-border); }
      .partner-logo { background: var(--dc-surface); border-color: var(--dc-border); color: var(--dc-text-secondary); i { color: var(--dc-text-disabled); } &:hover { border-color: var(--dc-primary-light); color: var(--dc-primary-light); i { color: var(--dc-primary-light); } } }
      /* Stats section */
      .stats-section { background: var(--dc-surface); }
      .stat-item { background: var(--dc-surface-alt); border-color: var(--dc-border); &:hover { background: rgba(20,184,166,0.08); border-color: rgba(20,184,166,0.3); } }
      .stat-label { color: var(--dc-text-muted); }
      /* Section text */
      .section-title { color: var(--dc-text); }
      .section-sub { color: var(--dc-text-muted); }
      .section-alt { background: var(--dc-surface-alt); }
      /* Specialties */
      .specialty-chip { background: var(--dc-surface); border-color: var(--dc-border); color: var(--dc-text); &:hover { border-color: var(--dc-primary-light); color: var(--dc-text); } }
      .spec-name { color: var(--dc-text); }
      .spec-count { color: var(--dc-text-disabled); }
      .btn-view-all { background: var(--dc-surface); border-color: var(--dc-border); color: var(--dc-text-secondary); &:hover { border-color: var(--dc-primary-light); color: var(--dc-primary-light); background: rgba(20,184,166,0.08); } }
      /* Steps */
      .step-title { color: var(--dc-text); }
      .step-desc { color: var(--dc-text-muted); }
      /* Preview section */
      .preview-section { background: var(--dc-surface-alt); }
      .bullet-text { h4 { color: var(--dc-text); } p { color: var(--dc-text-muted); } }
      .mock-ui { background: var(--dc-surface); border-color: var(--dc-border); }
      .mock-month { color: var(--dc-text); }
      .mock-nav-btn { background: var(--dc-surface-alt); color: var(--dc-text-muted); }
      .mock-day { color: var(--dc-text-secondary); }
      .mock-slot { background: var(--dc-surface-alt); border-color: var(--dc-border); color: var(--dc-text-secondary); }
      /* Features */
      .feature-card { background: var(--dc-surface); border-color: var(--dc-border); }
      .feature-card.featured { background: linear-gradient(135deg, rgba(20,184,166,0.1), rgba(20,184,166,0.05)); border-color: rgba(20,184,166,0.25); }
      .feat-body { h3 { color: var(--dc-text); } p { color: var(--dc-text-muted); } }
      .feat-list { li { color: var(--dc-text-secondary); } }
      .fi-teal   { background: rgba(20,184,166,0.15);  color: #5EEAD4; }
      .fi-blue   { background: rgba(59,130,246,0.15);  color: #93C5FD; }
      .fi-purple { background: rgba(139,92,246,0.15);  color: #C4B5FD; }
      .fi-green  { background: rgba(16,185,129,0.15);  color: #6EE7B7; }
      .fi-orange { background: rgba(245,158,11,0.15);  color: #FCD34D; }
      .fi-rose   { background: rgba(239,68,68,0.15);   color: #FDA4AF; }
      /* Testimonials */
      .rating-summary { background: rgba(20,184,166,0.08); border-color: rgba(20,184,166,0.2); }
      .rating-bar-track { background: var(--dc-border); }
      .testi-card { background: var(--dc-surface); border-color: var(--dc-border); }
      .testi-text { color: var(--dc-text-secondary); }
      .testi-name { color: var(--dc-text); }
      .testi-meta { color: var(--dc-text-disabled); }
      /* FAQ */
      .faq-section { background: var(--dc-surface-alt); }
      .faq-list { border-color: var(--dc-border); }
      .faq-item { border-bottom-color: var(--dc-border); &:hover { background: var(--dc-surface-raised); } &.open { background: rgba(20,184,166,0.08); } }
      .faq-q { color: var(--dc-text); }
      .faq-a { color: var(--dc-text-muted); }
      .faq-toggle { background: var(--dc-surface-raised); color: var(--dc-text-muted); }
      /* Sticky mobile CTA */
      .sticky-mobile-cta { background: rgba(30,41,59,0.97); border-top-color: var(--dc-border); }
      /* Search bar in hero */
      .search-bar-row { background: var(--dc-surface); }
      .sf { border-right-color: var(--dc-border); border-bottom-color: var(--dc-border); }
      .sf-icon { color: var(--dc-text-disabled); }
      .sf-input { color: var(--dc-text); &::placeholder { color: var(--dc-text-disabled); } }
      .sf-select { color: var(--dc-text); }
    }
  `],
  template: `
    <!-- ── Skip to content ────────────────────────────────────────────────── -->
    <a class="skip-link" href="#main-content">Aller au contenu principal</a>

    <!-- ── Navbar ─────────────────────────────────────────────────────────── -->
    <nav class="lp-nav" [class.scrolled]="scrolled()" role="navigation" aria-label="Navigation principale">
      <a class="nav-brand" routerLink="/" aria-label="DoctorConnect — Accueil">
        <span class="brand-icon"><i class="bi bi-heart-pulse-fill" aria-hidden="true"></i></span>
        DoctorConnect
      </a>
      <div class="nav-links" role="menubar">
        <a class="nav-link-item" routerLink="/doctors" role="menuitem">Trouver un médecin</a>
        
        <a class="nav-link-item" href="#how-it-works" role="menuitem">Comment ça marche</a>
        <a class="nav-link-item" href="#specialties" role="menuitem">Spécialités</a>
      </div>
      <div class="nav-actions">
        <a class="btn-nav-ghost" routerLink="/auth/login">Connexion</a>
        <a class="btn-nav-solid" routerLink="/auth/register">S'inscrire gratuitement</a>
      </div>
      <button
        class="nav-hamburger"
        [class.open]="mobileMenuOpen()"
        (click)="toggleMobileMenu()"
        [attr.aria-expanded]="mobileMenuOpen()"
        aria-controls="mobile-drawer"
        aria-label="Ouvrir le menu de navigation">
        <span class="hamburger-line"></span>
        <span class="hamburger-line"></span>
        <span class="hamburger-line"></span>
      </button>
    </nav>

    <!-- ── Mobile drawer ──────────────────────────────────────────────────── -->
    <div
      class="mobile-drawer"
      id="mobile-drawer"
      [class.open]="mobileMenuOpen()"
      [class.scrolled-nav]="scrolled()"
      role="dialog"
      aria-label="Menu de navigation mobile">
      <div class="drawer-inner">
        <a class="drawer-link" routerLink="/doctors" (click)="closeMobileMenu()">
          <i class="bi bi-search-heart" aria-hidden="true"></i>
          Trouver un médecin
        </a>
        <a class="drawer-link" href="#how-it-works" (click)="closeMobileMenu()">
          <i class="bi bi-lightning-charge-fill" aria-hidden="true"></i>
          Comment ça marche
        </a>
        <a class="drawer-link" href="#specialties" (click)="closeMobileMenu()">
          <i class="bi bi-grid-3x3-gap-fill" aria-hidden="true"></i>
          Spécialités
        </a>
        <div class="drawer-divider"></div>
        <div class="drawer-actions">
          <a class="btn-drawer-ghost" routerLink="/auth/login" (click)="closeMobileMenu()">
            <i class="bi bi-box-arrow-in-right" aria-hidden="true"></i>
            Connexion
          </a>
          <a class="btn-drawer-solid" routerLink="/auth/register" (click)="closeMobileMenu()">
            <i class="bi bi-person-plus-fill" aria-hidden="true"></i>
            S'inscrire gratuitement
          </a>
        </div>
      </div>
    </div>

    <!-- ── Hero ───────────────────────────────────────────────────────────── -->
    <section class="hero" id="main-content">
      <div class="blob blob-1" aria-hidden="true"></div>
      <div class="blob blob-2" aria-hidden="true"></div>
      <div class="blob blob-3" aria-hidden="true"></div>

      <div class="hero-inner">
        <div class="hero-left">
          <div class="hero-pill">
            <span class="pill-dot" aria-hidden="true"></span>
            Disponible 24h/24, 7j/7 en Tunisie
            <span class="pill-badge"><i class="bi bi-patch-check-fill" aria-hidden="true"></i> Vérifié</span>
          </div>

          <h1 class="hero-title">
            Votre santé,<br>
            <span class="accent">simplifiée.</span>
          </h1>

          <p class="hero-sub">
            Trouvez le médecin qu'il vous faut, consultez les disponibilités
            en temps réel et réservez votre rendez-vous en moins de 60 secondes.
          </p>

          <div class="hero-search-box" role="search">
            <div class="search-field">
              <i class="bi bi-search" aria-hidden="true"></i>
              <input type="text" #searchInput placeholder="Médecin, clinique, spécialité…"
                aria-label="Rechercher un médecin ou une spécialité"
                (keydown.enter)="goToSearch(searchInput.value, citySelect.value)" />
              <div class="search-kbd" aria-hidden="true">
                <span class="kbd">⌘</span>
                <span class="kbd">K</span>
              </div>
            </div>
            <div class="search-select">
              <i class="bi bi-geo-alt" aria-hidden="true"></i>
              <select #citySelect aria-label="Choisir une ville">
                <option value="">Toutes les villes</option>
                <option value="Tunis">Tunis</option>
                <option value="Sfax">Sfax</option>
                <option value="Sousse">Sousse</option>
                <option value="Bizerte">Bizerte</option>
                <option value="Gabès">Gabès</option>
              </select>
            </div>
            <button class="btn-search" (click)="goToSearch(searchInput.value, citySelect.value)" aria-label="Lancer la recherche">
              <i class="bi bi-search" aria-hidden="true"></i>
              Rechercher
            </button>
          </div>

          <div class="hero-ctas">
            <a class="btn-hero-primary" routerLink="/auth/register">
              <i class="bi bi-calendar-plus-fill" aria-hidden="true"></i>
              Prendre un rendez-vous
            </a>
            <a class="btn-hero-ghost" href="#how-it-works">
              <i class="bi bi-play-circle" aria-hidden="true"></i>
              Comment ça marche ?
            </a>
          </div>

          <div class="hero-trust">
            <div class="trust-avatars" aria-hidden="true">
              <div class="trust-avatar ta-1">A</div>
              <div class="trust-avatar ta-2">S</div>
              <div class="trust-avatar ta-3">M</div>
              <div class="trust-avatar ta-4">L</div>
            </div>
            <div class="trust-text">
              <strong>+50 000 patients</strong> nous font confiance<br>
              Note moyenne <strong>4.8 / 5</strong> ⭐
            </div>
          </div>

          <!-- Mobile mini-stats (visible ≤992px) -->
          <div class="hero-mini-stats" aria-hidden="true">
            <div class="mini-stat">
              <div class="mini-stat-num">500+</div>
              <div class="mini-stat-label">Médecins</div>
            </div>
            <div class="mini-stat-divider"></div>
            <div class="mini-stat">
              <div class="mini-stat-num">50K+</div>
              <div class="mini-stat-label">Patients</div>
            </div>
            <div class="mini-stat-divider"></div>
            <div class="mini-stat">
              <div class="mini-stat-num">4.8★</div>
              <div class="mini-stat-label">Note moy.</div>
            </div>
          </div>
        </div>

        <!-- Right cards (desktop only) -->
        <div class="hero-right" aria-hidden="true">
          <div class="float-card">
            <div class="card-row">
              <div class="card-icon ic-teal"><i class="bi bi-calendar-check-fill"></i></div>
              <div class="card-info">
                <div class="card-label">Prochain rendez-vous</div>
                <div class="card-value">Dr. Mehdi Trabelsi</div>
                <div class="card-sub">Cardiologue • Demain 10h00</div>
              </div>
              <span class="card-badge badge-green">Confirmé</span>
            </div>
          </div>

          <div class="float-card">
            <div class="card-row">
              <div class="card-icon ic-blue"><i class="bi bi-person-check-fill"></i></div>
              <div class="card-info">
                <div class="card-label">Dr. Sonia Mansouri</div>
                <div class="card-value">Pédiatre • 4.9 ⭐</div>
                <div class="card-sub">Disponible aujourd'hui dès 14h</div>
              </div>
              <span class="card-badge badge-blue">Dispo</span>
            </div>
          </div>

          <div style="display:flex; gap:0.75rem;">
            <div class="float-card-small" style="flex:1">
              <div class="mini-icon ic-green"><i class="bi bi-shield-check"></i></div>
              <div>
                <div class="mini-text">Données chiffrées</div>
                <div class="mini-sub">Certifié RGPD</div>
              </div>
              <i class="bi bi-check-circle-fill mini-check"></i>
            </div>
            <div class="float-card-small" style="flex:1">
              <div class="mini-icon ic-purple"><i class="bi bi-camera-video-fill"></i></div>
              <div>
                <div class="mini-text">Téléconsultation</div>
                <div class="mini-sub">HD sécurisée</div>
              </div>
              <i class="bi bi-check-circle-fill mini-check"></i>
            </div>
          </div>

          <div class="float-card">
            <div class="card-row">
              <div class="card-icon ic-green"><i class="bi bi-activity"></i></div>
              <div class="card-info">
                <div class="card-label">Rappels automatiques</div>
                <div class="card-value">RDV dans 2h — Centre Carthage</div>
                <div class="card-sub">SMS envoyé · Il y a 5 min</div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <svg class="hero-wave" viewBox="0 0 1440 60" fill="none" preserveAspectRatio="none" aria-hidden="true">
        <path d="M0 60L1440 60L1440 20C1200 60 960 0 720 20C480 40 240 0 0 20L0 60Z" fill="white"/>
      </svg>
    </section>

    <!-- ── Trusted Partners ────────────────────────────────────────────────── -->
    <div class="partners-strip animate-on-scroll" style="--delay:0">
      <div class="partners-inner">
        <span class="partners-label">Ils nous font confiance</span>
        <div class="partner-logos">
          <span class="partner-logo"><i class="bi bi-hospital" aria-hidden="true"></i> Clinique Carthage</span>
          <span class="partner-logo"><i class="bi bi-building-fill-cross" aria-hidden="true"></i> CHU Tunis</span>
          <span class="partner-logo"><i class="bi bi-hospital-fill" aria-hidden="true"></i> Polyclinique Mrezgua</span>
          <span class="partner-logo"><i class="bi bi-heart-pulse" aria-hidden="true"></i> Centre Médical Sfax</span>
          <span class="partner-logo"><i class="bi bi-clipboard2-pulse" aria-hidden="true"></i> Clinique Hannibal</span>
        </div>
      </div>
    </div>

    <!-- ── Stats ──────────────────────────────────────────────────────────── -->
    <section class="stats-section" aria-label="Chiffres clés">
      <div class="stats-grid">
        <div class="stat-item animate-on-scroll" style="--delay:0">
          <div class="stat-accent" style="background: linear-gradient(90deg, #0F766E, #14B8A6)" aria-hidden="true"></div>
          <div class="stat-icon" style="background:#CCFBF1; color:#0F766E" aria-hidden="true">
            <i class="bi bi-person-check-fill"></i>
          </div>
          <div class="stat-num" data-count="doctors" style="color:#0F766E">500+</div>
          <div class="stat-label">Médecins vérifiés</div>
        </div>
        <div class="stat-item animate-on-scroll" style="--delay:100">
          <div class="stat-accent" style="background: linear-gradient(90deg, #3B82F6, #6366F1)" aria-hidden="true"></div>
          <div class="stat-icon" style="background:#DBEAFE; color:#2563EB" aria-hidden="true">
            <i class="bi bi-people-fill"></i>
          </div>
          <div class="stat-num" data-count="patients" style="color:#2563EB">50K+</div>
          <div class="stat-label">Patients satisfaits</div>
        </div>
        <div class="stat-item animate-on-scroll" style="--delay:200">
          <div class="stat-accent" style="background: linear-gradient(90deg, #8B5CF6, #7C3AED)" aria-hidden="true"></div>
          <div class="stat-icon" style="background:#EDE9FE; color:#6D28D9" aria-hidden="true">
            <i class="bi bi-grid-3x3-gap-fill"></i>
          </div>
          <div class="stat-num" data-count="specialties" style="color:#7C3AED">40+</div>
          <div class="stat-label">Spécialités médicales</div>
        </div>
        <div class="stat-item animate-on-scroll" style="--delay:300">
          <div class="stat-accent" style="background: linear-gradient(90deg, #10B981, #059669)" aria-hidden="true"></div>
          <div class="stat-icon" style="background:#D1FAE5; color:#065F46" aria-hidden="true">
            <i class="bi bi-geo-alt-fill"></i>
          </div>
          <div class="stat-num" data-count="governorates" style="color:#059669">24</div>
          <div class="stat-label">Gouvernorats couverts</div>
        </div>
      </div>
    </section>

    <!-- ── Specialties ─────────────────────────────────────────────────────── -->
    <section class="section section-alt" id="specialties" aria-labelledby="specialties-title">
      <div class="section-inner">
        <div class="section-header animate-on-scroll" style="--delay:0">
          <div class="section-pill"><i class="bi bi-grid-3x3-gap-fill" aria-hidden="true"></i> Spécialités</div>
          <h2 class="section-title" id="specialties-title">Toutes les spécialités à portée de main</h2>
          <p class="section-sub">Des centaines de médecins spécialistes disponibles dans toute la Tunisie.</p>
        </div>
        <div class="specialties-grid">
          @for (s of specialties(); track s.name; let i = $index) {
            <a
              class="specialty-chip animate-on-scroll"
              [style.--delay]="i * 55"
              [style.--chip-color]="s.color"
              routerLink="/doctors"
              [queryParams]="{ specialty: s.code }">
              <div class="spec-icon" [style.background]="s.bg" [style.color]="s.color">
                <i [class]="'bi bi-' + s.icon" aria-hidden="true"></i>
              </div>
              <span class="spec-name">{{ s.name }}</span>
              <span class="spec-count">{{ s.count }} médecins</span>
            </a>
          }
        </div>
        <div class="specialties-footer animate-on-scroll" style="--delay:750">
          <a class="btn-view-all" routerLink="/doctors">
            <i class="bi bi-grid-3x3-gap" aria-hidden="true"></i>
            Voir toutes les spécialités
            <i class="bi bi-arrow-right" aria-hidden="true"></i>
          </a>
        </div>
      </div>
    </section>

    <!-- ── How it works ────────────────────────────────────────────────────── -->
    <section class="section" id="how-it-works" aria-labelledby="steps-title">
      <div class="section-inner">
        <div class="section-header animate-on-scroll" style="--delay:0">
          <div class="section-pill"><i class="bi bi-lightning-charge-fill" aria-hidden="true"></i> Simple & Rapide</div>
          <h2 class="section-title" id="steps-title">Réservez en 3 étapes</h2>
          <p class="section-sub">Moins d'une minute pour prendre rendez-vous avec le médecin de votre choix.</p>
        </div>
        <div class="steps-grid">
          <div class="step-card animate-on-scroll" style="--delay:100">
            <div class="step-num sn-1" aria-hidden="true">
              <i class="bi bi-search-heart" style="font-size:1.5rem"></i>
            </div>
            <div class="step-title">Trouvez votre médecin</div>
            <p class="step-desc">Filtrez par spécialité, ville, note ou disponibilité. Consultez les profils, avis patients et tarifs.</p>
          </div>
          <div class="step-card animate-on-scroll" style="--delay:200">
            <div class="step-num sn-2" aria-hidden="true">
              <i class="bi bi-calendar2-check" style="font-size:1.5rem"></i>
            </div>
            <div class="step-title">Choisissez un créneau</div>
            <p class="step-desc">Visualisez le planning en temps réel et sélectionnez le créneau qui vous convient le mieux.</p>
          </div>
          <div class="step-card animate-on-scroll" style="--delay:300">
            <div class="step-num sn-3" aria-hidden="true">
              <i class="bi bi-patch-check-fill" style="font-size:1.5rem"></i>
            </div>
            <div class="step-title">Confirmé instantanément</div>
            <p class="step-desc">Recevez votre confirmation par SMS et email. Un rappel automatique vous sera envoyé la veille.</p>
          </div>
        </div>
      </div>
    </section>

    <!-- ── Platform Preview ────────────────────────────────────────────────── -->
    <section class="preview-section" aria-labelledby="preview-title">
      <div class="preview-layout section-inner">

        <div class="preview-content animate-on-scroll" style="--delay:0">
          <div class="section-header" style="text-align:left; margin-bottom:1.75rem">
            <div class="section-pill"><i class="bi bi-layout-text-window-reverse" aria-hidden="true"></i> Plateforme</div>
            <h2 class="section-title" id="preview-title">Une interface pensée pour vous</h2>
            <p class="section-sub" style="margin:0; max-width:none">
              Réservez, gérez et suivez vos rendez-vous depuis n'importe quel appareil.
            </p>
          </div>
          <div class="preview-bullets">
            <div class="preview-bullet">
              <div class="bullet-icon fi-teal"><i class="bi bi-calendar2-check" aria-hidden="true"></i></div>
              <div class="bullet-text">
                <h4>Calendrier en temps réel</h4>
                <p>Visualisez les créneaux disponibles instantanément, sans attendre de rappel téléphonique.</p>
              </div>
            </div>
            <div class="preview-bullet">
              <div class="bullet-icon fi-blue"><i class="bi bi-bell-fill" aria-hidden="true"></i></div>
              <div class="bullet-text">
                <h4>Rappels automatiques</h4>
                <p>SMS et notifications push 24h et 2h avant votre consultation. Ne ratez plus jamais un rendez-vous.</p>
              </div>
            </div>
            <div class="preview-bullet">
              <div class="bullet-icon fi-purple"><i class="bi bi-shield-lock-fill" aria-hidden="true"></i></div>
              <div class="bullet-text">
                <h4>Données 100% sécurisées</h4>
                <p>Chiffrement AES-256, hébergement en Tunisie, conformité RGPD totale.</p>
              </div>
            </div>
          </div>
        </div>

        <div class="animate-on-scroll" style="--delay:200">
          <div class="mock-ui" role="img" aria-label="Aperçu de l'interface de réservation DoctorConnect">
            <div class="mock-header">
              <div class="mock-dots" aria-hidden="true">
                <div class="mock-dot md-red"></div>
                <div class="mock-dot md-yellow"></div>
                <div class="mock-dot md-green"></div>
              </div>
              <div class="mock-title-bar" aria-hidden="true">
                <i class="bi bi-lock-fill"></i>
                <span>app.doctorconnect.tn/booking</span>
              </div>
            </div>
            <div class="mock-body" aria-hidden="true">
              <div class="mock-calendar-header">
                <span class="mock-month">Mai 2026</span>
                <div class="mock-nav">
                  <div class="mock-nav-btn"><i class="bi bi-chevron-left"></i></div>
                  <div class="mock-nav-btn"><i class="bi bi-chevron-right"></i></div>
                </div>
              </div>
              <div class="mock-weekdays">
                <div class="mock-wd">L</div><div class="mock-wd">M</div>
                <div class="mock-wd">M</div><div class="mock-wd">J</div>
                <div class="mock-wd">V</div><div class="mock-wd">S</div>
                <div class="mock-wd">D</div>
              </div>
              <div class="mock-days">
                <div class="mock-day empty"></div><div class="mock-day empty"></div>
                <div class="mock-day empty"></div><div class="mock-day empty"></div>
                <div class="mock-day">1</div><div class="mock-day slot">2</div>
                <div class="mock-day">3</div><div class="mock-day slot">4</div>
                <div class="mock-day today">5</div><div class="mock-day booked">6</div>
                <div class="mock-day">7</div><div class="mock-day slot">8</div>
                <div class="mock-day">9</div><div class="mock-day slot">10</div>
                <div class="mock-day">11</div><div class="mock-day slot">12</div>
                <div class="mock-day">13</div><div class="mock-day">14</div>
                <div class="mock-day">15</div><div class="mock-day booked">16</div>
                <div class="mock-day">17</div>
              </div>
              <div class="mock-slots">
                <div class="mock-slots-title">Créneaux disponibles — 5 mai</div>
                <div class="mock-slot-row">
                  <div class="mock-slot available">09:00</div>
                  <div class="mock-slot available">10:30</div>
                  <div class="mock-slot selected">14:00</div>
                  <div class="mock-slot available">15:30</div>
                </div>
              </div>
              <div class="mock-confirm-btn">
                <i class="bi bi-calendar-check-fill"></i>
                Confirmer le rendez-vous
              </div>
            </div>
          </div>
        </div>

      </div>
    </section>

    <!-- ── Features ────────────────────────────────────────────────────────── -->
    <section class="section section-alt" aria-labelledby="features-title">
      <div class="section-inner">
        <div class="section-header animate-on-scroll" style="--delay:0">
          <div class="section-pill"><i class="bi bi-stars" aria-hidden="true"></i> Fonctionnalités</div>
          <h2 class="section-title" id="features-title">Tout ce dont vous avez besoin</h2>
          <p class="section-sub">Une plateforme complète conçue pour les patients et les professionnels de santé tunisiens.</p>
        </div>
        <div class="features-grid">
          <div class="feature-card featured animate-on-scroll" style="--delay:0">
            <div class="feat-icon fi-dark"><i class="bi bi-camera-video-fill" aria-hidden="true"></i></div>
            <div class="feat-body">
              <h3>Téléconsultation HD sécurisée</h3>
              <p>Consultez votre médecin depuis chez vous en vidéo haute définition, sans déplacement. Idéal pour le suivi, les renouvellements d'ordonnance et les consultations urgentes.</p>
              <ul class="feat-list">
                <li><i class="bi bi-check-circle-fill" aria-hidden="true"></i> Chiffrement de bout en bout</li>
                <li><i class="bi bi-check-circle-fill" aria-hidden="true"></i> Ordonnance numérique en fin de consultation</li>
                <li><i class="bi bi-check-circle-fill" aria-hidden="true"></i> Compatible mobile, tablette et PC</li>
              </ul>
            </div>
          </div>
          <div class="feature-card animate-on-scroll" style="--delay:100">
            <div class="feat-icon fi-teal"><i class="bi bi-bell-fill" aria-hidden="true"></i></div>
            <div class="feat-body">
              <h3>Rappels intelligents</h3>
              <p>Recevez des rappels par SMS, email ou notification push 24h et 2h avant chaque rendez-vous. Ne ratez plus jamais une consultation.</p>
            </div>
          </div>
          <div class="feature-card animate-on-scroll" style="--delay:150">
            <div class="feat-icon fi-blue"><i class="bi bi-clipboard2-pulse-fill" aria-hidden="true"></i></div>
            <div class="feat-body">
              <h3>Dossier médical sécurisé</h3>
              <p>Centralisez vos antécédents, ordonnances, résultats d'analyses et documents médicaux dans un espace chiffré accessible à tout moment.</p>
            </div>
          </div>
          <div class="feature-card animate-on-scroll" style="--delay:200">
            <div class="feat-icon fi-purple"><i class="bi bi-shield-lock-fill" aria-hidden="true"></i></div>
            <div class="feat-body">
              <h3>Confidentialité & RGPD</h3>
              <p>Vos données médicales sont chiffrées AES-256, hébergées en Tunisie et ne sont jamais partagées sans votre consentement explicite.</p>
            </div>
          </div>
          <div class="feature-card animate-on-scroll" style="--delay:250">
            <div class="feat-icon fi-orange"><i class="bi bi-star-fill" aria-hidden="true"></i></div>
            <div class="feat-body">
              <h3>Avis patients vérifiés</h3>
              <p>Consultez des avis authentiques publiés uniquement par des patients ayant effectivement consulté le médecin.</p>
            </div>
          </div>
          <div class="feature-card animate-on-scroll" style="--delay:300">
            <div class="feat-icon fi-green"><i class="bi bi-arrow-repeat" aria-hidden="true"></i></div>
            <div class="feat-body">
              <h3>Annulation & reprogrammation</h3>
              <p>Modifiez ou annulez votre rendez-vous en un clic, jusqu'à 2h avant la consultation, sans frais ni pénalité.</p>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- ── Testimonials ────────────────────────────────────────────────────── -->
    <section class="section" aria-labelledby="testimonials-title">
      <div class="section-inner">
        <div class="section-header animate-on-scroll" style="--delay:0">
          <div class="section-pill"><i class="bi bi-chat-quote-fill" aria-hidden="true"></i> Témoignages</div>
          <h2 class="section-title" id="testimonials-title">Ce que disent nos patients</h2>
          <p class="section-sub">Des milliers de Tunisiens nous font déjà confiance pour gérer leur santé.</p>
        </div>

        <!-- Rating summary -->
        <div class="rating-summary animate-on-scroll" style="--delay:50">
          <div class="rating-left">
            <div class="rating-big-num">4.8</div>
            <div class="rating-stars-row" aria-label="4.8 étoiles sur 5">
              <i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-half" aria-hidden="true"></i>
            </div>
            <div class="rating-base">Basé sur +2 000 avis</div>
          </div>
          <div class="rating-bars" aria-hidden="true">
            <div class="rating-bar-row">
              <div class="rating-bar-label">5★</div>
              <div class="rating-bar-track"><div class="rating-bar-fill" style="width:78%"></div></div>
              <div class="rating-bar-count">1 560</div>
            </div>
            <div class="rating-bar-row">
              <div class="rating-bar-label">4★</div>
              <div class="rating-bar-track"><div class="rating-bar-fill" style="width:16%"></div></div>
              <div class="rating-bar-count">320</div>
            </div>
            <div class="rating-bar-row">
              <div class="rating-bar-label">3★</div>
              <div class="rating-bar-track"><div class="rating-bar-fill" style="width:4%; background:#F59E0B"></div></div>
              <div class="rating-bar-count">80</div>
            </div>
            <div class="rating-bar-row">
              <div class="rating-bar-label">2★</div>
              <div class="rating-bar-track"><div class="rating-bar-fill" style="width:1.5%; background:#EF4444"></div></div>
              <div class="rating-bar-count">30</div>
            </div>
            <div class="rating-bar-row">
              <div class="rating-bar-label">1★</div>
              <div class="rating-bar-track"><div class="rating-bar-fill" style="width:0.5%; background:#EF4444"></div></div>
              <div class="rating-bar-count">10</div>
            </div>
          </div>
          <div class="rating-badge">
            <div class="rating-badge-icon"><i class="bi bi-patch-check-fill" aria-hidden="true"></i></div>
            <div class="rating-badge-text">Avis 100%<br>vérifiés</div>
          </div>
        </div>

        <div class="testimonials-grid">
          <div class="testi-card animate-on-scroll" style="--delay:100">
            <div class="testi-stars" aria-label="5 étoiles">
              <i class="bi bi-star-fill" aria-hidden="true"></i><i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i><i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i>
            </div>
            <p class="testi-text">
              Plus besoin d'appeler pendant des heures pour avoir un rendez-vous.
              J'ai réservé avec mon cardiologue en 2 minutes depuis mon téléphone. Incroyable !
            </p>
            <div class="testi-author">
              <div class="testi-avatar av-1" aria-hidden="true">A</div>
              <div>
                <div class="testi-name">Amira Bouaziz</div>
                <div class="testi-meta">Patient · Tunis</div>
              </div>
            </div>
          </div>

          <div class="testi-card animate-on-scroll" style="--delay:200">
            <div class="testi-stars" aria-label="5 étoiles">
              <i class="bi bi-star-fill" aria-hidden="true"></i><i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i><i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i>
            </div>
            <p class="testi-text">
              La téléconsultation a tout changé pour moi. Je vis à Gabès et je peux
              maintenant consulter des spécialistes à Tunis sans prendre une journée de congé.
            </p>
            <div class="testi-author">
              <div class="testi-avatar av-2" aria-hidden="true">S</div>
              <div>
                <div class="testi-name">Sofiane Maaloul</div>
                <div class="testi-meta">Patient · Gabès</div>
              </div>
            </div>
          </div>

          <div class="testi-card animate-on-scroll" style="--delay:300">
            <div class="testi-stars" aria-label="4.5 étoiles">
              <i class="bi bi-star-fill" aria-hidden="true"></i><i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-fill" aria-hidden="true"></i><i class="bi bi-star-fill" aria-hidden="true"></i>
              <i class="bi bi-star-half" aria-hidden="true"></i>
            </div>
            <p class="testi-text">
              Les rappels SMS et l'historique médical centralisé m'ont vraiment facilité
              la vie. Je recommande DoctorConnect à toute ma famille.
            </p>
            <div class="testi-author">
              <div class="testi-avatar av-3" aria-hidden="true">L</div>
              <div>
                <div class="testi-name">Leila Hamdi</div>
                <div class="testi-meta">Patient · Sfax</div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- ── Doctor CTA ──────────────────────────────────────────────────────── -->
    <div class="doctor-cta" aria-labelledby="doctor-cta-title">
      <div class="cta-inner">
        <div class="cta-text animate-on-scroll" style="--delay:0">
          <h2 class="cta-title" id="doctor-cta-title">
            Vous êtes médecin ?<br>
            Rejoignez DoctorConnect
          </h2>
          <p class="cta-sub">
            Gérez vos rendez-vous, réduisez les absences et développez votre patientèle.
            Rejoignez plus de 500 médecins qui font confiance à notre plateforme.
          </p>
          <div class="cta-perks">
            <span class="cta-perk"><i class="bi bi-check-circle-fill" aria-hidden="true"></i> Agenda en ligne 24h/24</span>
            <span class="cta-perk"><i class="bi bi-check-circle-fill" aria-hidden="true"></i> Rappels automatiques</span>
            <span class="cta-perk"><i class="bi bi-check-circle-fill" aria-hidden="true"></i> Statistiques détaillées</span>
            <span class="cta-perk"><i class="bi bi-check-circle-fill" aria-hidden="true"></i> Sans commission</span>
          </div>
        </div>
        <div class="cta-actions animate-on-scroll" style="--delay:150">
          <a class="btn-cta-white" routerLink="/auth/register">
            <i class="bi bi-person-plus-fill" aria-hidden="true"></i>
            Inscription médecin gratuite
          </a>
          <a class="btn-cta-outline" routerLink="/doctors">
            <i class="bi bi-eye" aria-hidden="true"></i>
            Voir un exemple de profil
          </a>
        </div>
      </div>
    </div>

    <!-- ── FAQ ───────────────────────────────────────────────────────────── -->
    <section class="faq-section" aria-labelledby="faq-title">
      <div class="faq-inner">
        <div class="section-header animate-on-scroll" style="--delay:0">
          <div class="section-pill"><i class="bi bi-question-circle-fill" aria-hidden="true"></i> FAQ</div>
          <h2 class="section-title" id="faq-title">Questions fréquentes</h2>
          <p class="section-sub">Tout ce que vous devez savoir sur DoctorConnect.</p>
        </div>
        <div class="faq-list animate-on-scroll" style="--delay:100">
          @for (item of faqs; track item.q; let i = $index) {
            <div class="faq-item" [class.open]="activeFaqIndex() === i" (click)="toggleFaq(i)">
              <div class="faq-q-row">
                <span class="faq-q">{{ item.q }}</span>
                <div class="faq-toggle" aria-hidden="true"><i class="bi bi-plus"></i></div>
              </div>
              <div class="faq-a">{{ item.a }}</div>
            </div>
          }
        </div>
      </div>
    </section>

    <!-- ── Newsletter ──────────────────────────────────────────────────────── -->
    <section class="newsletter-section" aria-labelledby="newsletter-title">
      <div class="newsletter-inner animate-on-scroll" style="--delay:0">
        <div class="newsletter-icon" aria-hidden="true">
          <i class="bi bi-envelope-paper-fill"></i>
        </div>
        <h2 class="newsletter-title" id="newsletter-title">
          Restez informé des actualités santé
        </h2>
        <p class="newsletter-sub">
          Conseils médicaux, nouvelles fonctionnalités et offres exclusives — directement dans votre boîte mail.
        </p>
        <div class="newsletter-form" role="form" aria-label="Inscription à la newsletter">
          <input
            class="newsletter-input"
            type="email"
            placeholder="votre&#64;email.com"
            [value]="newsletterEmail()"
            (input)="newsletterEmail.set($any($event.target).value)"
            aria-label="Votre adresse email" />
          <button
            class="btn-newsletter"
            type="button"
            (click)="subscribeNewsletter()">
            S'abonner
          </button>
        </div>
        <div class="newsletter-privacy">
          <i class="bi bi-shield-lock" aria-hidden="true"></i>
          Nous respectons votre vie privée. Désabonnement en un clic.
        </div>
      </div>
    </section>

    <!-- ── Footer ─────────────────────────────────────────────────────────── -->
    <footer class="lp-footer">
      <div class="footer-inner">
        <div class="footer-top">
          <div class="footer-brand-block">
            <div class="nav-brand brand">
              <span class="brand-icon"><i class="bi bi-heart-pulse-fill" aria-hidden="true"></i></span>
              DoctorConnect
            </div>
            <p>La plateforme de prise de rendez-vous médicaux #1 en Tunisie. Votre santé, simplifiée.</p>
            <div class="social-links">
              <a class="social-btn" href="#" aria-label="Facebook"><i class="bi bi-facebook" aria-hidden="true"></i></a>
              <a class="social-btn" href="#" aria-label="Instagram"><i class="bi bi-instagram" aria-hidden="true"></i></a>
              <a class="social-btn" href="#" aria-label="LinkedIn"><i class="bi bi-linkedin" aria-hidden="true"></i></a>
              <a class="social-btn" href="#" aria-label="Twitter / X"><i class="bi bi-twitter-x" aria-hidden="true"></i></a>
            </div>
          </div>

          <div class="footer-col">
            <h4>Patients</h4>
            <ul class="footer-links">
              <li><a routerLink="/doctors">Trouver un médecin</a></li>
              <li><a routerLink="/auth/register">Créer un compte</a></li>
              <li><a routerLink="/auth/login">Se connecter</a></li>
              <li><a href="#">Avis &amp; témoignages</a></li>
            </ul>
          </div>

          <div class="footer-col">
            <h4>Médecins</h4>
            <ul class="footer-links">
              <li><a routerLink="/auth/register">Rejoindre la plateforme</a></li>
              <li><a href="#">Fonctionnalités</a></li>
              <li><a href="#">Tarifs</a></li>
              <li><a href="#">Support médecin</a></li>
            </ul>
          </div>

          <div class="footer-col">
            <h4>DoctorConnect</h4>
            <ul class="footer-links">
              <li><a href="#">À propos</a></li>
              <li><a href="#">Blog santé</a></li>
              <li><a href="#">Presse</a></li>
              <li><a href="#">Contact</a></li>
            </ul>
          </div>
        </div>

        <div class="footer-bottom">
          <span>© 2026 DoctorConnect. Tous droits réservés.</span>
          <div class="footer-legal">
            <a href="#">Politique de confidentialité</a>
            <a href="#">Conditions d'utilisation</a>
            <a href="#">Mentions légales</a>
          </div>
        </div>
      </div>
    </footer>

    <!-- ── Sticky mobile CTA ───────────────────────────────────────────────── -->
    <div
      class="sticky-mobile-cta"
      [class.visible]="heroScrolled()"
      aria-hidden="true">
      <a class="sticky-cta-btn" routerLink="/auth/register">
        <i class="bi bi-calendar-plus-fill" aria-hidden="true"></i>
        Prendre un rendez-vous
      </a>
    </div>
  `,
})
export class LandingComponent implements OnInit, AfterViewInit, OnDestroy {
  private readonly _auth   = inject(AuthService);
  private readonly _router = inject(Router);
  private readonly _el     = inject(ElementRef);
  private readonly _http   = inject(HttpClient);

  readonly scrolled        = signal(false);
  readonly mobileMenuOpen  = signal(false);
  readonly heroScrolled    = signal(false);
  readonly newsletterEmail  = signal('');
  readonly activeFaqIndex   = signal<number | null>(null);
  readonly stats            = signal<HomeStatsData | null>(null);
  private _observer: IntersectionObserver | null = null;
  private _statsObserver: IntersectionObserver | null = null;
  private _statsSectionVisible = false;
  private _statsLoaded = false;

  private readonly _iconMap: Record<string, { icon: string; bg: string; color: string }> = {
    GENERAL:      { icon: 'person-fill-check',   bg: '#CCFBF1', color: '#0F766E' },
    CARDIO:       { icon: 'heart-pulse-fill',     bg: '#FEE2E2', color: '#DC2626' },
    DERMATO:      { icon: 'droplet-fill',          bg: '#FEF3C7', color: '#B45309' },
    DENTISTE:     { icon: 'patch-plus-fill',       bg: '#E0F2FE', color: '#0369A1' },
    PEDIATRIE:    { icon: 'people-fill',            bg: '#DBEAFE', color: '#2563EB' },
    GYNECO:       { icon: 'gender-female',          bg: '#FCE7F3', color: '#BE185D' },
    NEURO:        { icon: 'cpu-fill',               bg: '#CFFAFE', color: '#0E7490' },
    OPHTALMO:     { icon: 'eye-fill',               bg: '#EDE9FE', color: '#6D28D9' },
    ORTHO:        { icon: 'bandaid-fill',            bg: '#D1FAE5', color: '#065F46' },
    PSYCHIATRIE:  { icon: 'emoji-smile-fill',        bg: '#F3E8FF', color: '#7E22CE' },
    RADIOLOGIE:   { icon: 'camera-reels-fill',       bg: '#F0FDF4', color: '#15803D' },
    UROLOGIE:     { icon: 'droplet-half',             bg: '#FFF7ED', color: '#C2410C' },
    ORL:          { icon: 'ear-fill',                bg: '#F0F9FF', color: '#0369A1' },
    GASTRO:       { icon: 'activity',                bg: '#FEF9C3', color: '#854D0E' },
    ENDOCRINO:    { icon: 'body-text',               bg: '#EFF6FF', color: '#1D4ED8' },
    PNEUMO:       { icon: 'wind',                    bg: '#F0FDFA', color: '#0D9488' },
    RHUMATO:      { icon: 'person-walking',           bg: '#FDF2F8', color: '#9D174D' },
    NEPHRO:       { icon: 'filter-circle-fill',       bg: '#ECFDF5', color: '#047857' },
    CHIRURGIE:    { icon: 'scissors',                bg: '#FFF1F2', color: '#BE123C' },
    MEDECINE_INT: { icon: 'clipboard2-pulse-fill',    bg: '#EFF6FF', color: '#1D4ED8' },
    KINE:         { icon: 'person-arms-up',            bg: '#F0FDF4', color: '#166534' },
    STOMATO:      { icon: 'emoji-smile',              bg: '#FFF7ED', color: '#C2410C' },
    ONCO:         { icon: 'shield-fill-check',         bg: '#FEF2F2', color: '#991B1B' },
    HEMATO:       { icon: 'thermometer-half',           bg: '#FFF1F2', color: '#BE123C' },
    ANESTHO:      { icon: 'hospital-fill',              bg: '#EFF6FF', color: '#1D4ED8' },
  };

  readonly faqs = [
    {
      q: 'Comment prendre un rendez-vous sur DoctorConnect ?',
      a: 'Recherchez un médecin par spécialité, ville ou nom, consultez ses disponibilités en temps réel, choisissez un créneau et confirmez en un clic. Vous recevez immédiatement une confirmation par SMS et email.'
    },
    {
      q: 'Est-ce gratuit pour les patients ?',
      a: 'Oui, la plateforme est entièrement gratuite pour les patients. Vous ne payez que votre consultation directement au médecin selon le tarif affiché sur son profil.'
    },
    {
      q: 'Comment sont vérifiés les médecins ?',
      a: 'Chaque médecin doit fournir son numéro de licence médicale et ses justificatifs. Notre équipe valide manuellement chaque profil avant activation. Le badge « Médecin vérifié » confirme cette validation.'
    },
    {
      q: 'Puis-je annuler ou reprogrammer un rendez-vous ?',
      a: 'Oui, vous pouvez annuler ou reprogrammer gratuitement jusqu\'à 2 heures avant la consultation depuis votre espace patient. Le médecin est notifié automatiquement.'
    },
    {
      q: 'La téléconsultation est-elle disponible ?',
      a: 'Oui, de nombreux médecins proposent des consultations en vidéo HD sécurisée. Filtrez par « téléconsultation disponible » dans la recherche. L\'ordonnance numérique vous est envoyée à la fin de la séance.'
    },
    {
      q: 'Mes données médicales sont-elles sécurisées ?',
      a: 'Absolument. Vos données sont chiffrées AES-256, hébergées sur des serveurs en Tunisie et ne sont jamais partagées avec des tiers sans votre consentement explicite. Nous sommes conformes au RGPD.'
    },
  ];

  readonly specialties = signal<SpecialtyEntry[]>([
    { name: 'Médecine générale', code: 'general',   icon: 'person-fill-check',  bg: '#CCFBF1', color: '#0F766E', count: 0 },
    { name: 'Cardiologie',       code: 'cardio',    icon: 'heart-pulse-fill',   bg: '#FEE2E2', color: '#DC2626', count: 0 },
    { name: 'Pédiatrie',         code: 'pediatrie', icon: 'people-fill',         bg: '#DBEAFE', color: '#2563EB', count: 0 },
    { name: 'Gynécologie',       code: 'gyneco',    icon: 'gender-female',       bg: '#FCE7F3', color: '#BE185D', count: 0 },
    { name: 'Dermatologie',      code: 'dermato',   icon: 'droplet-fill',        bg: '#FEF3C7', color: '#B45309', count: 0 },
    { name: 'Ophtalmologie',     code: 'ophtalmo',  icon: 'eye-fill',            bg: '#EDE9FE', color: '#6D28D9', count: 0 },
    { name: 'Orthopédie',        code: 'ortho',     icon: 'bandaid-fill',        bg: '#D1FAE5', color: '#065F46', count: 0 },
    { name: 'Neurologie',        code: 'neuro',     icon: 'cpu-fill',            bg: '#CFFAFE', color: '#0E7490', count: 0 },
    { name: 'Psychiatrie',       code: 'psychiatrie', icon: 'emoji-smile-fill',  bg: '#F3E8FF', color: '#7E22CE', count: 0 },
    { name: 'Radiologie',        code: 'radiologie',  icon: 'camera-reels-fill', bg: '#F0FDF4', color: '#15803D', count: 0 },
    { name: 'Stomatologie',      code: 'stomato',   icon: 'emoji-smile',         bg: '#FFF7ED', color: '#C2410C', count: 0 },
    { name: 'ORL',               code: 'orl',       icon: 'ear-fill',            bg: '#F0F9FF', color: '#0369A1', count: 0 },
  ]);

  ngOnInit(): void {
    this._auth.sessionReady$.pipe(take(1)).subscribe(() => {
      if (this._auth.isAuthenticated()) {
        this._router.navigate(['/dashboard']);
      }
    });

    this._http.get<{ success: boolean; data: HomeStatsData }>(`${environment.apiBaseUrl}/home/stats`)
      .subscribe({
        next: res => {
          if (res.success) this.stats.set(res.data);
          this._statsLoaded = true;
          if (this._statsSectionVisible) this._animateCounters();
        },
        error: () => {
          this._statsLoaded = true;
          if (this._statsSectionVisible) this._animateCounters();
        },
      });

    this._http.get<{ success: boolean; data: ApiSpecialty[] }>(`${environment.apiBaseUrl}/specialties`)
      .subscribe({
        next: res => {
          if (res.success && res.data.length > 0) {
            this.specialties.set(res.data.map(s => {
              const ic = this._iconMap[s.code] ?? { icon: 'hospital-fill', bg: '#F1F5F9', color: '#64748B' };
              return { name: s.nameFr, code: s.code.toLowerCase(), icon: ic.icon, bg: ic.bg, color: ic.color, count: s.doctorCount };
            }));
            setTimeout(() => this._setupScrollAnimations(), 50);
          }
        },
      });
  }

  ngAfterViewInit(): void {
    this._setupScrollAnimations();
    this._setupStatsCounter();
  }

  ngOnDestroy(): void {
    this._observer?.disconnect();
    this._statsObserver?.disconnect();
  }

  goToSearch(q: string, city: string): void {
    const qp: Record<string, string> = {};
    if (q.trim()) qp['q'] = q.trim();
    if (city) qp['city'] = city;
    this._router.navigate(['/doctors'], { queryParams: qp });
  }

  toggleMobileMenu(): void {
    this.mobileMenuOpen.update(v => !v);
  }

  closeMobileMenu(): void {
    this.mobileMenuOpen.set(false);
  }

  toggleFaq(index: number): void {
    this.activeFaqIndex.update(v => v === index ? null : index);
  }

  subscribeNewsletter(): void {
    if (this.newsletterEmail().includes('@')) {
      this.newsletterEmail.set('');
    }
  }

  @HostListener('window:scroll')
  onScroll(): void {
    this.scrolled.set(window.scrollY > 30);
    this.heroScrolled.set(window.scrollY > window.innerHeight * 0.85);
  }

  private _setupStatsCounter(): void {
    const statsSection = (this._el.nativeElement as HTMLElement).querySelector('.stats-section');
    if (!statsSection) return;

    this._statsObserver = new IntersectionObserver(entries => {
      entries.forEach(e => {
        if (e.isIntersecting && !this._statsSectionVisible) {
          this._statsSectionVisible = true;
          this._statsObserver?.disconnect();
          if (this._statsLoaded) this._animateCounters();
        }
      });
    }, { threshold: 0.3 });

    this._statsObserver.observe(statsSection);
  }

  private _animateCounters(): void {
    const s = this.stats();
    const items: { selector: string; target: number; suffix: string }[] = [
      { selector: '[data-count="doctors"]',      target: s?.doctorCount      ?? 500,   suffix: '+' },
      { selector: '[data-count="patients"]',     target: s?.patientCount     ?? 50000, suffix: '+' },
      { selector: '[data-count="specialties"]',  target: s?.specialtyCount   ?? 40,    suffix: '+' },
      { selector: '[data-count="governorates"]', target: s?.governorateCount ?? 24,    suffix: ''  },
    ];
    const duration = 1800;
    const host = this._el.nativeElement as HTMLElement;

    items.forEach(({ selector, target, suffix }) => {
      const el = host.querySelector(selector) as HTMLElement | null;
      if (!el) return;
      const start = performance.now();
      const tick = (now: number) => {
        const progress = Math.min((now - start) / duration, 1);
        const eased = 1 - Math.pow(1 - progress, 3);
        const value = Math.round(eased * target);
        el.textContent = (value >= 1000 ? (value / 1000).toFixed(0) + 'K' : value.toString()) + suffix;
        if (progress < 1) requestAnimationFrame(tick);
      };
      requestAnimationFrame(tick);
    });
  }

  private _setupScrollAnimations(): void {
    this._observer?.disconnect();
    this._observer = new IntersectionObserver(
      entries => {
        entries.forEach(e => {
          if (e.isIntersecting) {
            e.target.classList.add('visible');
            this._observer?.unobserve(e.target);
          }
        });
      },
      { threshold: 0.18 }
    );

    (this._el.nativeElement as HTMLElement)
      .querySelectorAll('.animate-on-scroll')
      .forEach(el => this._observer!.observe(el));
  }
}
