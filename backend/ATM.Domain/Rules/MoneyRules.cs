using System.Globalization;
using ATM.Domain.Exceptions;

namespace ATM.Domain.Rules;

internal static class MoneyRules
{
    public const decimal MaxAmount = long.MaxValue / 100m;

    public static void ValidatePositiveAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new DomainException("Amount must be greater than zero.");
        }

        ValidatePrecision(amount);
        ValidateMaximumAmount(amount);
    }

    public static void ValidateNonNegativeAmount(decimal amount)
    {
        if (amount < 0)
        {
            throw new DomainException("Amount cannot be negative.");
        }

        ValidatePrecision(amount);
        ValidateMaximumAmount(amount);
    }

    public static void ValidateResultingBalance(decimal balance)
    {
        if (balance > MaxAmount)
        {
            throw new DomainException(
                $"The resulting balance cannot exceed {FormatMaxAmount()}.");
        }
    }

    private static void ValidatePrecision(decimal amount)
    {
        if (decimal.Round(amount, 2) != amount)
        {
            throw new DomainException(
                "Amount cannot have more than two decimal places.");
        }
    }

    private static void ValidateMaximumAmount(decimal amount)
    {
        if (amount > MaxAmount)
        {
            throw new DomainException(
                $"Amount cannot exceed {FormatMaxAmount()}.");
        }
    }

    private static string FormatMaxAmount() =>
        MaxAmount.ToString(CultureInfo.InvariantCulture);
}
