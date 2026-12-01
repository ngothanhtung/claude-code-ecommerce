namespace VibeCommerce.Module.Localization.BackOffice.ViewModels
{
    public class ResourceItemVm
    {
        /// <summary>Same as <see cref="Key"/>: the row identity SmartTable uses for its default order and tie-breaks.</summary>
        public string Id { get; set; }

        public string Key { get; set; }

        public string Value { get; set; }

        public string CultureId { get; set; }

        public bool IsTranslated { get; set; }
    }
}
