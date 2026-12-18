const amountFormatter = new Intl.NumberFormat('en-US', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

const dateFormatter = new Intl.DateTimeFormat('en-US', {
  dateStyle: 'medium',
  timeStyle: 'short',
});

export function formatAmount(amount: number): string {
  return amountFormatter.format(amount);
}

export function formatDate(value: string): string {
  return dateFormatter.format(new Date(value));
}
