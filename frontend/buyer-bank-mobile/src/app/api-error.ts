import { HttpErrorResponse } from '@angular/common/http';

export function apiErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Unexpected error.';
  if (error.status === 0) return 'The bank is not reachable. Check the network and try again.';

  const body = error.error as { title?: string; code?: string; errors?: Record<string, string[]> } | null;
  const details = Object.values(body?.errors ?? {}).flat();
  return [body?.title ?? `Request failed (HTTP ${error.status}).`, ...details].join(' ');
}
