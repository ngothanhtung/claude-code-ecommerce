using System.Linq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Reviews.Models;

namespace VibeCommerce.Module.Reviews.Data;

public interface IReplyRepository : IRepository<Reply>
{
    IQueryable<ReplyListItemDto> List();
}
