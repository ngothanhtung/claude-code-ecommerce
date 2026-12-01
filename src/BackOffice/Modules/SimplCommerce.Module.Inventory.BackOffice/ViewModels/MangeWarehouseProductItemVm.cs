namespace SimplCommerce.Module.Inventory.BackOffice.ViewModels
{
    public class MangeWarehouseProductItemVm
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Sku { get; set; }

        public int? Quantity { get; set; }

        public bool IsExistInWarehouse
        {
            get
            {
                return Quantity.HasValue;
            }
        }
    }
}
