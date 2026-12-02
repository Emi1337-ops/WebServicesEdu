using System.ComponentModel.DataAnnotations;

namespace Contacts.Api.Contracts;

public sealed record ContactResponse(int Id, string Name, string Phone, int GroupId, string GroupName);

public sealed class ContactInput
{
    [Required, StringLength(100)]
    public string Name { get; init; } = "";

    [Required, StringLength(40)]
    public string Phone { get; init; } = "";

    [Range(1, int.MaxValue)]
    public int GroupId { get; init; }
}
