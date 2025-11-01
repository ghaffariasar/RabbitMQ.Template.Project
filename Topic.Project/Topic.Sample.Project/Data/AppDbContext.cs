using Microsoft.EntityFrameworkCore;
using Topic.Sample.Project.Data.Entities;

namespace Topic.Sample.Project.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }



        public DbSet<LogEntry> Logs => Set<LogEntry>();
    }
}
