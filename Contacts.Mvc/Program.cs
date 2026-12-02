using Contacts.Mvc.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ContactsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Contacts")));

var app = builder.Build();

Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "App_Data"));
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ContactsDbContext>().Database.MigrateAsync();
}

app.UseStaticFiles();
app.UseRouting();
app.MapControllerRoute("default", "{controller=Contacts}/{action=Index}/{id?}");

app.Run();
