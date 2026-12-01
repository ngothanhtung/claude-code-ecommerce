using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SimplCommerce.Infrastructure.Web
{
    public static class ViewComponentExtensions
    {
        public static string GetViewPath(this ViewComponent viewComponent, string viewName = "Default")
        {
            var theme = ThemeResolver.GetCurrentTheme(viewComponent.HttpContext);

            var viewPath = $"/Areas/{GetAreaName(viewComponent.GetType())}/Views/Shared/Components/{viewComponent.ViewComponentContext.ViewComponentDescriptor.ShortName}/{viewName}.cshtml";
            if (!string.IsNullOrWhiteSpace(theme))
            {
                var themeViewPath = $"/Themes/{theme}{viewPath}";
                var viewEngine = viewComponent.ViewContext.HttpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();
                var result = viewEngine.GetView("", themeViewPath, isMainPage: false);
                if (result.Success)
                {
                    viewPath = themeViewPath;
                }
            }

            return viewPath;
        }

        /// <summary>SimplCommerce.Module.Catalog.FrontStore -> Catalog (the area that holds the module's views).</summary>
        public static string GetAreaName(Type viewComponentType)
        {
            var parts = viewComponentType.Assembly.GetName().Name.Split('.');
            return parts.Length >= 3 && parts[0] == "SimplCommerce" && parts[1] == "Module" ? parts[2] : parts.Last();
        }
    }
}
