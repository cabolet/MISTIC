using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Runtime.Loader;

var builder = WebApplication.CreateBuilder(args);

// 1. SERVICES CONFIGURATIE
// Hiermee dwingen we af dat de app de static assets (CSS/JS) van de andere projecten ziet
builder.WebHost.UseStaticWebAssets();

// Razor Pages configureren en de andere projecten 'monteren'
var mvcBuilder = builder.Services.AddRazorPages()
    .AddRazorRuntimeCompilation();

// Load ApplicationParts from current bin folder (copied by post-build event)
try
{
    var baseDir = AppDomain.CurrentDomain.BaseDirectory;
    var kaballaPath = Path.Combine(baseDir, "MCA_KABALL_CS.dll");
    var horoscopePath = Path.Combine(baseDir, "MCA_HOROSCOPE_CS.dll");

    Console.WriteLine($"[DEBUG] Base directory: {baseDir}");
    Console.WriteLine($"[DEBUG] Looking for: {kaballaPath}");
    Console.WriteLine($"[DEBUG] Looking for: {horoscopePath}");

    if (File.Exists(kaballaPath))
    {
        var kaballaAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(kaballaPath);
        mvcBuilder.AddApplicationPart(kaballaAssembly);
        Console.WriteLine($"✓ Loaded MCA_KABALL_CS");
        Console.WriteLine($"  Assembly: {kaballaAssembly.FullName}");

        var pageTypes = kaballaAssembly.GetTypes()
            .Where(t => typeof(PageModel).IsAssignableFrom(t) && !t.IsAbstract)
            .Select(t => t.FullName)
            .Take(5);
        Console.WriteLine($"  Page models found: {string.Join(", ", pageTypes)}");
    }
    else
    {
        Console.WriteLine($"✗ MCA_KABALL_CS.dll not found");
    }

    if (File.Exists(horoscopePath))
    {
        var horoscopeAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(horoscopePath);
        mvcBuilder.AddApplicationPart(horoscopeAssembly);
        Console.WriteLine($"✓ Loaded MCA_HOROSCOPE_CS");
        Console.WriteLine($"  Assembly: {horoscopeAssembly.FullName}");

        var pageTypes = horoscopeAssembly.GetTypes()
            .Where(t => typeof(PageModel).IsAssignableFrom(t) && !t.IsAbstract)
            .Select(t => t.FullName)
            .Take(10);
        Console.WriteLine($"  Page models found: {string.Join(", ", pageTypes)}");

        // Register RadixService from the dynamically loaded assembly
        var radixServiceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.RadixService");
        if (radixServiceType != null)
        {
            builder.Services.AddScoped(radixServiceType);
            Console.WriteLine($"  ✓ Registered RadixService");
        }

        // Register ProgressionService from the dynamically loaded assembly
        var progressionServiceInterfaceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Pages.CALENDAR.IProgressionService");
        var progressionServiceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Pages.CALENDAR.ProgressionService");
        if (progressionServiceInterfaceType != null && progressionServiceType != null)
        {
            builder.Services.AddScoped(progressionServiceInterfaceType, progressionServiceType);
            Console.WriteLine($"  ✓ Registered ProgressionService");
        }
    }
    else
    {
        Console.WriteLine($"✗ MCA_HOROSCOPE_CS.dll not found");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"[ERROR] Failed to load assemblies: {ex.Message}");
    Console.WriteLine($"Stack: {ex.StackTrace}");
}

// Configure to discover pages from ApplicationParts
mvcBuilder.ConfigureApplicationPartManager(manager =>
{
    Console.WriteLine($"\n[DEBUG] ApplicationPart Manager - Total parts: {manager.ApplicationParts.Count}");
    foreach (var part in manager.ApplicationParts)
    {
        Console.WriteLine($"  - {part.Name} ({part.GetType().Name})");
    }
});

// Configure Razor Pages options to support pages from external assemblies
builder.Services.Configure<RazorPagesOptions>(options =>
{
    // This ensures that Razor Pages from ApplicationParts are discovered
    options.RootDirectory = "/Pages";
});

// View Engine instellingen voor de Shared paden (Header, LeftNav, etc.)
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.PageViewLocationFormats.Add("/Pages/FRAMESET/HEADER/{0}.cshtml");
    options.PageViewLocationFormats.Add("/Pages/FRAMESET/CONTENT/{0}.cshtml");
    options.PageViewLocationFormats.Add("/Pages/FRAMESET/LEFT_NAV/{0}.cshtml");
    options.PageViewLocationFormats.Add("/Pages/Shared/{0}.cshtml");
});

// Registreer je Helpers en Services
builder.Services.AddScoped<MCA_Shared.HELPERS.LogonHelper>();
builder.Services.AddScoped<MCA_Shared.HELPERS.AdminHelper>();
builder.Services.AddScoped<MCA_Shared.HELPERS.DatabaseHelper>();
// RadixService is registered dynamically when MCA_HOROSCOPE_CS.dll is loaded

// Sessie-beheer (Essentieel voor taal en inloggen)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".MCA.Shared.Session";
});

// Authenticatie instellingen
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/LOGON/Logon";
        options.LogoutPath = "/LOGON/Logout";
        options.AccessDeniedPath = "/Error";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// 2. MIDDLEWARE PIPELINE
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Laadt CSS/Images uit wwwroot van alle gekoppelde projecten
app.UseRouting();
app.UseSession(); // Moet voor de taal-handler staan

// Taal-handler Middleware (Centraal geregeld)
app.Use(async (context, next) =>
{
    if (context.Request.Query["handler"] == "ChangeLanguage")
    {
        string? culture = context.Request.Query["culture"];
        if (!string.IsNullOrEmpty(culture))
        {
            context.Session.SetString("SelectedLanguage", culture.ToLower());
        }
        context.Response.Redirect(context.Request.Path);
        return;
    }
    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

// Default route: Ga direct naar de Homepage in het content gedeelte
app.MapGet("/", context =>
{
    context.Response.Redirect("/Index");
    return Task.CompletedTask;
});

app.Run();
