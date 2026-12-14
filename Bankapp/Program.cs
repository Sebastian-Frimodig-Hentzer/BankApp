using Bankapp.Data;
using Bankapp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

#if DEBUG
// Rider kan starta en debugbyggnad direkt från Program.cs utan startprofil.
var startedWithoutProfile = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));
#endif

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
#if DEBUG
    EnvironmentName = startedWithoutProfile ? Environments.Development : null,
    ContentRootPath = startedWithoutProfile && !File.Exists("appsettings.json")
        ? AppContext.BaseDirectory
        : null,
#endif
});

#if DEBUG
if (startedWithoutProfile && string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://localhost:5107");
#endif

var bankConnection = builder.Configuration.GetConnectionString("Bank")
    ?? throw new InvalidOperationException("Ange ConnectionStrings:Bank enligt README.md.");

builder.Services.AddDbContext<BankContext>(options => options.UseSqlServer(bankConnection));
builder.Services.AddDbContext<StaffContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("Staff") ?? bankConnection,
    sql => sql.MigrationsHistoryTable("__StaffMigrationsHistory")));

builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<StaffContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login";
    options.AccessDeniedPath = "/Login/AccessDenied";
});
builder.Services.AddAuthorization();
builder.Services.AddRazorPages();
builder.Services.AddAutoMapper(_ => { }, typeof(BankMapping));
builder.Services.AddScoped<BankRepository>();
builder.Services.AddScoped<BankService>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
try
{
    await StaffSetup.InitializeAsync(app.Services, app.Configuration, app.Environment.IsDevelopment());
    app.MapStaticAssets();
    app.MapRazorPages().WithStaticAssets();
}
catch (Exception exception) when (app.Environment.IsDevelopment() &&
    (exception is SqlException || exception.InnerException is SqlException))
 {
     app.Logger.LogError(exception, "Bankapp kunde inte initiera SQL Server.");
     app.MapFallback(() => Results.Text(
         """
         Bankapp kunde inte ansluta till eller förbereda databasen.

         Kontrollera att SQL Server körs och att BankAppDatav2.bak har återställts.
         Utvecklingsprofilen använder databasen BankAppData på standardinstansen (.).
         Om din instans eller databas heter något annat, ange ConnectionStrings:Bank enligt README.md.
         Detaljer från SQL Server visas i körfönstret. Starta om appen när anslutningen är rätt.
         """,
         "text/plain; charset=utf-8",
         statusCode: StatusCodes.Status503ServiceUnavailable));
 }

app.Run();
