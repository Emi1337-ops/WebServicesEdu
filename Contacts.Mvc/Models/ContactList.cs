namespace Contacts.Mvc.Models;

public sealed record ContactList(IReadOnlyList<Contact> Contacts, IReadOnlyList<Group> Groups, int? GroupId);
