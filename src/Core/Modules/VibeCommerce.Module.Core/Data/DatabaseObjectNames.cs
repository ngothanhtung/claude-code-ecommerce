using System;
using Microsoft.EntityFrameworkCore;

namespace VibeCommerce.Module.Core.Data
{
    internal static class DatabaseObjectNames
    {
        private const string TablePrefix = "t_vibecommerce_";
        private const string ViewPrefix = "v_vibecommerce_";

        internal static void ApplyPrefixes(ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes())
            {
                var tableName = entity.GetTableName();
                if (tableName != null && !tableName.StartsWith(TablePrefix, StringComparison.Ordinal))
                {
                    entity.SetTableName(TablePrefix + tableName);
                }

                var viewName = entity.GetViewName();
                if (viewName != null && !viewName.StartsWith(ViewPrefix, StringComparison.Ordinal))
                {
                    entity.SetViewName(ViewPrefix + viewName);
                }
            }
        }
    }
}
