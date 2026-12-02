using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

public class AppUser : IdentityUser
{
    public bool Enabled { get; set; }
    public bool ProfileReady { get; set; }
}
public class AuthDb(DbContextOptions<AuthDb> options) : IdentityDbContext<AppUser>(options) { }
public abstract class ConfirmedPasswordDto
{
    [Required, StringLength(128, MinimumLength = 10)]
    public string Password { get; init; } = "";

    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; init; } = "";
}

public sealed class RegisterDto : ConfirmedPasswordDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Nombre { get; init; } = "";

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = "";
}
public record LoginDto([Required, EmailAddress] string Email, [Required, StringLength(128)] string Password);
public record ForgotDto([Required, EmailAddress] string Email);
public sealed class ResetDto : ConfirmedPasswordDto
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";

    [Required, StringLength(4096)]
    public string Token { get; init; } = "";
}

public sealed class ChangeDto : ConfirmedPasswordDto
{
    [Required, StringLength(128)]
    public string CurrentPassword { get; init; } = "";
}
public record RoleDto([Required] string Role);
public record StateDto([property: System.Text.Json.Serialization.JsonRequired] bool Enabled);
public record SessionDto([Required] string UsuarioId, [Required] string Stamp);
