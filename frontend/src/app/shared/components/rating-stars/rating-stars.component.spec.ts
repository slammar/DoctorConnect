import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RatingStarsComponent } from './rating-stars.component';

describe('RatingStarsComponent', () => {
  let component: RatingStarsComponent;
  let fixture: ComponentFixture<RatingStarsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RatingStarsComponent],
    }).compileComponents();

    fixture   = TestBed.createComponent(RatingStarsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('isFull / isHalf / isEmpty', () => {
    it('should mark stars 1–4 as full when rating is 4.0', () => {
      component.rating = 4.0;
      fixture.detectChanges();

      expect(component.isFull(1)).toBeTrue();
      expect(component.isFull(4)).toBeTrue();
      expect(component.isFull(5)).toBeFalse();
    });

    it('should mark star 5 as half when rating is 4.5', () => {
      component.rating = 4.5;
      fixture.detectChanges();

      expect(component.isHalf(5)).toBeTrue();
      expect(component.isFull(5)).toBeFalse();
    });

    it('should mark star 5 as empty when rating is 4.0', () => {
      component.rating = 4.0;
      fixture.detectChanges();

      expect(component.isEmpty(5)).toBeTrue();
    });

    it('should mark all stars as empty when rating is 0', () => {
      component.rating = 0;
      fixture.detectChanges();

      [1, 2, 3, 4, 5].forEach((i) => expect(component.isEmpty(i)).toBeTrue());
    });
  });

  describe('sizePx', () => {
    it('returns 12 for size sm', () => {
      component.size = 'sm';
      expect(component.sizePx).toBe(12);
    });

    it('returns 16 for size md', () => {
      component.size = 'md';
      expect(component.sizePx).toBe(16);
    });

    it('returns 20 for size lg', () => {
      component.size = 'lg';
      expect(component.sizePx).toBe(20);
    });
  });

  describe('interactive mode', () => {
    it('should emit ratingChange when star is clicked in interactive mode', () => {
      component.interactive = true;
      fixture.detectChanges();

      let emitted: number | undefined;
      component.ratingChange.subscribe((v) => (emitted = v));

      component.emit(3);

      expect(emitted).toBe(3);
      expect(component.hovered()).toBe(3);
    });
  });

  describe('label and count', () => {
    it('should display rating label when showLabel is true', () => {
      component.rating    = 4.5;
      component.showLabel = true;
      fixture.detectChanges();

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('.text-muted.small')?.textContent?.trim()).toContain('4.5');
    });

    it('should display count when showCount is true', () => {
      component.rating    = 3.0;
      component.count     = 42;
      component.showCount = true;
      fixture.detectChanges();

      const el = fixture.nativeElement as HTMLElement;
      expect(el.textContent).toContain('42');
    });
  });
});
