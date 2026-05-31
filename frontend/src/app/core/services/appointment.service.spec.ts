import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { AppointmentService } from './appointment.service';
import { environment } from '../../../../environments/environment';

describe('AppointmentService', () => {
  let service: AppointmentService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [AppointmentService],
    });
    service = TestBed.inject(AppointmentService);
    http    = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('getById', () => {
    it('should GET the correct URL and unwrap the response', () => {
      const id   = 'abc-123';
      const stub = {
        success: true,
        data: { id, status: 'Confirmed', scheduledAt: '2026-04-20T09:00:00Z' },
        message: null, traceId: null,
      };

      service.getById(id).subscribe((appt) => {
        expect(appt.id).toBe(id);
      });

      const req = http.expectOne(`${environment.apiBaseUrl}/appointments/${id}`);
      expect(req.request.method).toBe('GET');
      req.flush(stub);
    });
  });

  describe('createAppointment', () => {
    it('should POST to the correct URL', () => {
      const payload = {
        doctorId: 'doc-1',
        scheduledAt: new Date('2026-05-01T10:00:00Z'),
        reason: 'Test',
        isFirstVisit: false,
        isVirtual: false,
      };
      const stub = {
        success: true,
        data: { id: 'new-id', status: 'Pending', scheduledAt: payload.scheduledAt.toISOString() },
        message: null, traceId: null,
      };

      service.createAppointment(payload).subscribe((appt) => {
        expect(appt.id).toBe('new-id');
      });

      const req = http.expectOne(`${environment.apiBaseUrl}/appointments`);
      expect(req.request.method).toBe('POST');
      req.flush(stub);
    });
  });

  describe('cancelAppointment', () => {
    it('should PUT to the cancel endpoint with the reason', () => {
      const id   = 'appt-99';
      const stub = {
        success: true,
        data: { id, status: 'Cancelled' },
        message: null, traceId: null,
      };

      service.cancelAppointment(id, { reason: 'Cannot attend this appointment.' }).subscribe();

      const req = http.expectOne(`${environment.apiBaseUrl}/appointments/${id}/cancel`);
      expect(req.request.method).toBe('PUT');
      expect(req.request.body).toEqual({ reason: 'Cannot attend this appointment.' });
      req.flush(stub);
    });
  });
});
