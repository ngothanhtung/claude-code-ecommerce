using System.Collections.Generic;

namespace VibeCommerce.Module.Localization.BackOffice.ViewModels;

public sealed record LanguageVm(string Id, string Name, string NativeName, bool IsEnabled, bool IsDefault, bool IsSource,
    string UrlPrefix, int TranslatedStrings, int TotalStrings, int TranslatedContent);

public sealed record AvailableLanguage(string Id, string Name, string EnglishName);

public sealed record LanguageForm(string Id, string Name);

public sealed record LanguageUpdate(string Name, bool IsEnabled);

public sealed record CultureItem(string Id, string Name, bool IsEnabled);

public sealed record TranslationFieldVm(string Name, bool Html, string Source, string Value);

public sealed record ContentTranslationVm(string EntityType, long EntityId, string Culture, IList<TranslationFieldVm> Fields);

/// <summary>Filter values of the UI-string grid (search.predicateObject).</summary>
public sealed class ResourceGridSearch
{
    public string Text { get; set; }

    public bool? OnlyMissing { get; set; }
}
