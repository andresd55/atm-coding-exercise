import { HttpErrorResponse } from '@angular/common/http';

interface ProblemDetailsBody {
  detail?: unknown;
  title?: unknown;
}

export function getErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'An unexpected error occurred.';
  }

  if (error.status === 0) {
    return 'Unable to reach the API. Make sure the backend is running.';
  }

  const problem = error.error as ProblemDetailsBody | null;

  if (typeof problem?.detail === 'string') {
    return problem.detail;
  }

  if (typeof problem?.title === 'string') {
    return problem.title;
  }

  return `The request failed (HTTP ${error.status}).`;
}
