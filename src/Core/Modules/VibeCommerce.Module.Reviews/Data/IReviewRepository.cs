using System.Linq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Reviews.Models;

namespace VibeCommerce.Module.Reviews.Data;

public interface IReviewRepository : IRepository<Review>
{
    IQueryable<ReviewListItemDto> List();
}