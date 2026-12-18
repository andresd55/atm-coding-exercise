import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AccountDto, Operation } from '../models/atm.models';
import { OperationForm } from './operation-form';

const accounts: AccountDto[] = [
  { id: 'a', name: 'Checking', balance: 100 },
  { id: 'b', name: 'Savings', balance: 0 },
];

describe('OperationForm', () => {
  let fixture: ComponentFixture<OperationForm>;
  let submitted: Operation[];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OperationForm],
    }).compileComponents();

    fixture = TestBed.createComponent(OperationForm);
    fixture.componentRef.setInput('accounts', accounts);
    fixture.componentRef.setInput('selectedAccountId', 'a');
    submitted = [];
    fixture.componentInstance.operationSubmitted.subscribe((operation) =>
      submitted.push(operation),
    );
    await fixture.whenStable();
  });

  const element = () => fixture.nativeElement as HTMLElement;

  async function setValue(selector: string, value: string): Promise<void> {
    const control = element().querySelector<HTMLInputElement | HTMLSelectElement>(selector)!;

    control.value = value;
    control.dispatchEvent(new Event(control instanceof HTMLSelectElement ? 'change' : 'input'));
    await fixture.whenStable();
  }

  const submitButton = () => element().querySelector<HTMLButtonElement>('button[type="submit"]')!;

  it.each(['0', '10.005', 'abc'])('rejects the amount %s with an inline message', async (value) => {
    await setValue('#amount', value);

    expect(submitButton().disabled).toBe(true);
    expect(element().querySelector('.field-error')).not.toBeNull();
  });

  it('emits a deposit for the entered amount', async () => {
    await setValue('#amount', '25.5');

    submitButton().click();

    expect(submitted).toEqual([{ kind: 'deposit', amount: 25.5 }]);
  });

  it('defaults a transfer to the other account', async () => {
    element().querySelectorAll<HTMLInputElement>('input[type="radio"]')[2].click();
    await fixture.whenStable();
    await setValue('#amount', '10');

    const options = Array.from(
      element().querySelectorAll<HTMLOptionElement>('#destination option'),
    ).map((option) => option.textContent?.trim());
    submitButton().click();

    expect(options).toEqual(['Savings']);
    expect(submitted).toEqual([{ kind: 'transfer', destinationAccountId: 'b', amount: 10 }]);
  });

  it('does not emit while busy', async () => {
    fixture.componentRef.setInput('busy', true);
    await setValue('#amount', '10');

    submitButton().click();

    expect(submitted).toEqual([]);
  });

  it('clears the amount on reset', async () => {
    await setValue('#amount', '10');

    fixture.componentInstance.reset();
    await fixture.whenStable();

    expect(element().querySelector<HTMLInputElement>('#amount')!.value).toBe('');
  });
});
