using Microsoft.EntityFrameworkCore;

namespace VibeCommerce.Infrastructure.Data
{
    public interface ICustomModelBuilder
    {
        void Build(ModelBuilder modelBuilder);
    }
}
