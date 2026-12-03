using Microsoft.AspNetCore.Identity;

namespace Contacts.Api.Models;

public sealed class ChatMessage
{
    public long Id { get; set; }
    public string Text { get; set; } = "";
    public string SenderId { get; set; } = "";
    public IdentityUser Sender { get; set; } = null!;
    public string? RecipientId { get; set; }
    public IdentityUser? Recipient { get; set; }
    public DateTime SentAtUtc { get; set; }
}
