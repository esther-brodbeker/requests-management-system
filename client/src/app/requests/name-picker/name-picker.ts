import { Component, computed, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';

// A text field with a list of names under it. The list shows the names that contain the typed text,
// anywhere in the name, so "ברק" also finds "חברת ברק ייעוץ". Picking a name puts the full name in the field.
// The field still accepts free text. Keyboard: arrows move in the list, Enter picks, Escape closes.
@Component({
  selector: 'app-name-picker',
  imports: [ReactiveFormsModule],
  templateUrl: './name-picker.html',
  styleUrl: './name-picker.css',
})
export class NamePicker {
  readonly control = input.required<FormControl<string>>();
  readonly names = input<readonly string[]>([]);
  readonly inputId = input.required<string>();
  readonly maxLength = input(200);

  protected readonly open = signal(false);
  protected readonly activeIndex = signal(-1);
  private readonly text = signal('');

  protected readonly matches = computed(() => {
    const text = this.text().trim();
    return text ? this.names().filter((name) => name.includes(text)) : this.names();
  });

  protected readonly listId = computed(() => `${this.inputId()}-names`);
  protected readonly activeId = computed(() =>
    this.open() && this.activeIndex() >= 0 ? `${this.listId()}-${this.activeIndex()}` : null,
  );

  protected show(): void {
    this.text.set(this.control().value);
    this.activeIndex.set(-1);
    this.open.set(true);
  }

  protected close(): void {
    this.open.set(false);
  }

  protected pick(name: string): void {
    this.control().setValue(name);
    this.close();
  }

  protected onKeydown(event: KeyboardEvent): void {
    const count = this.matches().length;
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        event.preventDefault();
        if (!this.open()) {
          this.show();
        }
        if (count) {
          const step = event.key === 'ArrowDown' ? 1 : -1;
          this.activeIndex.set((this.activeIndex() + step + count) % count);
          document.getElementById(this.activeId() ?? '')?.scrollIntoView({ block: 'nearest' });
        }
        break;
      }
      case 'Enter':
        // With a highlighted name, Enter picks it. Otherwise Enter submits the filter form as before.
        if (this.open() && this.activeIndex() >= 0 && this.activeIndex() < count) {
          event.preventDefault();
          this.pick(this.matches()[this.activeIndex()]);
        }
        break;
      case 'Escape':
        this.close();
        break;
    }
  }
}
