import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { DoctorService } from './doctor.service';
import { environment } from '../../../../environments/environment';

describe('DoctorService', () => {
  let service: DoctorService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [DoctorService],
    });
    service = TestBed.inject(DoctorService);
    http    = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('search', () => {
    it('should GET /doctors and return paged result', () => {
      const stub = {
        success: true,
        data: {
          items: [{ id: 'doc-1', fullName: 'Dr. Test', speciality: 'Cardiologie' }],
          totalCount: 1, page: 1, pageSize: 12, totalPages: 1,
        },
        message: null, traceId: null,
      };

      service.search({ page: 1, pageSize: 12 }).subscribe(({ result, meta }) => {
        expect(result.items.length).toBe(1);
        expect(meta.totalCount).toBe(0); // headers not set in test — defaults to 0
      });

      const req = http.expectOne((r) => r.url === environment.apiBaseUrl + '/doctors');
      expect(req.request.method).toBe('GET');
      req.flush(stub);
    });

    it('should send city filter as query param', () => {
      const stub = { success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 12, totalPages: 0 }, message: null, traceId: null };

      service.search({ city: 'Tunis' }).subscribe();

      const req = http.expectOne((r) => r.urlWithParams.includes('city=Tunis'));
      expect(req.request.method).toBe('GET');
      req.flush(stub);
    });
  });

  describe('getById', () => {
    it('should GET /doctors/:id', () => {
      const id   = 'doc-42';
      const stub = {
        success: true,
        data: { id, fullName: 'Dr. Someone', speciality: 'General' },
        message: null, traceId: null,
      };

      service.getById(id).subscribe((doctor) => {
        expect(doctor.id).toBe(id);
      });

      const req = http.expectOne(`${environment.apiBaseUrl}/doctors/${id}`);
      expect(req.request.method).toBe('GET');
      req.flush(stub);
    });
  });

  describe('getSpecialties', () => {
    it('should GET /specialties and return array', () => {
      const stub = {
        success: true,
        data: [{ id: 's1', nameFr: 'Cardiologie', nameAr: 'أمراض القلب', code: 'CARDIO' }],
        message: null, traceId: null,
      };

      service.getSpecialties().subscribe((specs) => {
        expect(specs.length).toBe(1);
        expect(specs[0].nameFr).toBe('Cardiologie');
      });

      const req = http.expectOne(`${environment.apiBaseUrl}/doctors/specialties`);
      expect(req.request.method).toBe('GET');
      req.flush(stub);
    });
  });
});
