using System.ComponentModel.DataAnnotations;

namespace Contacts.Api.Contracts;

public sealed record GroupResponse(int Id, string Name);

public sealed class GroupInput
{
    [Required, StringLength(100)]
    public string Name { get; init; } = "";
}
