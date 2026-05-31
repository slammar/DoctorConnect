import { HttpParams } from '@angular/common/http';
import { ApiResponse } from '../models/api-response.model';

export function unwrap<T>(res: ApiResponse<T>): T {
  if (!res.success || res.data === null || res.data === undefined)
    throw new Error(res.message ?? 'API error');
  return res.data;
}

export function buildParams(query: object): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== null && value !== '')
      params = params.set(key, String(value));
  }
  return params;
}
