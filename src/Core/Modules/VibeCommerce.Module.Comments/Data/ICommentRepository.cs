using System.Linq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Comments.Models;

namespace VibeCommerce.Module.Comments.Data
{
    public interface ICommentRepository : IRepository<Comment>
    {
        IQueryable<CommentListItemDto> List();
    }
}