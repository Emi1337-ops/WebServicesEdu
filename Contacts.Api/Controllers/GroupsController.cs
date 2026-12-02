using Contacts.Api.Contracts;
using Contacts.Api.Data;
using Contacts.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Controllers;

[ApiController]
[Route("api/groups")]
public sealed class GroupsController(DirectoryDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GroupResponse>>> List(string? name, CancellationToken cancellationToken)
    {
        IQueryable<Group> query = db.Groups.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.Where(group => group.Name.Contains(name.Trim()));
        }

        return await query.OrderBy(group => group.Name).ThenBy(group => group.Id)
            .Select(group => new GroupResponse(group.Id, group.Name)).ToListAsync(cancellationToken);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GroupResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var group = await db.Groups.AsNoTracking().Where(group => group.Id == id)
            .Select(group => new GroupResponse(group.Id, group.Name)).SingleOrDefaultAsync(cancellationToken);
        return group is null ? NotFound() : group;
    }

    [HttpPost]
    public async Task<ActionResult<GroupResponse>> Create(GroupInput input, CancellationToken cancellationToken)
    {
        var group = new Group { Name = input.Name.Trim() };
        db.Groups.Add(group);
        await db.SaveChangesAsync(cancellationToken);
        var response = new GroupResponse(group.Id, group.Name);
        return CreatedAtAction(nameof(Get), new { id = group.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Edit(int id, GroupInput input, CancellationToken cancellationToken)
    {
        var name = input.Name.Trim();
        var count = await db.Groups.Where(group => group.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(group => group.Name, name), cancellationToken);
        return count == 0 ? NotFound() : NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var count = await db.Groups.Where(group => group.Id == id && !group.Contacts.Any())
            .ExecuteDeleteAsync(cancellationToken);
        if (count != 0) return NoContent();

        return await db.Groups.AnyAsync(group => group.Id == id, cancellationToken)
            ? Conflict(new ProblemDetails { Detail = "Переместите контакты группы перед её удалением." })
            : NotFound();
    }
}
