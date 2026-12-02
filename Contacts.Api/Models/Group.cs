namespace Contacts.Api.Models;

public sealed class Group
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public ICollection<Contact> Contacts { get; } = new List<Contact>();
}
