using System.ComponentModel.DataAnnotations;

namespace Contacts.Api.Contracts;

public sealed record ChatSession(string? UserId, string? DisplayName, bool IsAdministrator, string Token);

public class LoginInput
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";

    [Required]
    public string Password { get; init; } = "";
}

public sealed class RegisterInput : LoginInput
{
    [Required, StringLength(60)]
    public string Name { get; init; } = "";
}
