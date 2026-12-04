import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RequestDto, RequestStatus } from '../request.models';
import { StatusEditor } from './status-editor';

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

describe('StatusEditor', () => {
  let fixture: ComponentFixture<StatusEditor>;
  let saved: RequestStatus[];

  const element = <T extends Element>(selector: string) =>
    (fixture.nativeElement as HTMLElement).querySelector<T>(selector);
  const select = () => element<HTMLSelectElement>('select')!;
  const saveButton = () => element<HTMLButtonElement>('button')!;
  const message = () => element<HTMLElement>('.message[role="alert"]');
  // The status options, without the "choose" placeholder.
  const optionLabels = () =>
    Array.from(select().options)
      .filter((o) => o.value !== '')
      .map((o) => o.textContent?.trim());

  function choose(status: RequestStatus) {
    select().value = status;
    select().dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  function render(value: RequestDto, changedBy = 'דנה', saving = false) {
    fixture.componentRef.setInput('request', value);
    fixture.componentRef.setInput('changedBy', changedBy);
    fixture.componentRef.setInput('saving', saving);
    fixture.detectChanges();
  }

  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ imports: [StatusEditor] });
    fixture = TestBed.createComponent(StatusEditor);
    fixture.componentInstance.save.subscribe((status) => saved.push(status));
  });

  it('offers only the statuses the request can move to, and nothing for a completed request', () => {
    render(request({ status: 'New' }));
    expect(optionLabels()).toEqual(['בטיפול']);

    render(request({ status: 'InProgress' }));
    expect(optionLabels()).toEqual(['ממתינה', 'הושלמה']);

    render(request({ status: 'Waiting' }));
    expect(optionLabels()).toEqual(['בטיפול']);

    render(request({ status: 'Completed' }));
    expect(element('select')).toBeNull();
    expect(element('button')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('—');
  });

  it('starts with no status chosen, and a click without a choice says what is missing', () => {
    render(request({ status: 'InProgress' }));

    expect(select().value).toBe('');
    expect(select().selectedOptions[0].textContent?.trim()).toBe('בחרו סטטוס…');
    expect(saveButton().disabled).toBe(false);
    expect(message()).toBeNull();

    saveButton().click();
    fixture.detectChanges();
    expect(saved).toEqual([]);
    expect(message()?.textContent?.trim()).toBe('יש לבחור סטטוס');

    choose('Waiting');
    expect(message()).toBeNull();
  });

  it('clears the choice and the message when the row is replaced (after a success or a 409)', () => {
    render(request({ status: 'InProgress' }));
    saveButton().click();
    choose('Completed');

    render(request({ status: 'Waiting', rowVersion: 'AAAAAAAAB9X=' }));
    expect(select().value).toBe('');
    expect(message()).toBeNull();
  });

  it('without an updater name, a click says so, asks for the name field and sends nothing', () => {
    let nameRequests = 0;
    fixture.componentInstance.nameMissing.subscribe(() => nameRequests++);
    const value = request();
    render(value, '   ');
    choose('InProgress');

    saveButton().click();
    fixture.detectChanges();
    expect(saved).toEqual([]);
    expect(nameRequests).toBe(1);
    expect(message()?.textContent?.trim()).toBe('יש למלא קודם שם מעדכן');

    render(value, 'דנה');
    expect(message()).toBeNull();
  });

  it('reports the chosen status when the button is clicked', () => {
    render(request({ status: 'InProgress' }));
    choose('Completed');
    saveButton().click();

    expect(saved).toEqual(['Completed']);
  });

  it('shows the saving state and reports nothing while saving', () => {
    render(request(), 'דנה', true);

    expect(saveButton().textContent?.trim()).toBe('שומר…');
    expect(saveButton().disabled).toBe(true);
    expect(select().disabled).toBe(true);
    saveButton().click();
    expect(saved).toEqual([]);

    render(request(), 'דנה', false);
    expect(saveButton().textContent?.trim()).toBe('עדכן');
    expect(select().disabled).toBe(false);
  });
});
