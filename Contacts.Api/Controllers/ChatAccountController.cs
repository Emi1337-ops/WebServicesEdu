using Contacts.Api.Contracts;
using Contacts.Api.Data;
using Contacts.Api.Jobs;
using Contacts.Api.Security;
using Hangfire;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Contacts.Api.Controllers;

[ApiController]
[Route("api/chat/session")]
[AutoValidateAntiforgeryToken]
public sealed class ChatAccountController(
    DirectoryDbContext db,
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    IBackgroundJobClient jobs,
    ILogger<ChatAccountController> logger) : ControllerBase
{
    [HttpGet]
    public ChatSession Session([FromServices] IAntiforgery antiforgery)
    {
        var token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken!;
        return new ChatSession(users.GetUserId(User), User.Identity?.Name, User.IsInRole(ChatRoles.Administrator), token);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterInput input, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var account = new IdentityUser { UserName = input.Name.Trim(), Email = input.Email };
        var result = await users.CreateAsync(account, input.Password);
        if (result.Succeeded)
        {
            result = await users.AddToRoleAsync(account, ChatRoles.User);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return ValidationProblem(ModelState);
        }

        await transaction.CommitAsync(cancellationToken);
        try
        {
            jobs.Enqueue<WelcomeEmail>(job => job.SendAsync(account.Id, CancellationToken.None));
        }
        catch (BackgroundJobClientException error)
        {
            logger.LogError(error, "Could not queue the welcome email for chat account {UserId}.", account.Id);
        }

        await signIn.SignInAsync(account, isPersistent: false);
        return NoContent();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        var account = await users.FindByEmailAsync(input.Email);
        if (account is null || !(await signIn.PasswordSignInAsync(account, input.Password, false, true)).Succeeded)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Не удалось войти. Проверьте e-mail и пароль.");
        }
        return NoContent();
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }
}
