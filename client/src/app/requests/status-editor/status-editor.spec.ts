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
  const optionLabels = () => Array.from(select().options).map((o) => o.textContent?.trim());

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

  it('disables the button until the updater name is filled in', () => {
    render(request(), '');
    expect(saveButton().disabled).toBe(true);

    render(request(), '   ');
    expect(saveButton().disabled).toBe(true);

    render(request(), 'דנה');
    expect(saveButton().disabled).toBe(false);
  });

  it('reports the chosen status when the button is clicked', () => {
    render(request({ status: 'InProgress' }));
    select().value = 'Completed';
    select().dispatchEvent(new Event('change'));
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
