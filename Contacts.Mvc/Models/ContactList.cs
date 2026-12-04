namespace Contacts.Mvc.Models;

public sealed record ContactList(
    IReadOnlyList<ContactRow> Contacts, IReadOnlyList<Group> Groups, int? GroupId, string Sort);
