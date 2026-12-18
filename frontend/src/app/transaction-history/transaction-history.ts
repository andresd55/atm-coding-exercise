import { Component, computed, input } from '@angular/core';
import { AccountDto, TransactionDto } from '../models/atm.models';
import { formatAmount, formatDate } from '../utils/format';

interface TransactionRow {
  id: string;
  label: string;
  incoming: boolean;
  amount: number;
  createdAtUtc: string;
}

@Component({
  selector: 'app-transaction-history',
  styleUrl: './transaction-history.css',
  templateUrl: './transaction-history.html',
})
export class TransactionHistory {
  readonly transactions = input.required<TransactionDto[]>();
  readonly accounts = input.required<AccountDto[]>();
  readonly selectedAccount = input<AccountDto | undefined>();
  readonly loading = input(false);

  protected readonly formatAmount = formatAmount;
  protected readonly formatDate = formatDate;

  protected readonly rows = computed<TransactionRow[]>(() => {
    const selectedId = this.selectedAccount()?.id;

    return this.transactions().map((transaction) => ({
      id: transaction.id,
      label: this.labelFor(transaction, selectedId),
      incoming: transaction.destinationAccountId === selectedId,
      amount: transaction.amount,
      createdAtUtc: transaction.createdAtUtc,
    }));
  });

  private labelFor(transaction: TransactionDto, selectedId: string | undefined): string {
    switch (transaction.type) {
      case 'Deposit':
        return 'Deposit';

      case 'Withdrawal':
        return 'Withdrawal';

      case 'Transfer': {
        const outgoing = transaction.sourceAccountId === selectedId;
        const counterpartyId = outgoing
          ? transaction.destinationAccountId
          : transaction.sourceAccountId;
        const counterpartyName =
          this.accounts().find((account) => account.id === counterpartyId)?.name ??
          'another account';

        return outgoing ? `Transfer to ${counterpartyName}` : `Transfer from ${counterpartyName}`;
      }
    }
  }
}
