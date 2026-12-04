using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Contacts.Api.Jobs;

public sealed class WelcomeEmailOptions
{
    public string From { get; set; } = "chat@example.invalid";
    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public string? SmtpUser { get; set; }
    public string? SmtpPassword { get; set; }
    public bool UseTls { get; set; } = true;
    public string PickupDirectory { get; set; } = "App_Data/outbox";
}

public sealed class WelcomeEmail(
    UserManager<IdentityUser> users,
    IOptions<WelcomeEmailOptions> options,
    IWebHostEnvironment environment,
    ILogger<WelcomeEmail> logger)
{
    public async Task SendAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId);
        if (user?.Email is null) return;

        var settings = options.Value;
        using var message = new MailMessage(settings.From, user.Email,
            "Регистрация в чате", $"Здравствуйте, {user.UserName}! Ваша учётная запись в чате создана.");
        using var smtp = new SmtpClient();
        if (string.IsNullOrWhiteSpace(settings.SmtpHost))
        {
            var directory = Path.GetFullPath(settings.PickupDirectory, environment.ContentRootPath);
            Directory.CreateDirectory(directory);
            smtp.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            smtp.PickupDirectoryLocation = directory;
        }
        else
        {
            smtp.Host = settings.SmtpHost;
            smtp.Port = settings.SmtpPort;
            smtp.EnableSsl = settings.UseTls;
            if (!string.IsNullOrEmpty(settings.SmtpUser))
            {
                smtp.Credentials = new NetworkCredential(settings.SmtpUser, settings.SmtpPassword);
            }
        }

        await smtp.SendMailAsync(message, cancellationToken);
        logger.LogInformation("Welcome email job completed for chat account {UserId}.", userId);
    }
}
