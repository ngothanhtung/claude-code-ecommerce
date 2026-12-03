using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.Services;

public interface ICategoryService
{
    Task<IList<CategoryListItem>> GetAll();

    Task Create(Category category);

    Task Update(Category category);

    Task Delete(Category category);
}
