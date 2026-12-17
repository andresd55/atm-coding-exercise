import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { AtmApiService } from '../services/atm-api.service';
import {
  AccountDto,
  TransactionDto,
  TransactionType,
} from '../models/atm.models';

type OperationKind = 'deposit' | 'withdrawal' | 'transfer';

@Component({
  selector: 'app-atm-dashboard',
  imports: [FormsModule],
  styleUrl: './dashboard.css',
  templateUrl: './dashboard.html',
})
export class AtmDashboard implements OnInit {
  private readonly api = inject(AtmApiService);

  protected readonly transactionType = TransactionType;
  protected readonly accounts = signal<AccountDto[]>([]);
  protected readonly transactions = signal<TransactionDto[]>([]);
  protected readonly selectedAccountId = signal('');
  protected readonly destinationAccountId = signal('');
  protected readonly operation = signal<OperationKind>('deposit');
  protected readonly amount = signal<number | null>(null);
  protected readonly isLoading = signal(false);
  protected readonly isHistoryLoading = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);

  private readonly amountFormatter = new Intl.NumberFormat('es-CO', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });

  private readonly dateFormatter = new Intl.DateTimeFormat('es-CO', {
    dateStyle: 'medium',
    timeStyle: 'short',
  });

  ngOnInit(): void {
    void this.loadDashboard();
  }

  protected selectedAccount(): AccountDto | undefined {
    return this.accounts().find(
      (account) => account.id === this.selectedAccountId(),
    );
  }

  protected selectAccount(accountId: string): void {
    this.selectedAccountId.set(accountId);
    this.successMessage.set(null);
    this.errorMessage.set(null);

    if (this.destinationAccountId() === accountId) {
      const otherAccount = this.accounts().find(
        (account) => account.id !== accountId,
      );

      this.destinationAccountId.set(otherAccount?.id ?? '');
    }

    void this.loadHistory(accountId);
  }

  protected setOperation(value: string): void {
    if (
      value === 'deposit' ||
      value === 'withdrawal' ||
      value === 'transfer'
    ) {
      this.operation.set(value);
      this.errorMessage.set(null);
      this.successMessage.set(null);
    }
  }

  protected async submitOperation(): Promise<void> {
    const sourceAccountId = this.selectedAccountId();
    const amount = this.amount();

    if (!sourceAccountId || amount === null) {
      this.errorMessage.set('Selecciona una cuenta e ingresa un importe.');
      return;
    }

    if (!Number.isFinite(amount) || amount <= 0) {
      this.errorMessage.set('El importe debe ser mayor que cero.');
      return;
    }

    const destinationAccountId = this.destinationAccountId();

    if (
      this.operation() === 'transfer' &&
      (!destinationAccountId || destinationAccountId === sourceAccountId)
    ) {
      this.errorMessage.set('Selecciona una cuenta destino diferente.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    try {
      switch (this.operation()) {
        case 'deposit':
          await firstValueFrom(
            this.api.deposit({ accountId: sourceAccountId, amount }),
          );
          this.successMessage.set('Depósito completado.');
          break;

        case 'withdrawal':
          await firstValueFrom(
            this.api.withdraw({ accountId: sourceAccountId, amount }),
          );
          this.successMessage.set('Retiro completado.');
          break;

        case 'transfer':
          await firstValueFrom(
            this.api.transfer({
              sourceAccountId,
              destinationAccountId,
              amount,
            }),
          );
          this.successMessage.set('Transferencia completada.');
          break;
      }

      this.amount.set(null);
      await this.loadDashboard();
    } catch (error: unknown) {
      this.errorMessage.set(this.getErrorMessage(error));
    } finally {
      this.isSubmitting.set(false);
    }
  }

  protected transactionLabel(transaction: TransactionDto): string {
    switch (transaction.type) {
      case TransactionType.Deposit:
        return 'Depósito';

      case TransactionType.Withdrawal:
        return 'Retiro';

      case TransactionType.Transfer: {
        const outgoing =
          transaction.sourceAccountId === this.selectedAccountId();
        const counterpartyId = outgoing
          ? transaction.destinationAccountId
          : transaction.sourceAccountId;
        const counterpartyName =
          this.accounts().find((account) => account.id === counterpartyId)
            ?.name ?? 'otra cuenta';

        return outgoing
          ? `Transferencia a ${counterpartyName}`
          : `Transferencia de ${counterpartyName}`;
      }

      default:
        return 'Movimiento';
    }
  }

  protected isIncoming(transaction: TransactionDto): boolean {
    return (
      transaction.destinationAccountId === this.selectedAccountId()
    );
  }

  protected formatAmount(amount: number): string {
    return this.amountFormatter.format(amount);
  }

  protected formatDate(value: string): string {
    return this.dateFormatter.format(new Date(value));
  }

  private async loadDashboard(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    try {
      const accounts = await firstValueFrom(this.api.getAccounts());
      this.accounts.set(accounts);

      const currentAccountId = this.selectedAccountId();
      const selectedAccount =
        accounts.find((account) => account.id === currentAccountId) ??
        accounts[0];

      this.selectedAccountId.set(selectedAccount?.id ?? '');

      const currentDestinationId = this.destinationAccountId();
      const destinationIsValid = accounts.some(
        (account) =>
          account.id === currentDestinationId &&
          account.id !== selectedAccount?.id,
      );

      if (!destinationIsValid) {
        const otherAccount = accounts.find(
          (account) => account.id !== selectedAccount?.id,
        );

        this.destinationAccountId.set(otherAccount?.id ?? '');
      }

      if (selectedAccount) {
        await this.loadHistory(selectedAccount.id);
      } else {
        this.transactions.set([]);
      }
    } catch (error: unknown) {
      this.errorMessage.set(this.getErrorMessage(error));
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
      const transactions = await firstValueFrom(
        this.api.getTransactions(accountId),
      );

      if (accountId === this.selectedAccountId()) {
        this.transactions.set(transactions);
      }
    } catch (error: unknown) {
      if (accountId === this.selectedAccountId()) {
        this.errorMessage.set(this.getErrorMessage(error));
      }
    } finally {
      this.isHistoryLoading.set(false);
    }
  }

  private getErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error as
        | { detail?: unknown; title?: unknown }
        | null;

      if (problem && typeof problem.detail === 'string') {
        return problem.detail;
      }

      if (problem && typeof problem.title === 'string') {
        return problem.title;
      }

      if (error.status === 0) {
        return 'No se pudo conectar con la API. Comprueba que el backend esté iniciado.';
      }

      return `La solicitud falló (HTTP ${error.status}).`;
    }

    return 'Ocurrió un error inesperado.';
  }
}