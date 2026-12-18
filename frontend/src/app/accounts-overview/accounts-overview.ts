import { Component, input, output } from '@angular/core';
import { AccountDto } from '../models/atm.models';
import { formatAmount } from '../utils/format';

@Component({
  selector: 'app-accounts-overview',
  styleUrl: './accounts-overview.css',
  templateUrl: './accounts-overview.html',
})
export class AccountsOverview {
  readonly accounts = input.required<AccountDto[]>();
  readonly selectedAccountId = input.required<string>();
  readonly loading = input(false);
  readonly accountSelected = output<string>();

  protected readonly formatAmount = formatAmount;
}
