using Contacts.Api.Security;
using Microsoft.AspNetCore.SignalR;

namespace Contacts.Api.Chat;

public interface IChatClient
{
    Task OnlineCountChanged(int count);
    Task OnlineUsersChanged(IReadOnlyList<OnlineUser> users);
}

public sealed class ChatHub(ChatPresence presence) : Hub<IChatClient>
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
}
