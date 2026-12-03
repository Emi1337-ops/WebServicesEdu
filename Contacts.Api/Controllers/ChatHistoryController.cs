using Contacts.Api.Contracts;
using Contacts.Api.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Controllers;

[ApiController]
[Route("api/chat/messages")]
public sealed class ChatHistoryController(DirectoryDbContext db) : ControllerBase
{
    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public Task<List<ChatMessageResponse>> List(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.ChatMessages.AsNoTracking()
            .Where(message => message.RecipientId == null ||
                (userId != null && (message.SenderId == userId || message.RecipientId == userId)))
            .OrderBy(message => message.Id)
            .Select(message => new ChatMessageResponse(message.Id, message.Text, message.SenderId,
                message.Sender.UserName!, message.RecipientId,
                message.Recipient == null ? null : message.Recipient.UserName, message.SentAtUtc))
            .ToListAsync(cancellationToken);
    }
}
