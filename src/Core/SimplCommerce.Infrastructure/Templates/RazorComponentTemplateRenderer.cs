using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace SimplCommerce.Infrastructure.Templates
{
    /// <summary>Static server rendering of a component with <see cref="HtmlRenderer"/> (scoped services available to @inject).</summary>
    public class RazorComponentTemplateRenderer : ITemplateRenderer
    {
        private readonly IServiceProvider _services;
        private readonly ILoggerFactory _loggerFactory;

        public RazorComponentTemplateRenderer(IServiceProvider services, ILoggerFactory loggerFactory)
        {
            _services = services;
            _loggerFactory = loggerFactory;
        }

        public async Task<string> RenderAsync<TComponent>(IDictionary<string, object> parameters) where TComponent : IComponent
        {
            await using var renderer = new HtmlRenderer(_services, _loggerFactory);
            return await renderer.Dispatcher.InvokeAsync(async () =>
            {
                var output = await renderer.RenderComponentAsync<TComponent>(ParameterView.FromDictionary(parameters));
                return output.ToHtmlString();
            });
        }
    }
}
