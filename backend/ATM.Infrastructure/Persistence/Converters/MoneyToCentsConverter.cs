using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ATM.Infrastructure.Persistence.Converters;

internal sealed class MoneyToCentsConverter : ValueConverter<decimal, long>
{
    public MoneyToCentsConverter()
        : base(
            amount => checked((long)(amount * 100m)),
            cents => cents / 100m)
    {
    }
}
