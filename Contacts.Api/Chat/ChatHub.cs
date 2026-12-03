using Contacts.Api.Contracts;
using Contacts.Api.Data;
using Contacts.Api.Models;
using Contacts.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Chat;

public interface IChatClient
{
    Task OnlineCountChanged(int count);
    Task OnlineUsersChanged(IReadOnlyList<OnlineUser> users);
    Task MessageReceived(ChatMessageResponse message);
    Task MessageDeleted(long id);
}

public sealed class ChatHub(ChatPresence presence, DirectoryDbContext db) : Hub<IChatClient>
{
    public override async Task OnConnectedAsync()
    {
        OnlineUser? user = null;
        if (Context.User?.IsInRole(ChatRoles.User) == true && Context.UserIdentifier is { } id)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, ChatPresence.Members);
            user = new OnlineUser(id, Context.User.Identity!.Name!);
        }
        await presence.SetAsync(Context.ConnectionId, user);
    }

    public override Task OnDisconnectedAsync(Exception? exception) =>
        presence.SetAsync(Context.ConnectionId, null);

    [Authorize(Roles = ChatRoles.User)]
    public async Task SendPublic(string text)
    {
        var saved = await SaveMessageAsync(text);
        await Clients.All.MessageReceived(saved);
    }

    [Authorize(Roles = ChatRoles.User)]
    public async Task SendPrivate(string recipientId, string text)
    {
        var recipient = presence.FindUser(recipientId);
        if (recipient is null || recipient.Id == Context.UserIdentifier)
        {
            throw new HubException("Выберите другого пользователя онлайн.");
        }

        var saved = await SaveMessageAsync(text, recipient);
        await Clients.Users([saved.SenderId, recipient.Id]).MessageReceived(saved);
    }

    [Authorize(Roles = ChatRoles.Administrator)]
    public async Task DeleteMessage(long id)
    {
        var callerId = Context.UserIdentifier;
        var query = db.ChatMessages.Where(message => message.Id == id && (message.RecipientId == null ||
            message.SenderId == callerId || message.RecipientId == callerId));
        var target = await query.Select(message => new { message.SenderId, message.RecipientId })
            .SingleOrDefaultAsync(Context.ConnectionAborted);
        if (target is null || await query.ExecuteDeleteAsync(Context.ConnectionAborted) == 0)
        {
            throw new HubException("Сообщение недоступно.");
        }

        var clients = target.RecipientId is null ? Clients.All : Clients.Users([target.SenderId, target.RecipientId]);
        await clients.MessageDeleted(id);
    }

    private async Task<ChatMessageResponse> SaveMessageAsync(string text, OnlineUser? recipient = null)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 2000)
        {
            throw new HubException("Введите сообщение длиной от 1 до 2000 символов.");
        }

        var message = new ChatMessage
        {
            Text = text.Trim(),
            SenderId = Context.UserIdentifier!,
            RecipientId = recipient?.Id,
            SentAtUtc = DateTime.UtcNow
        };
        db.ChatMessages.Add(message);
        await db.SaveChangesAsync(Context.ConnectionAborted);

        return new ChatMessageResponse(message.Id, message.Text, message.SenderId, Context.User!.Identity!.Name!,
            recipient?.Id, recipient?.Name, message.SentAtUtc);
    }
}
