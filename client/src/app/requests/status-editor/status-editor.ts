import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { NEXT_STATUSES, STATUS_LABELS } from '../request-labels';
import { ProblemDetails, RequestDto, RequestStatus } from '../request.models';
import { RequestsApiService } from '../requests-api.service';

// The outcome of one status change, for the list to show.
// request: the request as it is now on the server (after a success or a 409), to replace the row.
export interface StatusUpdateResult {
  ok: boolean;
  message: string;
  details?: string[];
  traceId?: string;
  request?: RequestDto;
}

// Changes the status of one request (one table row): the allowed next statuses, a save button and its state.
@Component({
  selector: 'app-status-editor',
  templateUrl: './status-editor.html',
  styleUrl: './status-editor.css',
})
export class StatusEditor {
  private readonly api = inject(RequestsApiService);

  readonly request = input.required<RequestDto>();
  readonly changedBy = input.required<string>();
  readonly finished = output<StatusUpdateResult>();

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly options = computed(() => NEXT_STATUSES[this.request().status]);

  // Starts again from the first option whenever the row changes (after a success or a 409).
  protected readonly selected = linkedSignal(() => this.options()[0]);
  protected readonly saving = signal(false);
  protected readonly canSave = computed(() => !this.saving() && this.changedBy().trim() !== '' && !!this.selected());

  protected save(): void {
    const status = this.selected();
    if (!this.canSave() || !status) {
      return; // also stops a second click while the first update is saving
    }

    const request = this.request();
    this.saving.set(true);
    this.api
      .updateStatus(request.id, { status, rowVersion: request.rowVersion, changedBy: this.changedBy().trim() })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (updated) =>
          this.finished.emit({
            ok: true,
            message: `פנייה ${updated.id} עודכנה ל'${STATUS_LABELS[updated.status]}'`,
            request: updated,
          }),
        error: (error: unknown) => this.finished.emit(toUpdateResult(request, status, error)),
      });
  }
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

  if (error.status === 0 || error.status === 502 || error.status === 503 || error.status === 504) {
    return failed('אין חיבור לשרת. הסטטוס לא עודכן');
  }

  const problem = (typeof error.error === 'object' ? error.error : null) as ProblemDetails | null;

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
      const details = problem?.errors ? Object.values(problem.errors).flat() : [problem?.detail ?? ''];
      return failed('הבקשה לא תקינה:', { details: [...new Set(details)].filter(Boolean) });
    }
    case 404:
      return failed(`פנייה ${request.id} לא נמצאה`);
    default:
      return failed(`עדכון פנייה ${request.id} נכשל`, { traceId: problem?.traceId });
  }
}
