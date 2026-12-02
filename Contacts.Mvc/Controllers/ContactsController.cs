using Contacts.Mvc.Data;
using Contacts.Mvc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Mvc.Controllers;

public sealed class ContactsController(ContactsDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? groupId, CancellationToken cancellationToken)
    {
        IQueryable<Contact> query = db.Contacts.AsNoTracking().Include(contact => contact.Group);
        if (groupId.HasValue)
        {
            query = query.Where(contact => contact.GroupId == groupId);
        }

        var groups = await GetGroupsAsync(cancellationToken);
        var contacts = await query.OrderBy(contact => contact.Name).ThenBy(contact => contact.Id)
            .ToListAsync(cancellationToken);
        return View(new ContactList(contacts, groups, groupId));
    }

    private Task<List<Group>> GetGroupsAsync(CancellationToken cancellationToken) =>
        db.Groups.AsNoTracking().OrderBy(group => group.Id).ToListAsync(cancellationToken);
}
