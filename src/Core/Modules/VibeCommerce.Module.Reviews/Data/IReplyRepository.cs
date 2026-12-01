using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Reviews.Models;
using System.Linq;

namespace VibeCommerce.Module.Reviews.Data
{
    public interface IReplyRepository : IRepository<Reply>
    {
        IQueryable<ReplyListItemDto> List();
    }
}
