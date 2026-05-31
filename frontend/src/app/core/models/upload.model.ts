// ── Upload result ─────────────────────────────────────────────────────────────

export interface UploadResult {
  /** Public URL of the stored file (e.g. /uploads/avatars/2026/04/abc.jpg). */
  url: string;
  /** GUID-based file name on disk. */
  fileName: string;
  /** Size in bytes. */
  sizeBytes: number;
  /** Detected MIME type. */
  contentType: string;
}

// ── Upload state (used by components) ────────────────────────────────────────

export type UploadStatus = 'idle' | 'uploading' | 'success' | 'error';

export interface UploadState {
  status: UploadStatus;
  progress: number;   // 0–100
  error: string | null;
}
