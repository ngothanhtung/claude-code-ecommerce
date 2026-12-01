using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace VibeCommerce.Infrastructure.Extensions
{
    public static class QueryableExtensions
    {
        /// <summary>
        /// ICU collation used for text sorts on PostgreSQL, so "Bắp" sorts before "Bông" and "Đậu" after "Dưa"
        /// (the database default collation compares code points). Predefined when PostgreSQL is built with ICU.
        /// </summary>
        public const string TextSortCollation = "vi-VN-x-icu";

        private static readonly MethodInfo CollateMethod = typeof(RelationalDbFunctionsExtensions)
            .GetMethod(nameof(RelationalDbFunctionsExtensions.Collate))!
            .MakeGenericMethod(typeof(string));

        /// <summary>
        /// Sorts by a property name taken from the client (SmartTable sort predicate).
        /// Accepts a dotted path through navigations ("Customer.FullName") and ignores case.
        /// </summary>
        /// <exception cref="ArgumentException">The path does not name a readable property of <typeparamref name="T"/>.</exception>
        public static IQueryable<T> OrderByName<T>(this IQueryable<T> source, string propertyName, bool isDescending)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (string.IsNullOrWhiteSpace(propertyName))
            {
                throw new ArgumentException("Order by property should not empty", nameof(propertyName));
            }

            if (!TryOrderByName(source, propertyName, isDescending, out var ordered))
            {
                throw new ArgumentException($"'{propertyName}' is not a property of {typeof(T).Name}", nameof(propertyName));
            }

            return ordered;
        }

        /// <summary>Like <see cref="OrderByName{T}"/>, but returns false instead of throwing for an unknown path.</summary>
        public static bool TryOrderByName<T>(this IQueryable<T> source, string propertyName, bool isDescending, out IOrderedQueryable<T> ordered)
            => TryApply(source, propertyName, isDescending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy), out ordered);

        /// <summary>Secondary sort (ThenBy/ThenByDescending) by a property path; returns false for an unknown path.</summary>
        public static bool TryThenByName<T>(this IOrderedQueryable<T> source, string propertyName, bool isDescending, out IOrderedQueryable<T> ordered)
            => TryApply(source, propertyName, isDescending ? nameof(Queryable.ThenByDescending) : nameof(Queryable.ThenBy), out ordered);

        private static bool TryApply<T>(IQueryable<T> source, string propertyPath, string methodName, out IOrderedQueryable<T> ordered)
        {
            ordered = null;
            if (string.IsNullOrWhiteSpace(propertyPath))
            {
                return false;
            }

            var arg = Expression.Parameter(typeof(T), "x");
            Expression body = arg;
            foreach (var part in propertyPath.Split('.'))
            {
                var property = body.Type.GetProperty(part.Trim(), BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (property == null || !property.CanRead || property.GetIndexParameters().Length > 0)
                {
                    return false;
                }

                body = Expression.Property(body, property);
            }

            // EF queries: sort text with the Vietnamese collation. In-memory queries (tests) keep the default comparer.
            if (body.Type == typeof(string) && source.Provider is IAsyncQueryProvider)
            {
                body = Expression.Call(CollateMethod, Expression.Constant(EF.Functions), body, Expression.Constant(TextSortCollation));
            }

            var lambda = Expression.Lambda(typeof(Func<,>).MakeGenericType(typeof(T), body.Type), body, arg);
            var method = typeof(Queryable).GetMethods().Single(
                m => m.Name == methodName
                     && m.IsGenericMethodDefinition
                     && m.GetGenericArguments().Length == 2
                     && m.GetParameters().Length == 2)
                .MakeGenericMethod(typeof(T), body.Type);

            ordered = (IOrderedQueryable<T>)method.Invoke(null, [source, lambda]);
            return true;
        }
    }
}
