using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using SimplCommerce.Module.Catalog.ViewModels;

namespace SimplCommerce.Module.Catalog.BackOffice.ViewModels
{
    public class ProductForm
    {
        public ProductVm Product { get; set; } = new ProductVm();

        public IFormFile ThumbnailImage { get; set; }

        public IList<IFormFile> ProductImages { get; set; } = new List<IFormFile>();

        public IList<IFormFile> ProductDocuments { get; set; } = new List<IFormFile>();

    }
}
