using Microsoft.EntityFrameworkCore;
using Regneraeven.Server.Auth;
using Regneraeven.Web.Data;

namespace Regneraeven.Server.Admin;

/// <summary>One family as the administrator sees it: counts and the adults' names – never the children's names.</summary>
public sealed record AdminFamily(Family Family, List<Member> Parents, int Children, int Devices, DateTime? LastLogin);

public sealed record AdminOverview(List<AdminFamily> Families, List<OneTimeCode> OpenInvites, int Parents, int Children, int Profiles);

public class AdminService(AuthDb auth, AppDb app, FamilyService families, TimeProvider clock, ILogger<AdminService> log)
{
    public static readonly TimeSpan InviteLifetime = TimeSpan.FromDays(14);
    public static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(24);

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<AdminOverview> OverviewAsync()
    {
        var all = await auth.Families.OrderByDescending(f => f.CreatedAt).ToListAsync();
        var members = await auth.Users.ToListAsync();
        var devices = await auth.TrustedDevices.GroupBy(d => d.FamilyId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        var list = all.Select(f =>
        {
            var mine = members.Where(m => m.FamilyId == f.Id).ToList();
            return new AdminFamily(f, mine.Where(m => m.Kind == MemberKind.Parent).OrderBy(m => m.CreatedAt).ToList(),
                mine.Count(m => m.Kind == MemberKind.Child), devices.GetValueOrDefault(f.Id), mine.Max(m => m.LastLoginAt));
        }).ToList();
        var invites = await auth.OneTimeCodes.Where(c => c.Kind == OneTimeCodeKind.Invite && c.UsedAt == null && c.ExpiresAt > Now)
            .OrderBy(c => c.ExpiresAt).ToListAsync();
        return new AdminOverview(list, invites, members.Count(m => m.Kind == MemberKind.Parent), members.Count(m => m.Kind == MemberKind.Child),
            await app.Profiles.CountAsync(p => p.FamilyId != null));
    }

    /// <summary>A one-time invitation to create a family (valid 14 days). Returns the code – it is only shown once.</summary>
    public async Task<string> CreateInviteAsync(string admin, string? note)
    {
        var code = Codes.New(Codes.JoinCodeLength);
        auth.OneTimeCodes.Add(new OneTimeCode
        {
            Kind = OneTimeCodeKind.Invite,
            CodeHash = Codes.Hash(code),
            Note = Clean(note),
            CreatedBy = admin,
            ExpiresAt = Now + InviteLifetime,
        });
        await CleanUpAsync();
        await auth.SaveChangesAsync();
        log.LogWarning("Admin {Admin} made an invitation ({Note})", admin, Clean(note));
        return code;
    }

    public async Task DeleteInviteAsync(string admin, int id)
    {
        await auth.OneTimeCodes.Where(c => c.Id == id && c.Kind == OneTimeCodeKind.Invite).ExecuteDeleteAsync();
        log.LogWarning("Admin {Admin} deleted invitation {Id}", admin, id);
    }

    /// <summary>A one-time reset code (valid 24 hours) for an adult who can't log in any more.</summary>
    public async Task<(string Code, Member Parent)> CreateResetAsync(string admin, string memberId)
    {
        var parent = await auth.Users.FirstOrDefaultAsync(u => u.Id == memberId && u.Kind == MemberKind.Parent)
            ?? throw new FamilyException("Den voksne findes ikke.");
        // Only the newest reset code for an adult works.
        await auth.OneTimeCodes.Where(c => c.Kind == OneTimeCodeKind.Reset && c.MemberId == parent.Id).ExecuteDeleteAsync();
        var code = Codes.New(Codes.JoinCodeLength);
        auth.OneTimeCodes.Add(new OneTimeCode
        {
            Kind = OneTimeCodeKind.Reset,
            CodeHash = Codes.Hash(code),
            MemberId = parent.Id,
            CreatedBy = admin,
            ExpiresAt = Now + ResetLifetime,
        });
        await auth.SaveChangesAsync();
        log.LogWarning("Admin {Admin} made a reset code for member {Member} in family {Family}", admin, parent.Id, parent.FamilyId);
        return (code, parent);
    }

    public async Task DeleteFamilyAsync(string admin, string familyId, string? confirmCode)
    {
        var family = await auth.Families.FirstOrDefaultAsync(f => f.Id == familyId) ?? throw new FamilyException("Familien findes ikke.");
        if (Codes.Normalize(confirmCode) != family.Code) throw new FamilyException("Skriv familiekoden for at bekræfte sletningen.");
        await families.DeleteFamilyByIdAsync(family.Id);
        log.LogWarning("Admin {Admin} deleted family {Family}", admin, family.Id);
    }

    /// <summary>Used and expired codes are not needed.</summary>
    private Task CleanUpAsync() =>
        auth.OneTimeCodes.Where(c => c.UsedAt != null || c.ExpiresAt < Now).ExecuteDeleteAsync();

    private static string? Clean(string? note)
    {
        var clean = string.Join(' ', (note ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return clean.Length == 0 ? null : clean.Length > 100 ? clean[..100] : clean;
    }
}
