namespace Contacts.Mvc.Models;

public sealed class Contact
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;
}
