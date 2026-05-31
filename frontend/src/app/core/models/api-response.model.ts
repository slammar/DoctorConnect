// ── API response envelope — mirrors backend ApiResponse<T> and PagedResultDto<T> ──

export interface ApiResponse<T> {
  success: boolean;
  message: string | null;
  data: T | null;
  /** Field-level validation errors. Only present on 400 responses. */
  errors: Record<string, string[]> | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

/** Pagination headers returned alongside paged list responses. */
export interface PaginationMeta {
  totalCount: number;
  totalPages: number;
}

/** Standard query parameters for any paginated endpoint. */
export interface PagedQuery {
  page?: number;
  pageSize?: number;
}

/** Wraps a paged HTTP response including headers meta. */
export interface PagedApiResult<T> {
  result: PagedResult<T>;
  meta: PaginationMeta;
}
