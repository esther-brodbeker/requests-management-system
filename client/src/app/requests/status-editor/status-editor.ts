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

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly options = computed(() => NEXT_STATUSES[this.request().status]);

  // Starts again from the first option whenever the row changes (after a success or a 409).
  protected readonly selected = linkedSignal(() => this.options()[0]);
  protected readonly canSave = computed(() => !this.saving() && this.changedBy().trim() !== '' && !!this.selected());

  protected submit(): void {
    const status = this.selected();
    if (this.canSave() && status) {
      this.save.emit(status);
    }
  }
}
