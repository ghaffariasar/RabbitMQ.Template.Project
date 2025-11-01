using Microsoft.EntityFrameworkCore;
using Topic.Sample.Project.Data.Entities;

namespace Topic.Sample.Project.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(AppDbContext db, CancellationToken cancellationToken = default)
        {
            if (await db.Logs.AnyAsync(cancellationToken))
            {
                return;
            }

            await db.Logs.AddRangeAsync(
                new LogEntry { Level = "info", Message = "Application started" },
                new LogEntry { Level = "warning", Message = "Low disk space" },
                new LogEntry { Level = "error", Message = "Unhandled exception" });

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
