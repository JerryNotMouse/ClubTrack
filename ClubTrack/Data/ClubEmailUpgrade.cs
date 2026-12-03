using System.Data;
using ClubTrack.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ClubTrack.Data;

internal static class ClubEmailUpgrade
{
    internal static async Task RunAsync(ClubDatabase db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (db.Database.IsSqlite())
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Club') WHERE name = 'Email';";
            if (Convert.ToInt64(await command.ExecuteScalarAsync()) == 0)
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE Club ADD COLUMN Email TEXT COLLATE NOCASE NULL;");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE UNIQUE INDEX IF NOT EXISTS IX_Club_Email ON Club (Email) WHERE Email IS NOT NULL;");
        }

        var clubs = await db.Clubs.Where(club => club.Email == null || club.Email.EndsWith(ClubEmail.LegacyDomain))
            .OrderBy(club => club.ClubId).ToListAsync();
        if (clubs.Count > 0)
        {
            var emails = await db.Clubs.Where(club => club.Email != null).Select(club => club.Email!).ToListAsync();
            var used = new HashSet<string>(emails, StringComparer.OrdinalIgnoreCase);
            foreach (var club in clubs)
                club.Email = ClubEmail.Upgrade(club.SuperAdvisor, club.Email, used);
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }
}
