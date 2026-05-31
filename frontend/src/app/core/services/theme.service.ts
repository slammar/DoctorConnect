import { DOCUMENT } from '@angular/common';
import { Injectable, effect, inject, signal, untracked } from '@angular/core';

export type ThemeMode = 'light' | 'dark' | 'auto';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly _doc = inject(DOCUMENT);
  private readonly _key = 'dc_theme';
  private readonly _mq  = window.matchMedia('(prefers-color-scheme: dark)');

  readonly mode = signal<ThemeMode>(
    (localStorage.getItem(this._key) as ThemeMode | null) ?? 'auto'
  );

  readonly resolved = signal<'light' | 'dark'>(this._resolve());

  constructor() {
    this._applyToDOM(this._resolve());

    effect(() => {
      const m = this.mode();
      localStorage.setItem(this._key, m);
      const r = this._resolve();
      untracked(() => this.resolved.set(r));
      this._applyToDOM(r);
    });

    this._mq.addEventListener('change', () => {
      if (this.mode() === 'auto') {
        const r = this._resolve();
        this.resolved.set(r);
        this._applyToDOM(r);
      }
    });
  }

  /** Cycle: light → dark → auto → light */
  cycle(): void {
    const next: Record<ThemeMode, ThemeMode> = { light: 'dark', dark: 'auto', auto: 'light' };
    this.mode.update(m => next[m]);
  }

  /** Simple dark/light toggle (skips auto) */
  toggle(): void {
    this.mode.set(this.resolved() === 'dark' ? 'light' : 'dark');
  }

  setMode(mode: ThemeMode): void {
    this.mode.set(mode);
  }

  private _resolve(): 'light' | 'dark' {
    const m = this.mode();
    return m === 'auto' ? (this._mq.matches ? 'dark' : 'light') : m;
  }

  private _applyToDOM(theme: 'light' | 'dark'): void {
    this._doc.documentElement.setAttribute('data-theme', theme);
  }
}
