using SportsUp.Components;
using SportsUp.Data;
using SportsUp.Services;
using SportsUp.Services.Implementations;
using SportsUp.Services.Interfaces;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---- database + services (SQL Server through Dapper) ----
builder.Services.AddSingleton<DatabaseConnection>();
builder.Services.AddScoped<UserSession>();                 // who is signed in (one per browser tab)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IHouseService, HouseService>();
builder.Services.AddScoped<ISportService, SportService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<ISportsCoordinatorService, SportsCoordinatorService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<IMatchScheduleService, MatchScheduleService>();
builder.Services.AddScoped<IMatchResultService, MatchResultService>();
builder.Services.AddScoped<IHouseStandingService, HouseStandingService>();
builder.Services.AddScoped<ISettingsService, SettingsService>();

// Singleton on purpose: the service raises a Changed event that every open page
// (admin review, calendar) listens to, so they must all share one instance.
builder.Services.AddSingleton<IAnnouncementService, AnnouncementService>();

var app = builder.Build();

// Make sure there is a first Admin account (username/password come from appsettings "Seed" section).
await DbSeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Uploaded files (house logos) are kept in the Windows app-data folder,
// outside the project, so Visual Studio never restarts the app when one is saved.
var uploadsPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "SportsUp", "uploads");
Directory.CreateDirectory(uploadsPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();