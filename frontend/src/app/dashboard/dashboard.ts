import { Component, OnInit, inject, computed, signal, viewChild } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AccountsOverview } from '../accounts-overview/accounts-overview';
import { AccountDto, Operation, TransactionDto } from '../models/atm.models';
import { OperationForm } from '../operation-form/operation-form';
import { AtmApiService } from '../services/atm-api.service';
import { TransactionHistory } from '../transaction-history/transaction-history';
import { getErrorMessage } from '../utils/api-error';

@Component({
  selector: 'app-atm-dashboard',
  imports: [AccountsOverview, OperationForm, TransactionHistory],
  styleUrl: './dashboard.css',
  templateUrl: './dashboard.html',
})
export class AtmDashboard implements OnInit {
  private readonly api = inject(AtmApiService);
  private readonly operationForm = viewChild(OperationForm);

  protected readonly accounts = signal<AccountDto[]>([]);
  protected readonly transactions = signal<TransactionDto[]>([]);
  protected readonly selectedAccountId = signal('');
  protected readonly isLoading = signal(false);
  protected readonly isHistoryLoading = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);

  protected readonly selectedAccount = computed(() =>
    this.accounts().find((account) => account.id === this.selectedAccountId()),
  );

  ngOnInit(): void {
    void this.loadDashboard();
  }

  protected selectAccount(accountId: string): void {
    if (accountId === this.selectedAccountId()) {
      return;
    }

    this.selectedAccountId.set(accountId);
    this.successMessage.set(null);
    this.errorMessage.set(null);
    // Do not show the previous account's transactions while the new ones load.
    this.transactions.set([]);

    void this.loadHistory(accountId);
  }

  protected async submitOperation(operation: Operation): Promise<void> {
    this.isSubmitting.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    try {
      await this.execute(this.selectedAccountId(), operation);

      this.successMessage.set(this.successText(operation));
      this.operationForm()?.reset();
    } catch (error: unknown) {
      this.errorMessage.set(getErrorMessage(error));
    } finally {
      // Re-sync with the server after every attempt: a failure can mean the data changed.
      await this.loadDashboard();
      this.isSubmitting.set(false);
    }
  }

  private async execute(accountId: string, operation: Operation): Promise<void> {
    switch (operation.kind) {
      case 'deposit':
        await firstValueFrom(this.api.deposit({ accountId, amount: operation.amount }));
        break;

      case 'withdrawal':
        await firstValueFrom(this.api.withdraw({ accountId, amount: operation.amount }));
        break;

      case 'transfer':
        await firstValueFrom(
          this.api.transfer({
            sourceAccountId: accountId,
            destinationAccountId: operation.destinationAccountId,
            amount: operation.amount,
          }),
        );
        break;
    }
  }

  private successText(operation: Operation): string {
    switch (operation.kind) {
      case 'deposit':
        return 'Deposit completed.';

      case 'withdrawal':
        return 'Withdrawal completed.';

      case 'transfer':
        return 'Transfer completed.';
    }
  }

  private async loadDashboard(): Promise<void> {
    this.isLoading.set(true);

    try {
      const accounts = await firstValueFrom(this.api.getAccounts());
      this.accounts.set(accounts);

      const selectedAccount =
        accounts.find((account) => account.id === this.selectedAccountId()) ?? accounts[0];

      this.selectedAccountId.set(selectedAccount?.id ?? '');

      await this.loadHistory(selectedAccount?.id ?? '');
    } catch (error: unknown) {
      this.errorMessage.set(getErrorMessage(error));
    } finally {
      this.isLoading.set(false);
    }
  }

  private async loadHistory(accountId: string): Promise<void> {
    if (!accountId) {
      this.transactions.set([]);
      return;
    }

    this.isHistoryLoading.set(true);

    try {
      const transactions = await firstValueFrom(this.api.getTransactions(accountId));

      // Ignore stale responses if another account was selected meanwhile.
      if (accountId === this.selectedAccountId()) {
        this.transactions.set(transactions);
      }
    } catch (error: unknown) {
      if (accountId === this.selectedAccountId()) {
        this.errorMessage.set(getErrorMessage(error));
      }
    } finally {
      this.isHistoryLoading.set(false);
    }
  }
}
