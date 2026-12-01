using System;
using System.Linq;
using System.Linq.Expressions;
using VibeCommerce.Infrastructure.Extensions;

namespace VibeCommerce.Infrastructure.Web.SmartTable
{
    public static class SmartTableExtension
    {
        public static SmartTableResult<TModel> ToSmartTableResult<TModel>(this IQueryable<TModel> query, SmartTableParam param)
        {
            var totalRecord = query.Count();
            var items = query.AppendSortAndPagingation(param).ToList();

            return new SmartTableResult<TModel>
            {
                Items = items,
                TotalRecord = totalRecord,
                NumberOfPages = (int)Math.Ceiling((double)totalRecord / param.Pagination.Number)
            };
        }

        public static SmartTableResult<TResult> ToSmartTableResult<TModel, TResult>(this IQueryable<TModel> query, SmartTableParam param, Expression<Func<TModel, TResult>> selector)
        {
            var totalRecord = query.Count();
            query = query.AppendSortAndPagingation(param);
            var items = query.Select(selector).ToList();

            return new SmartTableResult<TResult>
            {
                Items = items,
                TotalRecord = totalRecord,
                NumberOfPages = (int)Math.Ceiling((double)totalRecord / param.Pagination.Number)
            };
        }

        // ToLits() before Select() to loaded related many-to-many entity
        public static SmartTableResult<TResult> ToSmartTableResultNoProjection<TModel, TResult>(this IQueryable<TModel> query, SmartTableParam param, Expression<Func<TModel, TResult>> selector)
        {
            var totalRecord = query.Count();
            var items = query.AppendSortAndPagingation(param).ToList();

            return new SmartTableResult<TResult>
            {
                Items = items.AsQueryable().Select(selector),
                TotalRecord = totalRecord,
                NumberOfPages = (int)Math.Ceiling((double)totalRecord / param.Pagination.Number)
            };
        }

        private static IQueryable<TModel> AppendSortAndPagingation<TModel>(this IQueryable<TModel> query, SmartTableParam param)
        {
            if (param.Pagination.Number <= 0)
            {
                param.Pagination.Number = 10;
            }

            // The predicate comes from the client: a property path of TModel ("Name", "Customer.FullName").
            // Unknown paths fall back to the default order instead of failing the request. Id is the
            // tie-breaker, so paging stays stable when many rows share the sorted value.
            var predicate = param.Sort?.Predicate;
            if (!string.IsNullOrWhiteSpace(predicate) && query.TryOrderByName(predicate, param.Sort.Reverse, out var ordered))
            {
                if (!string.Equals(predicate, "Id", StringComparison.OrdinalIgnoreCase) && ordered.TryThenByName("Id", true, out var withTieBreaker))
                {
                    ordered = withTieBreaker;
                }

                query = ordered;
            }
            else if (query.TryOrderByName("Id", true, out var byId))
            {
                query = byId;
            }

            query = query
                .Skip(param.Pagination.Start)
                .Take(param.Pagination.Number);

            return query;
        }
    }
}
