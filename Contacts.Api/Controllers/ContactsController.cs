using Contacts.Api.Contracts;
using Contacts.Api.Data;
using Contacts.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Controllers;

[ApiController]
[Route("api/contacts")]
public sealed class ContactsController(DirectoryDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ContactResponse>>> List(int? groupId, CancellationToken cancellationToken)
    {
        IQueryable<Contact> query = db.Contacts.AsNoTracking();
        if (groupId.HasValue)
        {
            query = query.Where(contact => contact.GroupId == groupId);
        }

        return await Project(query.OrderBy(contact => contact.Name).ThenBy(contact => contact.Id))
            .ToListAsync(cancellationToken);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContactResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var contact = await Project(db.Contacts.AsNoTracking().Where(contact => contact.Id == id))
            .SingleOrDefaultAsync(cancellationToken);
        return contact is null ? NotFound() : contact;
    }

    [HttpPost]
    public async Task<ActionResult<ContactResponse>> Create(ContactInput input, CancellationToken cancellationToken)
    {
        var group = await db.Groups.FindAsync([input.GroupId], cancellationToken);
        if (group is null) return InvalidGroup();

        var contact = new Contact { Name = input.Name.Trim(), Phone = input.Phone.Trim(), Group = group };
        db.Contacts.Add(contact);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 787 })
        {
            return InvalidGroup();
        }

        var response = new ContactResponse(contact.Id, contact.Name, contact.Phone, group.Id, group.Name);
        return CreatedAtAction(nameof(Get), new { id = contact.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Edit(int id, ContactInput input, CancellationToken cancellationToken)
    {
        if (!await db.Groups.AnyAsync(group => group.Id == input.GroupId, cancellationToken)) return InvalidGroup();

        var name = input.Name.Trim();
        var phone = input.Phone.Trim();
        try
        {
            var count = await db.Contacts.Where(contact => contact.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(contact => contact.Name, name)
                    .SetProperty(contact => contact.Phone, phone)
                    .SetProperty(contact => contact.GroupId, input.GroupId), cancellationToken);
            return count == 0 ? NotFound() : NoContent();
        }
        catch (SqliteException error) when (error.SqliteExtendedErrorCode == 787)
        {
            return InvalidGroup();
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var count = await db.Contacts.Where(contact => contact.Id == id).ExecuteDeleteAsync(cancellationToken);
        return count == 0 ? NotFound() : NoContent();
    }

    private ActionResult InvalidGroup()
    {
        ModelState.AddModelError(nameof(ContactInput.GroupId), "Выберите существующую группу.");
        return ValidationProblem(ModelState);
    }

    private static IQueryable<ContactResponse> Project(IQueryable<Contact> contacts) =>
        contacts.Select(contact => new ContactResponse(contact.Id, contact.Name, contact.Phone, contact.GroupId, contact.Group.Name));
}
