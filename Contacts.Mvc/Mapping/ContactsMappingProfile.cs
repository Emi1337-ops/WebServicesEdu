using AutoMapper;
using Contacts.Mvc.Models;
using Microsoft.AspNetCore.Identity;

namespace Contacts.Mvc.Mapping;

public sealed class ContactsMappingProfile : Profile
{
    public ContactsMappingProfile()
    {
        CreateMap<RegisterForm, IdentityUser>(MemberList.None)
            .ForMember(account => account.UserName, options => options.MapFrom(form => form.Email));

        CreateProjection<Contact, ContactRow>()
            .ForCtorParam(nameof(ContactRow.GroupName), options => options.MapFrom(contact => contact.Group.Name));
    }
}
