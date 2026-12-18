import { Component, computed, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AccountDto, Operation } from '../models/atm.models';

// Digits with at most two decimals. Validating the text avoids floating point checks.
const AMOUNT_PATTERN = /^\d+(\.\d{1,2})?$/;

@Component({
  selector: 'app-operation-form',
  imports: [FormsModule],
  styleUrl: './operation-form.css',
  templateUrl: './operation-form.html',
})
export class OperationForm {
  readonly accounts = input.required<AccountDto[]>();
  readonly selectedAccountId = input.required<string>();
  readonly busy = input(false);
  readonly operationSubmitted = output<Operation>();

  protected readonly operations: { kind: Operation['kind']; label: string }[] = [
    { kind: 'deposit', label: 'Deposit' },
    { kind: 'withdrawal', label: 'Withdraw' },
    { kind: 'transfer', label: 'Transfer' },
  ];

  protected readonly kind = signal<Operation['kind']>('deposit');
  protected readonly amount = signal('');
  private readonly chosenDestinationId = signal('');

  protected readonly selectedAccount = computed(() =>
    this.accounts().find((account) => account.id === this.selectedAccountId()),
  );

  protected readonly destinationOptions = computed(() =>
    this.accounts().filter((account) => account.id !== this.selectedAccountId()),
  );

  protected readonly destinationId = computed(() => {
    const options = this.destinationOptions();

    return (
      options.find((account) => account.id === this.chosenDestinationId())?.id ??
      options[0]?.id ??
      ''
    );
  });

  protected readonly amountError = computed(() => {
    const text = this.amount().trim();

    if (text === '') {
      return null;
    }

    if (!AMOUNT_PATTERN.test(text)) {
      return 'Enter a valid amount with up to two decimal places.';
    }

    return Number(text) > 0 ? null : 'The amount must be greater than zero.';
  });

  protected readonly canSubmit = computed(
    () =>
      this.selectedAccount() !== undefined &&
      this.amount().trim() !== '' &&
      this.amountError() === null &&
      !this.busy() &&
      (this.kind() !== 'transfer' || this.destinationId() !== ''),
  );

  protected readonly submitLabel = computed(() => {
    if (this.busy()) {
      return 'Processing…';
    }

    const source = this.selectedAccount()?.name ?? 'account';

    switch (this.kind()) {
      case 'deposit':
        return `Deposit to ${source}`;

      case 'withdrawal':
        return `Withdraw from ${source}`;

      case 'transfer': {
        const destination = this.destinationOptions().find(
          (account) => account.id === this.destinationId(),
        );

        return `Transfer to ${destination?.name ?? 'account'}`;
      }
    }
  });

  reset(): void {
    this.amount.set('');
  }

  protected setDestination(accountId: string): void {
    this.chosenDestinationId.set(accountId);
  }

  protected submit(): void {
    if (!this.canSubmit()) {
      return;
    }

    const kind = this.kind();
    const amount = Number(this.amount().trim());

    this.operationSubmitted.emit(
      kind === 'transfer'
        ? { kind, destinationAccountId: this.destinationId(), amount }
        : { kind, amount },
    );
  }
}
