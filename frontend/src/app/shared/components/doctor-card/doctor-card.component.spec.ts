import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { DoctorCardComponent } from './doctor-card.component';
import { Doctor } from '../../../core/models/doctor.model';

const MOCK_DOCTOR: Doctor = {
  id:                 'doc-1',
  fullName:           'Dr. Mehdi Trabelsi',
  speciality:         'Cardiologie',
  clinicName:         'Clinique Carthage',
  city:               'Tunis',
  averageRating:      4.5,
  totalReviews:       12,
  consultationFee:    60,
  isAvailable:        true,
  profilePictureUrl:  null,
};

describe('DoctorCardComponent', () => {
  let component: DoctorCardComponent;
  let fixture: ComponentFixture<DoctorCardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DoctorCardComponent, RouterTestingModule],
    }).compileComponents();

    fixture            = TestBed.createComponent(DoctorCardComponent);
    component          = fixture.componentInstance;
    component.doctor   = MOCK_DOCTOR;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display the doctor full name', () => {
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Dr. Mehdi Trabelsi');
  });

  it('should display the specialty', () => {
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Cardiologie');
  });

  it('should display the city', () => {
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Tunis');
  });

  it('should display the consultation fee', () => {
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('60');
  });

  it('should render a profile link to the doctor detail page', () => {
    const el  = fixture.nativeElement as HTMLElement;
    const link = el.querySelector('a[href*="doctors"]');
    expect(link).not.toBeNull();
    expect(link?.getAttribute('href')).toContain('doc-1');
  });

  it('should render a placeholder avatar when profilePictureUrl is null', () => {
    const el  = fixture.nativeElement as HTMLElement;
    const img = el.querySelector('img');
    // No img when no URL
    expect(img).toBeNull();
    const icon = el.querySelector('.bi-person');
    expect(icon).not.toBeNull();
  });

  it('should render an img when profilePictureUrl is set', async () => {
    component.doctor = { ...MOCK_DOCTOR, profilePictureUrl: '/avatars/doc1.jpg' };
    fixture.detectChanges();
    await fixture.whenStable();

    const el  = fixture.nativeElement as HTMLElement;
    const img = el.querySelector('img');
    expect(img).not.toBeNull();
  });
});
