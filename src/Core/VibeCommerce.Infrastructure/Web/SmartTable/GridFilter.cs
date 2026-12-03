using System;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Text.Json;
using VibeCommerce.Infrastructure.Json;

namespace VibeCommerce.Infrastructure.Web.SmartTable;

/// <summary>
/// Server-side filters of the admin grids (the "Add filter" chips). The admin sends the values as they
/// appear in its URL: lists as arrays, date ranges and number ranges as strings, read into a typed class.
/// </summary>
public static class GridFilter
{
    /// <summary>The grid's search object as <typeparamref name="T"/> (a new instance when there is none).</summary>
    public static T ReadFilter<T>(this SmartTableParam param) where T : class, new()
    {
        var source = param?.Search?.PredicateObject;
        return source?.Deserialize<T>(VibeJson.Default) ?? new T();
    }

    /// <summary>
    /// Store-local days as a UTC range [From, To). Accepts the presets "today", "7d", "30d", "90d", "12m"
    /// (counting today) or "yyyy-MM-dd..yyyy-MM-dd" with either side optional (both days included).
    /// </summary>
    public static (DateTimeOffset? From, DateTimeOffset? To) ParseDateRange(string value) => ParseDateRange(value, StoreTime.Today);

    public static (DateTimeOffset? From, DateTimeOffset? To) ParseDateRange(string value, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (null, null);
        }

        DateOnly? from = null;
        DateOnly? to = null;
        switch (value.Trim().ToLowerInvariant())
        {
            case "today": from = today; to = today; break;
            case "7d": from = today.AddDays(-6); to = today; break;
            case "30d": from = today.AddDays(-29); to = today; break;
            case "90d": from = today.AddDays(-89); to = today; break;
            case "12m": from = today.AddMonths(-12).AddDays(1); to = today; break;
            default:
                var parts = value.Split("..");
                if (parts.Length != 2)
                {
                    return (null, null);
                }

                from = ParseDate(parts[0]);
                to = ParseDate(parts[1]);
                break;
        }

        return (from.HasValue ? StoreTime.StartOfStoreDay(from.Value) : null, to.HasValue ? StoreTime.StartOfStoreDay(to.Value.AddDays(1)) : null);
    }

    /// <summary>"min..max" with either side optional; invalid numbers are ignored.</summary>
    public static (decimal? Min, decimal? Max) ParseNumberRange(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (null, null);
        }

        var parts = value.Split("..");
        if (parts.Length != 2)
        {
            return (null, null);
        }

        return (ParseNumber(parts[0]), ParseNumber(parts[1]));
    }

    /// <summary>Keeps rows whose date falls in <see cref="ParseDateRange(string)"/> of <paramref name="range"/>.</summary>
    public static IQueryable<T> WhereInDateRange<T>(this IQueryable<T> query, Expression<Func<T, DateTimeOffset>> selector, string range)
    {
        var (from, to) = ParseDateRange(range);
        if (from.HasValue)
        {
            query = query.Where(Compare(selector, from.Value, Expression.GreaterThanOrEqual));
        }

        if (to.HasValue)
        {
            query = query.Where(Compare(selector, to.Value, Expression.LessThan));
        }

        return query;
    }

    /// <summary>Nullable dates (e.g. "latest updated"): rows without a date are left out when a range is set.</summary>
    public static IQueryable<T> WhereInDateRange<T>(this IQueryable<T> query, Expression<Func<T, DateTimeOffset?>> selector, string range)
    {
        var (from, to) = ParseDateRange(range);
        if (from.HasValue)
        {
            query = query.Where(Compare(selector, (DateTimeOffset?)from.Value, Expression.GreaterThanOrEqual));
        }

        if (to.HasValue)
        {
            query = query.Where(Compare(selector, (DateTimeOffset?)to.Value, Expression.LessThan));
        }

        return query;
    }

    /// <summary>Keeps rows whose number lies in "min..max" (both ends included).</summary>
    public static IQueryable<T> WhereInNumberRange<T>(this IQueryable<T> query, Expression<Func<T, decimal>> selector, string range)
    {
        var (min, max) = ParseNumberRange(range);
        if (min.HasValue)
        {
            query = query.Where(Compare(selector, min.Value, Expression.GreaterThanOrEqual));
        }

        if (max.HasValue)
        {
            query = query.Where(Compare(selector, max.Value, Expression.LessThanOrEqual));
        }

        return query;
    }

    private static Expression<Func<T, bool>> Compare<T, TValue>(Expression<Func<T, TValue>> selector, TValue value, Func<Expression, Expression, BinaryExpression> op)
    {
        // Expression.Constant would inline the value into SQL; a closure keeps it a parameter.
        Expression<Func<TValue>> boxed = () => value;
        return Expression.Lambda<Func<T, bool>>(op(selector.Body, boxed.Body), selector.Parameters);
    }

    private static DateOnly? ParseDate(string value)
    {
        return DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }

    private static decimal? ParseNumber(string value)
    {
        return decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}

/// <summary>The "CreatedOn": { "before", "after" } filter of the older grids (both ends optional, inclusive).</summary>
public class GridDateRange
{
    public DateTimeOffset? Before { get; set; }

    public DateTimeOffset? After { get; set; }
}

