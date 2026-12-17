export interface AccountDto {
  id: string;
  name: string;
  balance: number;
}

export enum TransactionType {
  Deposit = 1,
  Withdrawal = 2,
  Transfer = 3,
}

export interface TransactionDto {
  id: string;
  type: TransactionType;
  amount: number;
  sourceAccountId: string | null;
  destinationAccountId: string | null;
  createdAtUtc: string;
}

export interface DepositRequest {
  accountId: string;
  amount: number;
}

export interface WithdrawRequest {
  accountId: string;
  amount: number;
}

export interface TransferRequest {
  sourceAccountId: string;
  destinationAccountId: string;
  amount: number;
}