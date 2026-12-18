import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AtmDashboard } from './dashboard';

const accounts = [
  { id: 'a', name: 'Checking', balance: 100 },
  { id: 'b', name: 'Savings', balance: 0 },
];

const historyUrl = (id: string) => `/api/accounts/${id}/transactions`;

describe('AtmDashboard', () => {
  let fixture: ComponentFixture<AtmDashboard>;
  let http: HttpTestingController;

  const element = () => fixture.nativeElement as HTMLElement;

  // HttpClient keeps the fixture unstable while a request is in flight, so
  // the tests yield to the event loop instead of awaiting whenStable().
  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
  }

  async function loadInitialData(history: unknown[] = []): Promise<void> {
    fixture.detectChanges();
    await settle();
    http.expectOne('/api/accounts').flush(accounts);
    await settle();
    http.expectOne((request) => request.url === historyUrl('a')).flush(history);
    await settle();
  }

  async function submitDeposit(amount: string): Promise<void> {
    const input = element().querySelector<HTMLInputElement>('#amount')!;
    input.value = amount;
    input.dispatchEvent(new Event('input'));
    await settle();
    element().querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await settle();
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AtmDashboard],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(AtmDashboard);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows the accounts and the history of the first account', async () => {
    await loadInitialData();

    expect(element().textContent).toContain('Checking');
    expect(element().textContent).toContain('100.00');
    expect(element().textContent).toContain('No transactions in this account yet.');
  });

  it('submits a deposit and refreshes balances and history without hiding the list', async () => {
    const earlier = {
      id: 't1',
      type: 'Deposit',
      amount: 100,
      sourceAccountId: null,
      destinationAccountId: 'a',
      createdAtUtc: '2026-01-15T10:30:00Z',
    };
    const latest = { ...earlier, id: 't2', amount: 25, createdAtUtc: '2026-01-15T10:31:00Z' };
    const rows = () => element().querySelectorAll('.transaction-row').length;

    await loadInitialData([earlier]);

    await submitDeposit('25');

    const post = http.expectOne('/api/transactions/deposit');
    expect(post.request.body).toEqual({ accountId: 'a', amount: 25 });
    post.flush({});
    await settle();

    http.expectOne('/api/accounts').flush([{ ...accounts[0], balance: 125 }, accounts[1]]);
    await settle();

    // While the history is refreshed the current rows stay visible (no flicker).
    expect(rows()).toBe(1);
    expect(element().textContent).not.toContain('Loading transactions');

    http.expectOne((request) => request.url === historyUrl('a')).flush([latest, earlier]);
    await settle();

    expect(rows()).toBe(2);
    expect(element().textContent).toContain('Deposit completed.');
    expect(element().textContent).toContain('125.00');
  });

  it('shows the API problem detail and re-syncs with the server when an operation fails', async () => {
    await loadInitialData();

    await submitDeposit('25');
    http
      .expectOne('/api/transactions/deposit')
      .flush(
        { title: 'Invalid operation', detail: 'Insufficient funds.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle();

    http.expectOne('/api/accounts').flush(accounts);
    await settle();
    http.expectOne((request) => request.url === historyUrl('a')).flush([]);
    await settle();

    const alert = element().querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('Insufficient funds.');
  });

  it('loads the history of the account the user selects', async () => {
    await loadInitialData();

    element().querySelectorAll<HTMLButtonElement>('.account-card')[1].click();
    await settle();

    http
      .expectOne((request) => request.url === historyUrl('b'))
      .flush([
        {
          id: 't1',
          type: 'Transfer',
          amount: 10,
          sourceAccountId: 'a',
          destinationAccountId: 'b',
          createdAtUtc: '2026-01-15T10:30:00Z',
        },
      ]);
    await settle();

    expect(element().textContent).toContain('Transfer from Checking');
  });
});
