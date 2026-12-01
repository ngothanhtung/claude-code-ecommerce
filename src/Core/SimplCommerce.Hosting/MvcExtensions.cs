using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using SimplCommerce.Infrastructure;

namespace SimplCommerce.Hosting
{
    public static class MvcExtensions
    {
        /// <summary>
        /// Adds the controllers/views of modules loaded from Modules/&lt;id&gt;/bin (bundled modules are
        /// discovered by MVC through the host's project references) and localizes model binding messages.
        /// </summary>
        public static IMvcBuilder AddSimplModuleParts(this IMvcBuilder mvcBuilder)
        {
            foreach (var module in GlobalConfiguration.Modules.Where(x => !x.IsBundledWithHost))
            {
                AddApplicationPart(mvcBuilder, module.Assembly);
            }

            mvcBuilder.Services.AddSingleton<IConfigureOptions<MvcOptions>, LocalizedModelBindingMessages>();
            return mvcBuilder;
        }

        private static void AddApplicationPart(IMvcBuilder mvcBuilder, Assembly assembly)
        {
            var partFactory = ApplicationPartFactory.GetApplicationPartFactory(assembly);
            foreach (var part in partFactory.GetApplicationParts(assembly))
            {
                mvcBuilder.PartManager.ApplicationParts.Add(part);
            }

            foreach (var relatedAssembly in RelatedAssemblyAttribute.GetRelatedAssemblies(assembly, throwOnError: false))
            {
                partFactory = ApplicationPartFactory.GetApplicationPartFactory(relatedAssembly);
                foreach (var part in partFactory.GetApplicationParts(relatedAssembly))
                {
                    mvcBuilder.PartManager.ApplicationParts.Add(part);
                }
            }
        }

        private sealed class LocalizedModelBindingMessages : IConfigureOptions<MvcOptions>
        {
            private readonly IStringLocalizerFactory _factory;

            public LocalizedModelBindingMessages(IStringLocalizerFactory factory) => _factory = factory;

            public void Configure(MvcOptions options)
            {
                var L = _factory.Create(null);
                var p = options.ModelBindingMessageProvider;
                p.SetValueIsInvalidAccessor(x => L["The value '{0}' is invalid.", x]);
                p.SetValueMustBeANumberAccessor(x => L["The field {0} must be a number.", x]);
                p.SetMissingBindRequiredValueAccessor(x => L["A value for the '{0}' property was not provided.", x]);
                p.SetAttemptedValueIsInvalidAccessor((x, y) => L["The value '{0}' is not valid for {1}.", x, y]);
                p.SetMissingKeyOrValueAccessor(() => L["A value is required."]);
                p.SetMissingRequestBodyRequiredValueAccessor(() => L["A non-empty request body is required."]);
                p.SetNonPropertyAttemptedValueIsInvalidAccessor(x => L["The value '{0}' is not valid.", x]);
                p.SetNonPropertyUnknownValueIsInvalidAccessor(() => L["The value provided is invalid."]);
                p.SetNonPropertyValueMustBeANumberAccessor(() => L["The field must be a number."]);
                p.SetUnknownValueIsInvalidAccessor(x => L["The supplied value is invalid for {0}.", x]);
                p.SetValueMustNotBeNullAccessor(x => L["Null value is invalid."]);
            }
        }
    }
}
