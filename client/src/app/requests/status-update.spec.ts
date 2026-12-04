import { HttpErrorResponse } from '@angular/common/http';
import { RequestDto } from './request.models';
import { toUpdateResult, toUpdatedResult } from './status-update';

function request(overrides: Partial<RequestDto> = {}): RequestDto {
  return {
    id: 7,
    title: 'פנייה 7',
    organizationName: 'ארגון',
    status: 'New',
    priority: 'High',
    assignedTo: null,
    createdAt: '2026-11-30T10:00:00Z',
    updatedAt: '2026-11-30T12:00:00Z',
    rowVersion: 'AAAAAAAAB9E=',
    ...overrides,
  };
}

const httpError = (status: number, error: unknown = null) => new HttpErrorResponse({ status, error });

describe('status update results', () => {
  it('reports a success with the updated request', () => {
    const updated = request({ status: 'Completed', rowVersion: 'AAAAAAAAB9I=' });
    expect(toUpdatedResult(updated)).toEqual({ ok: true, message: "פנייה 7 עודכנה ל'הושלמה'", request: updated });
  });

  it('reports a 409 with the current status and returns the current request', () => {
    const current = request({ status: 'Waiting', rowVersion: 'AAAAAAAAB9X=' });
    expect(toUpdateResult(request(), 'InProgress', httpError(409, { currentRequest: current }))).toEqual({
      ok: false,
      message: "פנייה 7 עודכנה בינתיים על ידי משתמש אחר. הסטטוס הנוכחי: 'ממתינה'. בדקו ובחרו שוב",
      request: current,
    });
  });

  it('explains an invalid transition with the statuses the server allows', () => {
    const error = httpError(400, { currentStatus: 'InProgress', allowedStatuses: ['Waiting', 'Completed'] });
    expect(toUpdateResult(request(), 'New', error)).toEqual({
      ok: false,
      message: "לא ניתן לעבור מ'בטיפול' ל'חדשה'. אפשר לעבור ל: ממתינה, הושלמה",
    });

    const fromCompleted = httpError(400, { currentStatus: 'Completed', allowedStatuses: [] });
    expect(toUpdateResult(request(), 'InProgress', fromCompleted).message).toBe(
      "לא ניתן לעבור מ'הושלמה' ל'בטיפול'. אין מעבר אפשרי מהסטטוס הזה",
    );
  });

  it('maps validation, not found, connection and server errors to messages', () => {
    const validation = httpError(400, {
      errors: { ChangedBy: ['ChangedBy is required.'], Status: ['Status is invalid.'] },
    });
    expect(toUpdateResult(request(), 'InProgress', validation)).toEqual({
      ok: false,
      message: 'הבקשה לא תקינה:',
      details: ['ChangedBy is required.', 'Status is invalid.'],
    });

    expect(toUpdateResult(request(), 'InProgress', httpError(404)).message).toBe('פנייה 7 לא נמצאה');
    expect(toUpdateResult(request(), 'InProgress', httpError(0)).message).toBe('אין חיבור לשרת. הסטטוס לא עודכן');
    expect(toUpdateResult(request(), 'InProgress', httpError(502)).message).toBe('אין חיבור לשרת. הסטטוס לא עודכן');
    expect(toUpdateResult(request(), 'InProgress', httpError(500, { traceId: '00-abc-01' }))).toEqual({
      ok: false,
      message: 'עדכון פנייה 7 נכשל',
      traceId: '00-abc-01',
    });
  });
});
