namespace Contacts.Api.Contracts;

public sealed record ChatMessageResponse(
    long Id, string Text, string SenderId, string SenderName, string? RecipientId,
    string? RecipientName, DateTime SentAtUtc);
