export interface AccountDto {
  id: string;
  name: string;
  balance: number;
}

export type TransactionType = 'Deposit' | 'Withdrawal' | 'Transfer';

export interface TransactionDto {
  id: string;
  type: TransactionType;
  amount: number;
  sourceAccountId: string | null;
  destinationAccountId: string | null;
  createdAtUtc: string;
}

export interface AccountAmountRequest {
  accountId: string;
  amount: number;
}

export interface TransferRequest {
  sourceAccountId: string;
  destinationAccountId: string;
  amount: number;
}

export type Operation =
  | { kind: 'deposit'; amount: number }
  | { kind: 'withdrawal'; amount: number }
  | { kind: 'transfer'; destinationAccountId: string; amount: number };
