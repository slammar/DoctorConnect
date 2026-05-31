import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  OnChanges,
  Output,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'dc-rating-stars',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule],
  template: `
    <span class="dc-rating-stars d-inline-flex align-items-center gap-1">
      @for (i of [1, 2, 3, 4, 5]; track i) {
        <i
          class="bi"
          [class.bi-star-fill]="isFull(i)"
          [class.bi-star-half]="isHalf(i)"
          [class.bi-star]="isEmpty(i)"
          [class.text-warning]="isFull(i) || isHalf(i)"
          [class.text-muted]="isEmpty(i)"
          [class.cursor-pointer]="interactive"
          [style.font-size]="sizePx + 'px'"
          (mouseenter)="interactive && hovered.set(i)"
          (mouseleave)="interactive && hovered.set(0)"
          (click)="interactive && emit(i)"
        ></i>
      }
      @if (showLabel && rating) {
        <span class="text-muted small ms-1">{{ rating | number:'1.1-1' }}</span>
      }
      @if (showCount && count !== null) {
        <span class="text-muted small ms-1">({{ count }})</span>
      }
    </span>
  `,
  styles: [`.cursor-pointer { cursor: pointer; }`],
})
export class RatingStarsComponent implements OnChanges {
  @Input() rating      = 0;
  @Input() count:      number | null = null;
  @Input() size:       'sm' | 'md' | 'lg' = 'md';
  @Input() interactive = false;
  @Input() showLabel   = false;
  @Input() showCount   = false;

  @Output() ratingChange = new EventEmitter<number>();

  readonly hovered = signal(0);

  get sizePx(): number {
    return this.size === 'sm' ? 12 : this.size === 'lg' ? 20 : 16;
  }

  private get effective(): number {
    return this.hovered() || this.rating;
  }

  isFull(i: number): boolean  { return i <= this.effective; }
  isHalf(i: number): boolean  { return !this.interactive && i > this.effective && i - 0.5 <= this.effective; }
  isEmpty(i: number): boolean { return !this.isFull(i) && !this.isHalf(i); }

  ngOnChanges(): void {
    this.hovered.set(0);
  }

  emit(value: number): void {
    this.ratingChange.emit(value);
    this.hovered.set(value);
  }
}
