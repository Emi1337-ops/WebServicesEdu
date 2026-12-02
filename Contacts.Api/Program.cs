using Contacts.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddDbContext<DirectoryDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Directory")));

var app = builder.Build();

Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "App_Data"));
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DirectoryDbContext>().Database.MigrateAsync();
}

app.MapControllers();

app.Run();
