using System.ComponentModel.DataAnnotations;

namespace Contacts.Mvc.Models;

public sealed class ContactForm
{
    [Required(ErrorMessage = "Введите имя.")]
    [StringLength(100, ErrorMessage = "Имя должно содержать не более 100 символов.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Введите телефон.")]
    [StringLength(40, ErrorMessage = "Телефон должен содержать не более 40 символов.")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Выберите группу.")]
    public int? GroupId { get; set; }

    public void ApplyTo(Contact contact)
    {
        contact.Name = Name.Trim();
        contact.Phone = Phone.Trim();
        contact.GroupId = GroupId!.Value;
    }
}
