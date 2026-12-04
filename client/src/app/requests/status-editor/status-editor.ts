import { Component, computed, input, linkedSignal, output } from '@angular/core';
import { NEXT_STATUSES, STATUS_LABELS } from '../request-labels';
import { RequestDto, RequestStatus } from '../request.models';

// The status choice of one table row: the allowed next statuses and a save button.
// It only displays and reports the choice. The list sends the update, because the list stays on screen
// even when this row does not (another page, filter or search), so the result is never lost.
@Component({
  selector: 'app-status-editor',
  templateUrl: './status-editor.html',
  styleUrl: './status-editor.css',
})
export class StatusEditor {
  readonly request = input.required<RequestDto>();
  readonly changedBy = input.required<string>();
  readonly saving = input(false);
  readonly save = output<RequestStatus>();
  // Clicked without an updater name, so the list can take the user to that field.
  readonly nameMissing = output<void>();

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly options = computed(() => NEXT_STATUSES[this.request().status]);

  // Nothing is chosen until the user picks a status, so a click alone never changes a request.
  // Cleared again whenever the row changes (after a success or a 409).
  protected readonly selected = linkedSignal<RequestDto, RequestStatus | null>({
    source: this.request,
    computation: () => null,
  });

  // What is still missing before the update can be sent.
  private readonly missing = computed(() =>
    this.changedBy().trim() === '' ? 'יש למלא קודם שם מעדכן' : !this.selected() ? 'יש לבחור סטטוס' : null,
  );

  // The button stays clickable, so a click always gets an answer: the update, or what is missing.
  // The message shows only after a click, and disappears by itself once the missing part is filled in.
  private readonly clicked = linkedSignal<RequestDto, boolean>({ source: this.request, computation: () => false });
  protected readonly message = computed(() => (this.clicked() ? this.missing() : null));

  protected submit(): void {
    const status = this.selected();
    if (this.saving()) {
      return;
    }
    if (this.missing() || !status) {
      this.clicked.set(true);
      if (this.changedBy().trim() === '') {
        this.nameMissing.emit();
      }
      return;
    }
    this.save.emit(status);
  }
}
