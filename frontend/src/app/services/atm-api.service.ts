import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AccountAmountRequest,
  AccountDto,
  TransactionDto,
  TransferRequest,
} from '../models/atm.models';

@Injectable({
  providedIn: 'root',
})
export class AtmApiService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api';

  getAccounts(): Observable<AccountDto[]> {
    return this.http.get<AccountDto[]>(`${this.apiUrl}/accounts`);
  }

  getTransactions(accountId: string): Observable<TransactionDto[]> {
    return this.http.get<TransactionDto[]>(`${this.apiUrl}/accounts/${accountId}/transactions`);
  }

  deposit(request: AccountAmountRequest): Observable<TransactionDto> {
    return this.http.post<TransactionDto>(`${this.apiUrl}/transactions/deposit`, request);
  }

  withdraw(request: AccountAmountRequest): Observable<TransactionDto> {
    return this.http.post<TransactionDto>(`${this.apiUrl}/transactions/withdraw`, request);
  }

  transfer(request: TransferRequest): Observable<TransactionDto> {
    return this.http.post<TransactionDto>(`${this.apiUrl}/transactions/transfer`, request);
  }
}
