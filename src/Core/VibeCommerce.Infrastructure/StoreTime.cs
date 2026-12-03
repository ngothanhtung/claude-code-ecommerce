using System;

namespace VibeCommerce.Infrastructure;

/// <summary>
/// Dates are stored in UTC (PostgreSQL timestamptz). Use <see cref="ToStoreTime(DateTimeOffset)"/> when
/// showing them to shoppers or in emails/invoices. The zone comes from the "Global.TimeZoneId" app setting.
/// </summary>
public static class StoreTime
{
    public const string DefaultTimeZoneId = "Asia/Ho_Chi_Minh";

    private static TimeZoneInfo _zone = Find(DefaultTimeZoneId) ?? TimeZoneInfo.Utc;

    public static TimeZoneInfo Zone => _zone;

    public static void Configure(string timeZoneId)
    {
        _zone = Find(timeZoneId) ?? Find(DefaultTimeZoneId) ?? TimeZoneInfo.Utc;
    }

    public static DateTimeOffset ToStoreTime(this DateTimeOffset value) => TimeZoneInfo.ConvertTime(value, _zone);

    public static DateTimeOffset? ToStoreTime(this DateTimeOffset? value) => value?.ToStoreTime();

    /// <summary>Today's calendar date in the store's time zone.</summary>
    public static DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToStoreTime().DateTime);

    /// <summary>The instant a store-local calendar day starts (midnight in the store's zone), in UTC.</summary>
    public static DateTimeOffset StartOfStoreDay(DateOnly date)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, _zone.GetUtcOffset(local)).ToUniversalTime();
    }

    private static TimeZoneInfo Find(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
        catch (InvalidTimeZoneException)
        {
            return null;
        }
    }
}
