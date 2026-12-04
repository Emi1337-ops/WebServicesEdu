using Contacts.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Jobs;

public sealed class PurgeChatMessages(
    DirectoryDbContext db,
    IConfiguration configuration,
    ILogger<PurgeChatMessages> logger)
{
    public const string Id = "purge-chat-messages";

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var days = configuration.GetValue<int?>("Chat:MessageRetentionDays");
        if (days is not > 0)
        {
            logger.LogInformation("Chat cleanup skipped because Chat:MessageRetentionDays is unset or non-positive.");
            return;
        }

        var threshold = DateTime.UtcNow.AddDays(-days.Value);
        var deleted = await db.ChatMessages.Where(message => message.SentAtUtc < threshold)
            .ExecuteDeleteAsync(cancellationToken);
        logger.LogInformation("Chat cleanup deleted {Count} messages older than {Threshold}.", deleted, threshold);
    }
}
