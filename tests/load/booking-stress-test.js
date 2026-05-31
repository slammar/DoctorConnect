/**
 * DoctorConnect — Booking Stress Test (k6)
 *
 * Simulates the complete patient booking flow:
 *   1. Login to obtain an access token
 *   2. Search for available doctors
 *   3. Fetch available slots for a specific doctor
 *   4. Create an appointment
 *   5. Cancel the appointment (cleanup)
 *
 * Usage:
 *   k6 run booking-stress-test.js
 *   k6 run --env BASE_URL=https://api.doctorconnect.tn/api/v1 booking-stress-test.js
 *
 * Thresholds:
 *   - 95th percentile response time < 500 ms for read endpoints
 *   - 95th percentile response time < 1000 ms for write endpoints
 *   - HTTP error rate < 1%
 */

import http from 'k6/http';
import { check, group, sleep } from 'k6';
import { Rate, Trend } from 'k6/metrics';

// ── Configuration ─────────────────────────────────────────────────────────────

const BASE_URL = __ENV.BASE_URL || 'https://localhost:26917/api/v1';

// Test credentials — must exist in the target environment
const PATIENT_EMAIL    = __ENV.PATIENT_EMAIL    || 'loadtest@doctorconnect.tn';
const PATIENT_PASSWORD = __ENV.PATIENT_PASSWORD || 'LoadTest@123456';

// Doctor ID must exist in the target environment
const DOCTOR_ID = __ENV.DOCTOR_ID || '00000000-0000-0000-0000-000000000011';

// ── Custom metrics ────────────────────────────────────────────────────────────

const errorRate      = new Rate('http_errors');
const bookingLatency = new Trend('booking_end_to_end_ms', true);

// ── Test options ──────────────────────────────────────────────────────────────

export const options = {
  stages: [
    { duration: '30s', target: 5  },  // ramp up
    { duration: '1m',  target: 20 },  // sustained load
    { duration: '30s', target: 50 },  // peak
    { duration: '30s', target: 0  },  // cool down
  ],
  thresholds: {
    // Read endpoints
    'http_req_duration{scenario:default,name:search_doctors}': ['p(95)<500'],
    'http_req_duration{scenario:default,name:get_slots}':      ['p(95)<500'],
    // Write endpoints
    'http_req_duration{scenario:default,name:create_appointment}': ['p(95)<1000'],
    'http_req_duration{scenario:default,name:cancel_appointment}': ['p(95)<1000'],
    // Overall error rate
    http_errors: ['rate<0.01'],
    // End-to-end booking flow
    booking_end_to_end_ms: ['p(95)<3000'],
  },
};

// ── Helpers ───────────────────────────────────────────────────────────────────

function jsonHeaders(token) {
  const headers = { 'Content-Type': 'application/json' };
  if (token) headers['Authorization'] = `Bearer ${token}`;
  return { headers };
}

function nextMonday() {
  const now = new Date();
  const d   = new Date(now);
  d.setDate(d.getDate() + 1);
  while (d.getDay() !== 1) d.setDate(d.getDate() + 1); // 1 = Monday
  d.setHours(10, 0, 0, 0);
  return d.toISOString();
}

// ── Main virtual user scenario ────────────────────────────────────────────────

export default function () {
  let accessToken     = null;
  let appointmentId   = null;
  const flowStart     = Date.now();

  // ── 1. Login ─────────────────────────────────────────────────────────────
  group('auth', () => {
    const res = http.post(
      `${BASE_URL}/auth/login`,
      JSON.stringify({ email: PATIENT_EMAIL, password: PATIENT_PASSWORD }),
      jsonHeaders(null),
    );

    const ok = check(res, {
      'login 200':         (r) => r.status === 200,
      'access token set':  (r) => JSON.parse(r.body)?.data?.accessToken?.length > 0,
    });
    errorRate.add(!ok);

    if (res.status === 200) {
      accessToken = JSON.parse(res.body)?.data?.accessToken;
    }
  });

  if (!accessToken) return;
  sleep(0.5);

  // ── 2. Search doctors ────────────────────────────────────────────────────
  group('search_doctors', () => {
    const res = http.get(
      `${BASE_URL}/doctors?page=1&pageSize=12`,
      { ...jsonHeaders(accessToken), tags: { name: 'search_doctors' } },
    );

    const ok = check(res, {
      'search 200': (r) => r.status === 200,
      'has items':  (r) => Array.isArray(JSON.parse(r.body)?.data?.items),
    });
    errorRate.add(!ok);
  });

  sleep(0.3);

  // ── 3. Get available slots ───────────────────────────────────────────────
  group('get_slots', () => {
    const date = new Date();
    date.setDate(date.getDate() + 7);
    const dateStr = date.toISOString().split('T')[0];

    const res = http.get(
      `${BASE_URL}/doctors/${DOCTOR_ID}/slots?date=${dateStr}`,
      { ...jsonHeaders(accessToken), tags: { name: 'get_slots' } },
    );

    check(res, {
      'slots 200': (r) => r.status === 200,
    });
    errorRate.add(res.status !== 200);
  });

  sleep(0.2);

  // ── 4. Create appointment ────────────────────────────────────────────────
  group('create_appointment', () => {
    const res = http.post(
      `${BASE_URL}/appointments`,
      JSON.stringify({
        doctorId:    DOCTOR_ID,
        scheduledAt: nextMonday(),
        reason:      'k6 load test consultation',
        isFirstVisit: false,
        isVirtual:   false,
      }),
      { ...jsonHeaders(accessToken), tags: { name: 'create_appointment' } },
    );

    const ok = check(res, {
      'create 201':      (r) => r.status === 201,
      'appointment id':  (r) => !!JSON.parse(r.body)?.data?.id,
    });
    errorRate.add(!ok);

    if (res.status === 201) {
      appointmentId = JSON.parse(res.body)?.data?.id;
    }
  });

  sleep(0.5);

  // ── 5. Cancel appointment (cleanup) ─────────────────────────────────────
  if (appointmentId) {
    group('cancel_appointment', () => {
      const res = http.put(
        `${BASE_URL}/appointments/${appointmentId}/cancel`,
        JSON.stringify({ reason: 'Load test cleanup — automated cancellation.' }),
        { ...jsonHeaders(accessToken), tags: { name: 'cancel_appointment' } },
      );

      const ok = check(res, {
        'cancel 200': (r) => r.status === 200,
      });
      errorRate.add(!ok);
    });
  }

  // Record end-to-end latency for the full booking flow
  bookingLatency.add(Date.now() - flowStart);

  sleep(1);
}
