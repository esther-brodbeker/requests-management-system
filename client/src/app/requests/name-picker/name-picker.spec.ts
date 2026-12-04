import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { NamePicker } from './name-picker';

describe('NamePicker', () => {
  let fixture: ComponentFixture<NamePicker>;
  let control: FormControl<string>;

  const field = () => (fixture.nativeElement as HTMLElement).querySelector('input')!;
  const shown = () =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('li')).map((li) => li.textContent?.trim());

  function type(text: string) {
    field().value = text;
    field().dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function key(name: string) {
    field().dispatchEvent(new KeyboardEvent('keydown', { key: name, cancelable: true }));
    fixture.detectChanges();
  }

  beforeEach(() => {
    // jsdom does not lay out the page, so it has no scrollIntoView.
    Element.prototype.scrollIntoView = vi.fn();
    control = new FormControl('', { nonNullable: true });
    TestBed.configureTestingModule({ imports: [NamePicker] });
    fixture = TestBed.createComponent(NamePicker);
    fixture.componentRef.setInput('control', control);
    fixture.componentRef.setInput('inputId', 'org');
    fixture.componentRef.setInput('names', ['ברק ייעוץ', 'חברת ברק ייעוץ', 'אופק ביטוח']);
    fixture.detectChanges();
  });

  it('shows no list until the field is used, then all names on focus', () => {
    expect(shown()).toEqual([]);
    expect(field().getAttribute('aria-expanded')).toBe('false');

    field().dispatchEvent(new Event('focus'));
    fixture.detectChanges();
    expect(shown()).toEqual(['ברק ייעוץ', 'חברת ברק ייעוץ', 'אופק ביטוח']);
    expect(field().getAttribute('aria-expanded')).toBe('true');
  });

  it('shows the names that contain the text anywhere, and a click puts the full name in the field', () => {
    type('ברק');
    expect(shown()).toEqual(['ברק ייעוץ', 'חברת ברק ייעוץ']);

    (fixture.nativeElement as HTMLElement).querySelectorAll('li')[1].click();
    fixture.detectChanges();
    expect(control.value).toBe('חברת ברק ייעוץ');
    expect(shown()).toEqual([]);
  });

  it('moves with the arrows, picks with Enter and closes with Escape', () => {
    type('ברק');
    key('ArrowDown');
    key('ArrowDown');
    expect(field().getAttribute('aria-activedescendant')).toBe('org-names-1');

    key('Enter');
    expect(control.value).toBe('חברת ברק ייעוץ');
    expect(shown()).toEqual([]);

    type('א');
    key('Escape');
    expect(shown()).toEqual([]);
  });

  it('lets Enter submit the form when no name is highlighted', () => {
    type('ברק');
    const event = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true });
    field().dispatchEvent(event);

    expect(event.defaultPrevented).toBe(false);
    expect(control.value).toBe('ברק');
  });
});
