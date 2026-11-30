using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace Regneraeven.Server.Auth;

/// <summary>A family: one or more parents and their children. Nobody has an e-mail address.</summary>
public class Family
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Typed when logging in, together with the name and password/picture code (e.g. "K7M3Q2PD", shown as "K7M3-Q2PD").
    /// Not a secret on its own, but random and long enough that it can't be guessed.
    /// </summary>
    public string Code { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum MemberKind { Parent = 0, Child = 1 }

/// <summary>
/// A person who can log in. The Id is a random identifier; the user name is "familyId:name", so a name only has to be
/// unique within the family. Children log in with a picture code, parents with a password.
/// </summary>
public class Member : IdentityUser
{
    public string FamilyId { get; set; } = "";
    public MemberKind Kind { get; set; }

    /// <summary>The name as typed when logging in ("Ida", "Mor").</summary>
    public string DisplayName { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

/// <summary>A one-time code a parent makes so another adult can join the family.</summary>
public class JoinCode
{
    public int Id { get; set; }
    public string FamilyId { get; set; } = "";
    /// <summary>SHA-256 of the code – the code itself is only shown once.</summary>
    public string CodeHash { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}

/// <summary>
/// A device (tablet, PC, browser) a parent has approved for the family's children. Children can only log in on
/// approved devices – that is their second factor. The device keeps a random token in a cookie; only its hash is stored.
/// </summary>
public class TrustedDevice
{
    public int Id { get; set; }
    public string FamilyId { get; set; } = "";
    /// <summary>SHA-256 of the cookie token.</summary>
    public string TokenHash { get; set; } = "";
    /// <summary>What the parent called it ("Idas iPad").</summary>
    public string Name { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAt { get; set; }
}

public enum OneTimeCodeKind { Invite = 0, Reset = 1 }

/// <summary>
/// One-time codes made by an administrator: an invitation to create a family, or a reset code that lets an adult
/// who has lost their password (or phone and recovery codes) choose a new password and set up a new authenticator.
/// </summary>
public class OneTimeCode
{
    public int Id { get; set; }
    public OneTimeCodeKind Kind { get; set; }
    /// <summary>SHA-256 of the code – the code itself is only shown once.</summary>
    public string CodeHash { get; set; } = "";
    /// <summary>Reset codes: the adult it is for.</summary>
    public string? MemberId { get; set; }
    /// <summary>The administrator's note ("Familien Hansen").</summary>
    public string? Note { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}

/// <summary>Families, logins and the cookie keys. Lives in the same SQLite file as the app data, in its own tables.</summary>
public class AuthDb(DbContextOptions<AuthDb> options) : IdentityDbContext<Member>(options), IDataProtectionKeyContext
{
    /// <summary>The app data (Regneraeven.Web) has its own migrations in the same file, so this context keeps its own history table.</summary>
    public const string HistoryTable = "__AuthMigrationsHistory";

    public DbSet<Family> Families => Set<Family>();
    public DbSet<JoinCode> JoinCodes => Set<JoinCode>();
    public DbSet<TrustedDevice> TrustedDevices => Set<TrustedDevice>();
    public DbSet<OneTimeCode> OneTimeCodes => Set<OneTimeCode>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Family>(e =>
        {
            e.Property(f => f.Id).HasMaxLength(64);
            e.Property(f => f.Code).HasMaxLength(16);
            e.HasIndex(f => f.Code).IsUnique();
        });

        b.Entity<Member>(e =>
        {
            e.Property(m => m.FamilyId).HasMaxLength(64);
            e.Property(m => m.DisplayName).HasMaxLength(40);
            e.HasIndex(m => m.FamilyId);
            e.HasOne<Family>().WithMany().HasForeignKey(m => m.FamilyId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<JoinCode>(e =>
        {
            e.Property(j => j.FamilyId).HasMaxLength(64);
            e.Property(j => j.CodeHash).HasMaxLength(64);
            e.Property(j => j.CreatedBy).HasMaxLength(64);
            e.HasIndex(j => j.CodeHash).IsUnique();
            e.HasOne<Family>().WithMany().HasForeignKey(j => j.FamilyId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TrustedDevice>(e =>
        {
            e.Property(d => d.FamilyId).HasMaxLength(64);
            e.Property(d => d.TokenHash).HasMaxLength(64);
            e.Property(d => d.Name).HasMaxLength(40);
            e.Property(d => d.CreatedBy).HasMaxLength(64);
            e.HasIndex(d => d.TokenHash).IsUnique();
            e.HasOne<Family>().WithMany().HasForeignKey(d => d.FamilyId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<OneTimeCode>(e =>
        {
            e.Property(c => c.CodeHash).HasMaxLength(64);
            e.Property(c => c.MemberId).HasMaxLength(64);
            e.Property(c => c.Note).HasMaxLength(100);
            e.Property(c => c.CreatedBy).HasMaxLength(200);
            e.HasIndex(c => c.CodeHash).IsUnique();
            // A reset code disappears with the adult it was made for.
            e.HasOne<Member>().WithMany().HasForeignKey(c => c.MemberId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

/// <summary>Used by "dotnet ef" only. Gets the same Identity options as the website, so the model has the same tables.</summary>
public class AuthDbDesignFactory : IDesignTimeDbContextFactory<AuthDb>
{
    public AuthDb CreateDbContext(string[] args)
    {
        var services = new ServiceCollection().Configure<IdentityOptions>(MemberSetup.Configure).BuildServiceProvider();
        return new(new DbContextOptionsBuilder<AuthDb>()
            .UseSqlite("Data Source=design.db", sql => sql.MigrationsHistoryTable(AuthDb.HistoryTable))
            .UseApplicationServiceProvider(services)
            .Options);
    }
}
