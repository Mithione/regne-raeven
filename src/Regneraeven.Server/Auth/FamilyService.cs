using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Regneraeven.Core.Progress;
using Regneraeven.Web;
using Regneraeven.Web.Controllers;
using Regneraeven.Web.Data;

namespace Regneraeven.Server.Auth;

/// <summary>Something the user did wrong – shown as a message on the form.</summary>
public sealed class FamilyException(string message) : Exception(message);

/// <summary>Creates families, parents, children and join codes. Every method checks that it stays inside one family.</summary>
public class FamilyService(AuthDb auth, AppDb app, UserManager<Member> users, TimeProvider clock)
{
    public static readonly TimeSpan JoinCodeLifetime = TimeSpan.FromHours(24);

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public static string UserNameFor(string familyId, string name) => $"{familyId}:{name}";

    /// <summary>Trims and tidies a name; throws if it can't be used.</summary>
    public static string CleanName(string? name)
    {
        var clean = string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length == 0) throw new FamilyException("Skriv et navn.");
        if (clean.Length > 40) throw new FamilyException("Navnet må højst være 40 tegn.");
        if (clean.Any(char.IsControl)) throw new FamilyException("Navnet indeholder ugyldige tegn.");
        return clean;
    }

    public Task<Family?> FindFamilyByCodeAsync(string? code)
    {
        var normalized = Codes.Normalize(code);
        return normalized.Length == 0 ? Task.FromResult<Family?>(null) : auth.Families.FirstOrDefaultAsync(f => f.Code == normalized);
    }

    /// <summary>The member that would log in with this family code and name, or null.</summary>
    public async Task<Member?> FindForLoginAsync(string? familyCode, string? name)
    {
        if (await FindFamilyByCodeAsync(familyCode) is not { } family) return null;
        string clean;
        try { clean = CleanName(name); } catch (FamilyException) { return null; }
        return await users.FindByNameAsync(UserNameFor(family.Id, clean));
    }

    /// <summary>A new family with its first parent.</summary>
    public async Task<(Family Family, Member Parent)> CreateFamilyAsync(string? parentName, string? password)
    {
        var name = CleanName(parentName);
        string code;
        do code = Codes.New(Codes.FamilyCodeLength);
        while (await auth.Families.AnyAsync(f => f.Code == code));

        var family = new Family { Code = code };
        auth.Families.Add(family);
        try
        {
            var parent = await CreateMemberAsync(family.Id, name, MemberKind.Parent, password ?? "");
            return (family, parent);
        }
        catch
        {
            auth.Entry(family).State = EntityState.Detached;
            throw;
        }
    }

    /// <summary>Another adult joins a family with a one-time code from a parent.</summary>
    public async Task<Member> JoinFamilyAsync(string? joinCode, string? parentName, string? password)
    {
        var hash = Codes.Hash(joinCode ?? "");
        var code = await auth.JoinCodes.FirstOrDefaultAsync(j => j.CodeHash == hash);
        if (code is null || code.UsedAt is not null || code.ExpiresAt < Now)
            throw new FamilyException("Koden er forkert eller udløbet. Bed om en ny.");
        var name = CleanName(parentName);
        var parent = await CreateMemberAsync(code.FamilyId, name, MemberKind.Parent, password ?? "");
        code.UsedAt = Now;
        await auth.SaveChangesAsync();
        return parent;
    }

    /// <summary>A one-time code (shown once) that lets another adult join the family within 24 hours.</summary>
    public async Task<string> CreateJoinCodeAsync(Member parent)
    {
        RequireParent(parent);
        var code = Codes.New(Codes.JoinCodeLength);
        // Old, unused codes from this parent are no longer needed.
        await auth.JoinCodes.Where(j => j.FamilyId == parent.FamilyId && (j.UsedAt != null || j.ExpiresAt < Now)).ExecuteDeleteAsync();
        auth.JoinCodes.Add(new JoinCode
        {
            FamilyId = parent.FamilyId,
            CodeHash = Codes.Hash(code),
            CreatedBy = parent.Id,
            ExpiresAt = Now + JoinCodeLifetime,
        });
        await auth.SaveChangesAsync();
        return code;
    }

    /// <summary>A child with its own login (name + picture code) and its Regneræven profile.</summary>
    public async Task<Profile> AddChildAsync(Member parent, string? name, int grade, string? color, string? pictures)
    {
        RequireParent(parent);
        var clean = CleanName(name);
        var secret = PictureSecret(pictures);
        var child = await CreateMemberAsync(parent.FamilyId, clean, MemberKind.Child, secret);
        var profile = new Profile
        {
            Name = clean,
            Avatar = Unlocks.Avatars[0].Key,
            Color = ProfilesController.Colors.Contains(color) ? color! : ProfilesController.Colors[0],
            Grade = grade is 5 or 6 ? grade : 5,
            FamilyId = parent.FamilyId,
            MemberId = child.Id,
        };
        app.Profiles.Add(profile);
        try
        {
            await app.SaveChangesAsync();
        }
        catch
        {
            await users.DeleteAsync(child);
            throw;
        }
        return profile;
    }

    public async Task ResetChildCodeAsync(Member parent, string childId, string? pictures)
    {
        var child = await ChildAsync(parent, childId);
        var secret = PictureSecret(pictures);
        var token = await users.GeneratePasswordResetTokenAsync(child);
        Check(await users.ResetPasswordAsync(child, token, secret));
        await users.SetLockoutEndDateAsync(child, null);
        await users.ResetAccessFailedCountAsync(child);
    }

    public async Task RenameChildAsync(Member parent, string childId, string? name)
    {
        var child = await ChildAsync(parent, childId);
        var clean = CleanName(name);
        child.DisplayName = clean;
        Check(await users.SetUserNameAsync(child, UserNameFor(child.FamilyId, clean)));
        await app.Profiles.Where(p => p.MemberId == child.Id && p.FamilyId == child.FamilyId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Name, clean));
    }

    /// <summary>Deletes the child's login and profile with everything saved on it.</summary>
    public async Task DeleteChildAsync(Member parent, string childId)
    {
        var child = await ChildAsync(parent, childId);
        await app.Profiles.Where(p => p.MemberId == child.Id && p.FamilyId == child.FamilyId).ExecuteDeleteAsync();
        Check(await users.DeleteAsync(child));
    }

    /// <summary>Deletes the whole family: all logins, profiles and everything saved on them.</summary>
    public async Task DeleteFamilyAsync(Member parent)
    {
        RequireParent(parent);
        await DeleteFamilyByIdAsync(parent.FamilyId);
    }

    /// <summary>Also used by the administrator.</summary>
    public async Task DeleteFamilyByIdAsync(string familyId)
    {
        await app.Profiles.Where(p => p.FamilyId == familyId).ExecuteDeleteAsync();
        // Members (with their Identity rows and reset codes), devices and join codes go with the family (cascade).
        await auth.Families.Where(f => f.Id == familyId).ExecuteDeleteAsync();
    }

    /// <summary>
    /// May a new family be created with this code? The setting Registration:Open lets anyone in; the code in
    /// Registration:InviteCode works any number of times; codes from the admin page work once.
    /// Returns the admin code to mark as used once the family exists.
    /// </summary>
    public async Task<OneTimeCode?> CheckInviteAsync(string? code, string? configuredCode, bool open)
    {
        if (open) return null;
        if (configuredCode is { Length: > 0 } && string.Equals(code?.Trim(), configuredCode, StringComparison.OrdinalIgnoreCase)) return null;
        var hash = Codes.Hash(code ?? "");
        var invite = await auth.OneTimeCodes.FirstOrDefaultAsync(c => c.CodeHash == hash && c.Kind == OneTimeCodeKind.Invite);
        if (invite is null || invite.UsedAt is not null || invite.ExpiresAt < Now || Codes.Normalize(code).Length == 0)
            throw new FamilyException("Invitationskoden er forkert eller udløbet.");
        return invite;
    }

    public async Task MarkUsedAsync(OneTimeCode code)
    {
        code.UsedAt = Now;
        await auth.SaveChangesAsync();
    }

    /// <summary>
    /// An adult with a reset code from the administrator chooses a new password. The authenticator app and recovery
    /// codes are cleared, so the adult sets up a new app right after (the code proves who they are instead).
    /// </summary>
    public async Task<Member> ResetParentAsync(string? familyCode, string? name, string? resetCode, string? newPassword)
    {
        const string wrong = "Familiekode, navn eller nulstillingskode passer ikke – eller koden er udløbet.";
        var member = await FindForLoginAsync(familyCode, name);
        var hash = Codes.Hash(resetCode ?? "");
        var code = await auth.OneTimeCodes.FirstOrDefaultAsync(c => c.CodeHash == hash && c.Kind == OneTimeCodeKind.Reset);
        if (member is null || member.Kind != MemberKind.Parent || code is null || code.MemberId != member.Id
            || code.UsedAt is not null || code.ExpiresAt < Now || Codes.Normalize(resetCode).Length == 0)
            throw new FamilyException(wrong);

        var token = await users.GeneratePasswordResetTokenAsync(member);
        Check(await users.ResetPasswordAsync(member, token, newPassword ?? ""));
        await users.SetTwoFactorEnabledAsync(member, false);
        await users.ResetAuthenticatorKeyAsync(member);
        await users.GenerateNewTwoFactorRecoveryCodesAsync(member, 0);
        // A lost or stolen phone may hold a passkey – they all go; new ones are added after logging in again.
        foreach (var passkey in await users.GetPasskeysAsync(member)) await users.RemovePasskeyAsync(member, passkey.CredentialId);
        await users.SetLockoutEndDateAsync(member, null);
        await users.ResetAccessFailedCountAsync(member);
        await MarkUsedAsync(code);
        return member;
    }

    public async Task ChangePasswordAsync(Member parent, string? current, string? newPassword)
    {
        RequireParent(parent);
        Check(await users.ChangePasswordAsync(parent, current ?? "", newPassword ?? ""));
    }

    private async Task<Member> CreateMemberAsync(string familyId, string name, MemberKind kind, string secret)
    {
        var member = new Member
        {
            FamilyId = familyId,
            Kind = kind,
            DisplayName = name,
            UserName = UserNameFor(familyId, name),
        };
        Check(await users.CreateAsync(member, secret));
        return member;
    }

    private async Task<Member> ChildAsync(Member parent, string childId)
    {
        RequireParent(parent);
        var child = await users.FindByIdAsync(childId);
        if (child is null || child.FamilyId != parent.FamilyId || child.Kind != MemberKind.Child)
            throw new FamilyException("Barnet findes ikke.");
        return child;
    }

    private static void RequireParent(Member member)
    {
        if (member.Kind != MemberKind.Parent) throw new FamilyException("Det kan kun en voksen gøre.");
    }

    private static string PictureSecret(string? pictures)
    {
        var parsed = PicturePassword.Parse(pictures) ?? throw new FamilyException($"Vælg {PicturePassword.Length} billeder til billedkoden.");
        if (PicturePassword.IsTooSimple(parsed)) throw new FamilyException("Billedkoden må ikke være det samme billede fire gange.");
        return PicturePassword.ToSecret(parsed);
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new FamilyException(string.Join(" ", result.Errors.Select(Danish).Distinct()));
    }

    private static string Danish(IdentityError e) => e.Code switch
    {
        "DuplicateUserName" => "Det navn er allerede brugt i familien.",
        "InvalidUserName" => "Navnet indeholder ugyldige tegn.",
        "PasswordTooShort" => $"Adgangskoden skal være mindst {MemberSetup.PasswordLength} tegn.",
        "PasswordMismatch" => "Den nuværende adgangskode er forkert.",
        _ => e.Description,
    };
}

/// <summary>Identity settings and the claims every login carries (family and parent/child).</summary>
public static class MemberSetup
{
    public const int PasswordLength = 10;

    public static void Configure(IdentityOptions o)
    {
        // Version 3 of Identity's tables adds passkeys (AspNetUserPasskeys). AuthDb reads it from these options.
        o.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
        // Names can be anything ("Åse", "Mor") – they are only unique within a family.
        o.User.AllowedUserNameCharacters = "";
        o.User.RequireUniqueEmail = false;
        // Long rather than complicated (NIST advice). Children use picture codes instead.
        o.Password.RequiredLength = PasswordLength;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        // A picture code is short, so stop guessing after a few wrong tries.
        o.Lockout.AllowedForNewUsers = true;
        o.Lockout.MaxFailedAccessAttempts = 6;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    }
}

public sealed class MemberClaimsFactory(UserManager<Member> users, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<Member>(users, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Member user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(RegneraevenClaims.Family, user.FamilyId));
        identity.AddClaim(new Claim(RegneraevenClaims.Kind, user.Kind == MemberKind.Parent ? RegneraevenClaims.Parent : RegneraevenClaims.Child));
        identity.AddClaim(new Claim("rr:name", user.DisplayName));
        return identity;
    }
}
