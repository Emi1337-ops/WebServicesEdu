using Contacts.Api.Contracts;
using Contacts.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Controllers;

[ApiController]
[Route("api/chat/messages")]
public sealed class ChatHistoryController(DirectoryDbContext db) : ControllerBase
{
    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public Task<List<ChatMessageResponse>> List(CancellationToken cancellationToken) =>
        db.ChatMessages.AsNoTracking().Where(message => message.RecipientId == null)
            .OrderBy(message => message.Id)
            .Select(message => new ChatMessageResponse(message.Id, message.Text, message.SenderId,
                message.Sender.UserName!, message.RecipientId, null, message.SentAtUtc))
            .ToListAsync(cancellationToken);
}
