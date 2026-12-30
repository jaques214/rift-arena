using Microsoft.EntityFrameworkCore;

namespace RiftArena.Models.Contexts;

public class RiftArenaContext(DbContextOptions<RiftArenaContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<Tournament> Tournaments { get; set; }
    public DbSet<Request> Requests { get; set; }
    public DbSet<LinkedAccount> LinkedAccounts { get; set; }
    public DbSet<Messages> Messages { get; set; }
    public DbSet<TeamTournament> TeamTournaments { get; set; }
    public DbSet<Upload> Uploads { get; set; }
    public DbSet<Match> Matches { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Explicitly configure TeamTournament foreign keys to avoid SQL Server
        // "multiple cascade paths" error by disabling cascade delete for these relationships.
        modelBuilder.Entity<TeamTournament>()
            .HasOne(tt => tt.Team)
            .WithMany(t => t.TeamTournaments)
            .HasForeignKey(tt => tt.TeamId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<TeamTournament>()
            .HasOne(tt => tt.Tournament)
            .WithMany(t => t.TeamTournaments)
            .HasForeignKey(tt => tt.TournamentId)
            .OnDelete(DeleteBehavior.NoAction);

        // Same cascade limit: DeleteTeam detaches a deleted team from its matches itself.
        modelBuilder.Entity<Match>().HasOne(m => m.TeamA).WithMany()
            .HasForeignKey(m => m.TeamAId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Match>().HasOne(m => m.TeamB).WithMany()
            .HasForeignKey(m => m.TeamBId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Match>()
            .HasIndex(m => new { m.TournamentId, m.Round, m.TeamAId, m.TeamBId }).IsUnique();

        // The services check these before saving, but two requests at once can both pass the check.
        // The indexes make the second one fail instead (see AppExceptionFilter for its message).
        // SQL Server leaves NULLs out of them, and compares text without case, as the checks do.
        modelBuilder.Entity<User>().HasIndex(u => u.Nickname).IsUnique();
        // One RiftArena account per Riot account.
        modelBuilder.Entity<User>().HasIndex("LinkedAccountID").IsUnique();
        modelBuilder.Entity<Team>().HasIndex(t => t.Name).IsUnique();
        modelBuilder.Entity<Team>().HasIndex(t => t.Tag).IsUnique();
        // One team per leader.
        modelBuilder.Entity<Team>().HasIndex(t => t.TeamLeader).IsUnique();

        // The upload quota counts a user's uploads; the cleanup looks for old ones.
        modelBuilder.Entity<Upload>().HasIndex(u => u.UserID);
        modelBuilder.Entity<Upload>().HasIndex(u => u.UploadedAt);

        base.OnModelCreating(modelBuilder);
    }
}