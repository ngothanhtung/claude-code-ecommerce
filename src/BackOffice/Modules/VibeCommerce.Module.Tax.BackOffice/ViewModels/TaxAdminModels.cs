namespace VibeCommerce.Module.Tax.BackOffice.ViewModels;

public record TaxClassOption(long Id, string Name);

public record TaxRateListItem(long Id, string TagClassName, string CountryName, string StateOrProvinceName, string ZipCode, decimal Rate);
