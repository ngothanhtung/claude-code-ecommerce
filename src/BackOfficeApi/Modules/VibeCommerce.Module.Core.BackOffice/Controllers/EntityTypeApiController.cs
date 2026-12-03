using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Controllers;

[Area("Core")]
[Authorize(Roles = "admin")]
[Route("api/entity-types")]
public class EntityTypeApiController(IRepositoryWithTypedId<EntityType, string> entityTypeRepository) : Controller
{
    private readonly IRepositoryWithTypedId<EntityType, string> _entityTypeRepository = entityTypeRepository;

    [HttpGet("menuable")]
    public IActionResult GetMenuable()
    {
        var entityTypes = _entityTypeRepository.Query()
            .Where(x => x.IsMenuable)
            .Select(x => new
            {
                x.Id,
                x.Name
            });

        return Ok(entityTypes);
    }
}
