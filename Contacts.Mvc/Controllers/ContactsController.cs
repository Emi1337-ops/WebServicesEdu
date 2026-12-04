using System.Linq.Dynamic.Core;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Contacts.Mvc.Data;
using Contacts.Mvc.Models;
using Contacts.Mvc.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Mvc.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class ContactsController(ContactsDbContext db, IMapper mapper) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? groupId, string? sort, CancellationToken cancellationToken)
    {
        IQueryable<Contact> query = db.Contacts.AsNoTracking();
        if (groupId.HasValue)
        {
            query = query.Where(contact => contact.GroupId == groupId);
        }

        var descending = string.Equals(sort, "desc", StringComparison.OrdinalIgnoreCase);
        var order = descending
            ? $"{nameof(Contact.Name)} descending, {nameof(Contact.Id)}"
            : $"{nameof(Contact.Name)}, {nameof(Contact.Id)}";
        var groups = await GetGroupsAsync(cancellationToken);
        var contacts = await query.OrderBy(order)
            .ProjectTo<ContactRow>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);
        return View(new ContactList(contacts, groups, groupId, descending ? "desc" : "asc"));
    }

    [HttpGet, Authorize(Roles = RoleSetup.User)]
    public Task<IActionResult> Create(CancellationToken cancellationToken) =>
        EditorAsync(new ContactForm(), "Добавление контакта", cancellationToken);

    [HttpPost, Authorize(Roles = RoleSetup.User)]
    public async Task<IActionResult> Create(ContactForm form, CancellationToken cancellationToken)
    {
        await ValidateGroupAsync(form, cancellationToken);
        if (!ModelState.IsValid)
        {
            return await EditorAsync(form, "Добавление контакта", cancellationToken);
        }

        var contact = new Contact();
        form.ApplyTo(contact);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, Authorize(Roles = RoleSetup.User)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var contact = await db.Contacts.FindAsync([id], cancellationToken);
        if (contact is null) return NotFound();

        return await EditorAsync(new ContactForm
        {
            Name = contact.Name,
            Phone = contact.Phone,
            GroupId = contact.GroupId
        }, "Редактирование контакта", cancellationToken);
    }

    [HttpPost, Authorize(Roles = RoleSetup.User)]
    public async Task<IActionResult> Edit(int id, ContactForm form, CancellationToken cancellationToken)
    {
        var contact = await db.Contacts.FindAsync([id], cancellationToken);
        if (contact is null) return NotFound();

        await ValidateGroupAsync(form, cancellationToken);
        if (!ModelState.IsValid)
        {
            return await EditorAsync(form, "Редактирование контакта", cancellationToken);
        }

        form.ApplyTo(contact);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, Authorize(Roles = RoleSetup.Administrator)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var contact = await db.Contacts.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return contact is null ? NotFound() : View(contact);
    }

    [HttpPost, ActionName(nameof(Delete)), Authorize(Roles = RoleSetup.Administrator)]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var count = await db.Contacts.Where(contact => contact.Id == id).ExecuteDeleteAsync(cancellationToken);
        return count == 0 ? NotFound() : RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> EditorAsync(ContactForm form, string title, CancellationToken cancellationToken)
    {
        ViewData["Title"] = title;
        ViewData["Groups"] = await GetGroupsAsync(cancellationToken);
        return View("Editor", form);
    }

    private async Task ValidateGroupAsync(ContactForm form, CancellationToken cancellationToken)
    {
        if (form.GroupId.HasValue && !await db.Groups.AnyAsync(group => group.Id == form.GroupId, cancellationToken))
        {
            ModelState.AddModelError(nameof(form.GroupId), "Выберите существующую группу.");
        }
    }

    private Task<List<Group>> GetGroupsAsync(CancellationToken cancellationToken) =>
        db.Groups.AsNoTracking().OrderBy(group => group.Id).ToListAsync(cancellationToken);
}
