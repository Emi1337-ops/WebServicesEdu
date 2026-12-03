using Contacts.Mvc.Data;
using Contacts.Mvc.Mapping;
using Contacts.Mvc.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddAutoMapper(_ => { }, typeof(ContactsMappingProfile));
builder.Services.AddDbContext<ContactsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Contacts")));
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<ContactsDbContext>();
builder.Services.ConfigureApplicationCookie(options => options.Cookie.Name = "Contacts.Mvc.Auth");

var app = builder.Build();

Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "App_Data"));
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ContactsDbContext>().Database.MigrateAsync();
    await RoleSetup.InitializeAsync(scope.ServiceProvider, app.Configuration);
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Contacts}/{action=Index}/{id?}");

app.Run();
