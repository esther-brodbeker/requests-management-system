import { HttpErrorResponse } from '@angular/common/http';
import { isConnectionError, problemOf, validationDetails } from './http-errors';
import { STATUS_LABELS } from './request-labels';
import { RequestDto, RequestStatus } from './request.models';

// The outcome of one status change, for the list to show.
// request: the request as it is now on the server (after a success or a 409), to replace the row.
export interface StatusUpdateResult {
  ok: boolean;
  message: string;
  details?: string[];
  traceId?: string;
  request?: RequestDto;
}

export function toUpdatedResult(updated: RequestDto): StatusUpdateResult {
  return { ok: true, message: `פנייה ${updated.id} עודכנה ל'${STATUS_LABELS[updated.status]}'`, request: updated };
}

// Turns a failed update into a message. A 409 also returns the current request, so the row shows the real state.
export function toUpdateResult(request: RequestDto, target: RequestStatus, error: unknown): StatusUpdateResult {
  const failed = (message: string, extra: Partial<StatusUpdateResult> = {}): StatusUpdateResult => ({
    ok: false,
    message,
    ...extra,
  });

  if (!(error instanceof HttpErrorResponse)) {
    return failed(`עדכון פנייה ${request.id} נכשל`);
  }
  if (isConnectionError(error)) {
    return failed('אין חיבור לשרת. הסטטוס לא עודכן');
  }

  const problem = problemOf(error);
  switch (error.status) {
    case 409: {
      // Someone else saved a change first. The user decides again; nothing is sent automatically.
      const current = problem?.currentRequest;
      const status = current ? ` הסטטוס הנוכחי: '${STATUS_LABELS[current.status]}'.` : '';
      return failed(`פנייה ${request.id} עודכנה בינתיים על ידי משתמש אחר.${status} בדקו ובחרו שוב`, {
        request: current,
      });
    }
    case 400: {
      if (problem?.currentStatus) {
        const allowed = problem.allowedStatuses ?? [];
        const next = allowed.length
          ? `אפשר לעבור ל: ${allowed.map((s) => STATUS_LABELS[s]).join(', ')}`
          : 'אין מעבר אפשרי מהסטטוס הזה';
        return failed(
          `לא ניתן לעבור מ'${STATUS_LABELS[problem.currentStatus]}' ל'${STATUS_LABELS[target]}'. ${next}`,
        );
      }
      return failed('הבקשה לא תקינה:', { details: validationDetails(problem) });
    }
    case 404:
      return failed(`פנייה ${request.id} לא נמצאה`);
    default:
      return failed(`עדכון פנייה ${request.id} נכשל`, { traceId: problem?.traceId });
  }
}
