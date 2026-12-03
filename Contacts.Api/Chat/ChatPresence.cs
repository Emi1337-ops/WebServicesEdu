using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Contacts.Api.Chat;

public sealed record OnlineUser(string Id, string Name);

public sealed class ChatPresence(IHubContext<ChatHub, IChatClient> hub)
{
    internal const string Members = "members";
    private readonly ConcurrentDictionary<string, OnlineUser> connections = new();
    private readonly SemaphoreSlim updates = new(1);

    public OnlineUser? FindUser(string userId) => connections.Values.FirstOrDefault(user => user.Id == userId);

    public async Task SetAsync(string connectionId, OnlineUser? user)
    {
        await updates.WaitAsync();
        try
        {
            if (user is null)
            {
                connections.TryRemove(connectionId, out _);
            }
            else
            {
                connections[connectionId] = user;
            }

            var online = connections.Values.DistinctBy(item => item.Id).OrderBy(item => item.Name).ToArray();
            await Task.WhenAll(
                hub.Clients.All.OnlineCountChanged(online.Length),
                hub.Clients.Group(Members).OnlineUsersChanged(online));
        }
        finally
        {
            updates.Release();
        }
    }
}
