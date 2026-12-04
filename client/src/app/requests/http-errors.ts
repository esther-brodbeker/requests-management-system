import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './request.models';

// A failed load, ready to show: a title, the server's field messages, and a trace id for the server log.
export interface LoadError {
  title: string;
  details: string[];
  traceId?: string;
}

// Turns an HTTP error into a message for the user, the same way on every part of the screen.
// failedTitle: what could not be loaded. notFoundTitle: the message for a 404, where one is expected.
export function toLoadError(error: unknown, failedTitle: string, notFoundTitle?: string): LoadError {
  if (!(error instanceof HttpErrorResponse)) {
    return { title: failedTitle, details: [] };
  }

  // 0: the browser got no response. 502–504: the dev server proxy could not reach the API.
  if (error.status === 0 || error.status === 502 || error.status === 503 || error.status === 504) {
    return { title: 'אין חיבור לשרת', details: [] };
  }

  if (error.status === 404 && notFoundTitle) {
    return { title: notFoundTitle, details: [] };
  }

  const problem = (typeof error.error === 'object' ? error.error : null) as ProblemDetails | null;
  if (error.status === 400) {
    // A message that applies to several fields (such as an invalid date range) is shown once.
    const details = problem?.errors ? Object.values(problem.errors).flat() : [problem?.detail ?? ''];
    return { title: 'הבקשה לא תקינה:', details: [...new Set(details)].filter(Boolean) };
  }

  return { title: failedTitle, details: [], traceId: problem?.traceId };
}
