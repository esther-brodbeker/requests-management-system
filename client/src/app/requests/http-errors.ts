import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './request.models';

// A failed load, ready to show: a title, the server's field messages, and a trace id for the server log.
// retryable: false for a 400, where sending the same request again cannot help.
export interface LoadError {
  title: string;
  details: string[];
  traceId?: string;
  retryable: boolean;
}

// 0: the browser got no response. 502–504: the dev server proxy could not reach the API.
export function isConnectionError(error: HttpErrorResponse): boolean {
  return error.status === 0 || error.status === 502 || error.status === 503 || error.status === 504;
}

// The ProblemDetails body of an error response, if the server sent one.
export function problemOf(error: HttpErrorResponse): ProblemDetails | null {
  return typeof error.error === 'object' ? (error.error as ProblemDetails | null) : null;
}

// The messages of a 400 response. A message that applies to several fields (such as an invalid date range)
// is shown once.
export function validationDetails(problem: ProblemDetails | null): string[] {
  const details = problem?.errors ? Object.values(problem.errors).flat() : [problem?.detail ?? ''];
  return [...new Set(details)].filter(Boolean);
}

// Turns a failed load into a message for the user, the same way on every part of the screen.
// failedTitle: what could not be loaded. notFoundTitle: the message for a 404, where one is expected.
export function toLoadError(error: unknown, failedTitle: string, notFoundTitle?: string): LoadError {
  if (!(error instanceof HttpErrorResponse)) {
    return { title: failedTitle, details: [], retryable: true };
  }
  if (isConnectionError(error)) {
    return { title: 'אין חיבור לשרת', details: [], retryable: true };
  }
  if (error.status === 404 && notFoundTitle) {
    return { title: notFoundTitle, details: [], retryable: true };
  }

  const problem = problemOf(error);
  if (error.status === 400) {
    return { title: 'הבקשה לא תקינה:', details: validationDetails(problem), retryable: false };
  }
  return { title: failedTitle, details: [], traceId: problem?.traceId, retryable: true };
}
