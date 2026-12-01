using System;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace SimplCommerce.Infrastructure.Data
{
    /// <summary>
    /// Case- and accent-insensitive "contains" filters, so "rau cai" matches "Rau cải".
    /// On PostgreSQL this becomes <c>unaccent(column) ILIKE unaccent('%term%')</c>; on in-memory
    /// queries (unit tests) the same rule is applied in .NET.
    /// </summary>
    public static class TextSearch
    {
        /// <summary>Returns an ILIKE pattern that matches values containing <paramref name="term"/> literally.</summary>
        public static string Contains(string term) => "%" + Escape(term ?? string.Empty) + "%";

        /// <summary>Keeps the rows whose <paramref name="property"/> contains <paramref name="term"/>; no-op for an empty term.</summary>
        public static IQueryable<T> WhereContainsText<T>(this IQueryable<T> query, Expression<Func<T, string>> property, string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return query;
            }

            Expression<Func<string, bool>> predicate;
            if (query.Provider is IAsyncQueryProvider)
            {
                var pattern = Contains(term.Trim());
                predicate = value => EF.Functions.ILike(EF.Functions.Unaccent(value), EF.Functions.Unaccent(pattern));
            }
            else
            {
                var normalized = Normalize(term.Trim());
                predicate = value => value != null && Normalize(value).Contains(normalized);
            }

            var body = new ReplaceParameter(predicate.Parameters[0], property.Body).Visit(predicate.Body);
            return query.Where(Expression.Lambda<Func<T, bool>>(body, property.Parameters));
        }

        /// <summary>Lower-case, without Vietnamese/Latin diacritics (đ becomes d), like PostgreSQL unaccent + ILIKE.</summary>
        public static string Normalize(string value)
        {
            var decomposed = value.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(c);
                }
            }

            return builder.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string Escape(string value) =>
            value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

        private sealed class ReplaceParameter : ExpressionVisitor
        {
            private readonly ParameterExpression _from;
            private readonly Expression _to;

            public ReplaceParameter(ParameterExpression from, Expression to)
            {
                _from = from;
                _to = to;
            }

            protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : base.VisitParameter(node);
        }
    }
}
