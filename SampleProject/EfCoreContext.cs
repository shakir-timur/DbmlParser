using Microsoft.EntityFrameworkCore;

namespace Data.Entities.EfCore
{
    public partial class EfCoreContext : DbContext
    {
        public EfCoreContext(DbContextOptions<EfCoreContext> dbContextOptions) : base(dbContextOptions)
        {
        }

        void OnModelCreatingPartial(ModelBuilder modelBuilder)
        {
            // customizations go here
        }
    }
}