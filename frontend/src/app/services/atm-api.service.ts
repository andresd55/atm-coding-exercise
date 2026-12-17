import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AccountDto,
  DepositRequest,
  TransactionDto,
  TransferRequest,
  WithdrawRequest,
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

  getTransactions(
    accountId: string,
    pageNumber = 1,
    pageSize = 20,
  ): Observable<TransactionDto[]> {
    const params = new HttpParams()
      .set('pageNumber', pageNumber)
      .set('pageSize', pageSize);

    return this.http.get<TransactionDto[]>(
      `${this.apiUrl}/accounts/${accountId}/transactions`,
      { params },
    );
  }

  deposit(request: DepositRequest): Observable<TransactionDto> {
    return this.http.post<TransactionDto>(
      `${this.apiUrl}/transactions/deposit`,
      request,
    );
  }

  withdraw(request: WithdrawRequest): Observable<TransactionDto> {
    return this.http.post<TransactionDto>(
      `${this.apiUrl}/transactions/withdraw`,
      request,
    );
  }

  transfer(request: TransferRequest): Observable<TransactionDto> {
    return this.http.post<TransactionDto>(
      `${this.apiUrl}/transactions/transfer`,
      request,
    );
  }
}