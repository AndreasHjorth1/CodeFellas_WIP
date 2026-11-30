using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Prosjekt.DataAccess;
using Prosjekt.DataAccess.Repositories;
using Prosjekt.Models.Entities;
using Prosjekt.Services;
using NetTopologySuite.IO.Converters;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 30 * 1024 * 1024;
});

builder.AddServiceDefaults();

builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

        var messages = options.ModelBindingMessageProvider;
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"«{value}» er ikke en gyldig verdi for {field}.");
        messages.SetMissingBindRequiredValueAccessor(field => $"{field} må fylles ut.");
        messages.SetMissingKeyOrValueAccessor(() => "En verdi mangler.");
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "Forespørselen mangler innhold.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"«{value}» er ikke en gyldig verdi.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Verdien er ikke gyldig.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "Verdien må være et tall.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"Verdien er ikke gyldig for {field}.");
        messages.SetValueIsInvalidAccessor(value => $"«{value}» er ikke en gyldig verdi.");
        messages.SetValueMustBeANumberAccessor(field => $"{field} må være et tall.");
        messages.SetValueMustNotBeNullAccessor(_ => "Feltet må fylles ut.");
    })
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new GeoJsonConverterFactory()));

/// <summary>
/// Tilkoblingsstrenger fra Aspire:
/// MapdbApp = appbruker, bare lese og endre data. Brukes av appen.
/// Mapdb = root. Brukes bare til migreringer ved oppstart.
/// </summary>
var connectionString = builder.Configuration.GetConnectionString("MapdbApp")
    ?? throw new InvalidOperationException(
        "Mangler tilkoblingsstrengen 'MapdbApp'. Start appen via Prosjekt.AppHost.");
var adminConnectionString = builder.Configuration.GetConnectionString("Mapdb")
    ?? throw new InvalidOperationException(
        "Mangler tilkoblingsstrengen 'Mapdb'. Start appen via Prosjekt.AppHost.");

var serverVersion = new MariaDbServerVersion(new Version(11, 4, 0));
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        connectionString,
        serverVersion,
        mySqlOptions => mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null
        )
    )
);

builder.Services.AddSingleton<IEmailSender, ConsoleEmailSender>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditLogService>();

var identityBuilder = builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 10;
    })
    .AddErrorDescriber<NorwegianIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

var dataAccessProvider = builder.Configuration["DataAccess:Provider"] ?? "EntityFramework";
switch (dataAccessProvider.ToUpperInvariant())
{
    case "ENTITYFRAMEWORK":
        identityBuilder.AddEntityFrameworkStores<ApplicationDbContext>();
        builder.Services.AddScoped<IResourceRepository, ResourceRepository>();
        builder.Services.AddScoped<INeedRepository, NeedRepository>();
        builder.Services.AddScoped<IAllocationRepository, AllocationRepository>();
        builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        break;
    default:
        throw new InvalidOperationException(
            $"DataAccess:Provider '{dataAccessProvider}' er ugyldig. Bruk EntityFramework.");
}

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login/";
    options.AccessDeniedPath = "/Account/AccessDenied/";
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        /// <summary>
        /// Migreringer trenger CREATE/ALTER/DROP, så de kjøres med root.
        /// Seedingen under bruker appens vanlige DbContext (appbruker).
        /// </summary>
        var adminOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseMySql(adminConnectionString, serverVersion)
            .Options;
        using (var adminDb = new ApplicationDbContext(adminOptions))
        {
            adminDb.Database.Migrate();
        }

        var dbContext = services.GetRequiredService<ApplicationDbContext>();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await IdentitySeeder.SeedRolesAsync(roleManager);


        if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("SeedDemoData"))
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            await IdentitySeeder.SeedDevelopmentAdminAsync(userManager);
            await IdentitySeeder.SeedDevelopmentUserAsync(userManager);
            await IdentitySeeder.SeedDevelopmentCoordinatorAsync(userManager);

            var admin = await userManager.FindByEmailAsync(IdentitySeeder.DevelopmentAdminEmail);
            var coordinator = await userManager.FindByEmailAsync(IdentitySeeder.DevelopmentCoordinatorEmail);
            var user = await userManager.FindByEmailAsync(IdentitySeeder.DevelopmentUserEmail);
            await DataSeeder.SeedAsync(dbContext, user!.Id, coordinator!.Id, admin!.Id);
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "En feil oppstod under database-migrering eller seeding.");
    }
}

app.MapDefaultEndpoints();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/PageNotFound");

app.UseSecurityHeaders();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "controllerIndex",
    pattern: "{controller}",
    defaults: new { action = "Index" })
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=FrontPage}/{id?}")
    .WithStaticAssets();

app.Run();

