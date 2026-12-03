using AutoMapper;
using Contacts.Mvc.Data;
using Contacts.Mvc.Models;
using Contacts.Mvc.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Contacts.Mvc.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class AccountController(
    ContactsDbContext db,
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    IMapper mapper) : Controller
{
    [HttpGet]
    public IActionResult Register() => View(new RegisterForm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(form);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var account = mapper.Map<IdentityUser>(form);
        var result = await users.CreateAsync(account, form.Password);
        if (result.Succeeded)
        {
            result = await users.AddToRoleAsync(account, RoleSetup.User);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(form);
        }

        await transaction.CommitAsync(cancellationToken);
        await signIn.SignInAsync(account, isPersistent: false);
        return RedirectToAction("Index", "Contacts");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginForm());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(form);

        var result = await signIn.PasswordSignInAsync(form.Email, form.Password, isPersistent: false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Не удалось войти. Проверьте e-mail и пароль.");
            return View(form);
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Contacts");
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Contacts");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
