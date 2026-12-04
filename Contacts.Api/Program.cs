using Contacts.Api.Chat;
using Contacts.Api.Data;
using Contacts.Api.Jobs;
using Contacts.Api.Security;
using Hangfire;
using Hangfire.Storage.SQLite;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<DirectoryDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Directory")));
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters = string.Empty;
}).AddEntityFrameworkStores<DirectoryDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Contacts.Chat.Auth";
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddSignalR();
builder.Services.AddSingleton<ChatPresence>();
var jobsDatabase = Path.GetFullPath(builder.Configuration["Jobs:DatabasePath"] ?? "App_Data/hangfire.db",
    builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(jobsDatabase)!);
builder.Services.AddHangfire(configuration => configuration.UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings().UseSQLiteStorage(jobsDatabase));
builder.Services.AddHangfireServer();
builder.Services.Configure<WelcomeEmailOptions>(builder.Configuration.GetSection("Email"));

var app = builder.Build();

Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "App_Data"));
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DirectoryDbContext>().Database.MigrateAsync();
    await ChatRoles.InitializeAsync(scope.ServiceProvider, app.Configuration);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Список контактов API"));
}

app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.UseHangfireDashboard();
}

app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<PurgeChatMessages>(
    PurgeChatMessages.Id, job => job.ExecuteAsync(CancellationToken.None), "0 */12 * * *",
    new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

app.Run();
