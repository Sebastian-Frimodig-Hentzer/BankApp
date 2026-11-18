using Bankapp.Data;
using Bankapp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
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
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

await StaffSetup.InitializeAsync(app.Services, app.Configuration, app.Environment.IsDevelopment());
app.Run();
