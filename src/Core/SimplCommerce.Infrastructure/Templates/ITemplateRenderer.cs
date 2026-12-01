using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace SimplCommerce.Infrastructure.Templates
{
    /// <summary>
    /// Renders email/PDF templates written as Razor components (.razor) to an HTML string. Works in both
    /// hosts because it does not need MVC views (the back office host has none).
    /// </summary>
    public interface ITemplateRenderer
    {
        Task<string> RenderAsync<TComponent>(IDictionary<string, object> parameters) where TComponent : IComponent;
    }
}
