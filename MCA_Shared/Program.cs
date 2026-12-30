using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Runtime.Loader;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// 1. SERVICES CONFIGURATIE
// Hiermee dwingen we af dat de app de static assets (CSS/JS) van de andere projecten ziet
builder.WebHost.UseStaticWebAssets();

// Razor Pages configureren en de andere projecten 'monteren'
var mvcBuilder = builder.Services.AddRazorPages()
    .AddRazorRuntimeCompilation(options =>
    {
        // ENABLE RUNTIME COMPILATION FOR APPLICATION PARTS (MCA_HOROSCOPE_CS, MCA_KABALLA_CS)
        // This makes .cshtml changes visible WITHOUT rebuild during development
        var basePath = AppDomain.CurrentDomain.BaseDirectory;
        var horoscopeViewsPath = Path.Combine(basePath, "..", "..", "..", "..", "MCA_HOROSCOPE_CS", "Pages");
        var kaballaViewsPath = Path.Combine(basePath, "..", "..", "..", "..", "MCA_KABALLA_CS", "Pages");
        var ichingViewsPath = Path.Combine(basePath, "..", "..", "..", "..", "MCA_ICHING_CS", "Pages");

        if (Directory.Exists(horoscopeViewsPath))
        {
            options.FileProviders.Add(new Microsoft.Extensions.FileProviders.PhysicalFileProvider(horoscopeViewsPath));
            Console.WriteLine($"✓ Added MCA_HOROSCOPE_CS views for runtime compilation: {horoscopeViewsPath}");
        }

        if (Directory.Exists(kaballaViewsPath))
        {
            options.FileProviders.Add(new Microsoft.Extensions.FileProviders.PhysicalFileProvider(kaballaViewsPath));
            Console.WriteLine($"✓ Added MCA_KABALLA_CS views for runtime compilation: {kaballaViewsPath}");
        }

        if (Directory.Exists(ichingViewsPath))
        {
            options.FileProviders.Add(new Microsoft.Extensions.FileProviders.PhysicalFileProvider(ichingViewsPath));
            Console.WriteLine($"✓ Added MCA_ICHING_CS views for runtime compilation: {ichingViewsPath}");
        }
    });

// Enable Controllers for API endpoints
builder.Services.AddControllers();
builder.Services.AddHttpClient();
builder.Services.AddScoped<MCA_Shared.Services.OllamaService>();

// Load ApplicationParts from current bin folder (copied by post-build event)
Assembly? horoscopeAssembly = null;
Assembly? kaballaAssembly = null;
Assembly? ichingAssembly = null;

try
{
    var baseDir = AppDomain.CurrentDomain.BaseDirectory;
    var kaballaPath = Path.Combine(baseDir, "MCA_KABALL_CS.dll");
    var horoscopePath = Path.Combine(baseDir, "MCA_HOROSCOPE_CS.dll");
    var ichingPath = Path.Combine(baseDir, "MCA_ICHING_CS.dll");

    Console.WriteLine($"[DEBUG] Base directory: {baseDir}");
    Console.WriteLine($"[DEBUG] Looking for: {kaballaPath}");
    Console.WriteLine($"[DEBUG] Looking for: {horoscopePath}");
    Console.WriteLine($"[DEBUG] Looking for: {ichingPath}");

    if (File.Exists(kaballaPath))
    {
        kaballaAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(kaballaPath);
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

    if (File.Exists(ichingPath))
    {
        ichingAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(ichingPath);
        mvcBuilder.AddApplicationPart(ichingAssembly);
        Console.WriteLine($"✓ Loaded MCA_ICHING_CS");
        Console.WriteLine($"  Assembly: {ichingAssembly.FullName}");
    }
    else
    {
        Console.WriteLine($"✗ MCA_ICHING_CS.dll not found");
    }

    if (File.Exists(horoscopePath))
    {
        horoscopeAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(horoscopePath);
        mvcBuilder.AddApplicationPart(horoscopeAssembly);
        Console.WriteLine($"✓ Loaded MCA_HOROSCOPE_CS");
        Console.WriteLine($"  Assembly: {horoscopeAssembly.FullName}");

        var pageTypes = horoscopeAssembly.GetTypes()
            .Where(t => typeof(PageModel).IsAssignableFrom(t) && !t.IsAbstract)
            .Select(t => t.FullName)
            .Take(10);
        Console.WriteLine($"  Page models found: {string.Join(", ", pageTypes)}");

        // Register ProgressionService from the dynamically loaded assembly
        var progressionServiceInterfaceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Pages.CALENDAR.IProgressionService");
        var progressionServiceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Pages.CALENDAR.ProgressionService");
        if (progressionServiceInterfaceType != null && progressionServiceType != null)
        {
            builder.Services.AddScoped(progressionServiceInterfaceType, progressionServiceType);
            Console.WriteLine($"  ✓ Registered ProgressionService");
        }

        // Register RadixService from the dynamically loaded assembly
        var radixServiceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.RadixService");
        if (radixServiceType != null)
        {
            builder.Services.AddScoped(radixServiceType);
            Console.WriteLine($"  ✓ Registered RadixService");
        }

        // Register PlanetService from the dynamically loaded assembly
        var planetServiceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.PlanetService");
        if (planetServiceType != null)
        {
            builder.Services.AddScoped(planetServiceType);
            Console.WriteLine($"  ✓ Registered PlanetService");
        }

        // Register HoroscopeService from the dynamically loaded assembly
        var horoscopeServiceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.HoroscopeService");
        if (horoscopeServiceType != null)
        {
            builder.Services.AddScoped(horoscopeServiceType);
            Console.WriteLine($"  ✓ Registered HoroscopeService");
        }

        // Register RadixRenderer from the dynamically loaded assembly
        var radixRendererType = horoscopeAssembly.GetType("MCA_HOROSCOPE_SC.Services.RadixRenderer");
        if (radixRendererType != null)
        {
            builder.Services.AddScoped(radixRendererType, sp =>
            {
                // RadixRenderer constructor expects ILogger<RadixRenderer>
                // Use ILoggerFactory to create the correct generic ILogger<T>
                var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
                var createLoggerMethod = typeof(LoggerFactoryExtensions)
                    .GetMethod("CreateLogger", new[] { typeof(ILoggerFactory) })!
                    .MakeGenericMethod(radixRendererType);
                var typedLogger = createLoggerMethod.Invoke(null, new object[] { loggerFactory });
                return Activator.CreateInstance(radixRendererType, new object[] { typedLogger! })!;
            });
            Console.WriteLine($"  ✓ Registered RadixRenderer");
        }

        // Register HoroscopeAnalysisContextService from the dynamically loaded assembly
        var analysisCtxType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.HoroscopeAnalysisContextService");
        if (analysisCtxType != null)
        {
            builder.Services.AddScoped(analysisCtxType);
            Console.WriteLine($"  ✓ Registered HoroscopeAnalysisContextService");
        }

        var progAspectType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.ProgressionAspectService");
        if (progAspectType != null)
        {
            builder.Services.AddScoped(progAspectType);
            Console.WriteLine($"  ✓ Registered ProgressionAspectService");
        }

        var radixLocationType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.RadixLocationService");
        if (radixLocationType != null)
        {
            builder.Services.AddScoped(radixLocationType);
            Console.WriteLine($"  ✓ Registered RadixLocationService");
        }

        var transitServiceType = horoscopeAssembly.GetType("MCA_HOROSCOPE_CS.Services.TransitService");
        if (transitServiceType != null)
        {
            builder.Services.AddScoped(transitServiceType);
            Console.WriteLine($"  ✓ Registered TransitService");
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
builder.Services.AddScoped<MCA_Shared.Services.LcmService>();
builder.Services.AddScoped<MCA_Shared.Services.PageAccessService>();

// Register UserRadixDataService from the dynamically loaded assembly
var userRadixDataServiceType = horoscopeAssembly?.GetType("MCA_HOROSCOPE_CS.Services.UserRadixDataService");
if (userRadixDataServiceType != null)
{
    builder.Services.AddScoped((Type)userRadixDataServiceType, sp =>
    {
        var config = sp.GetRequiredService<IConfiguration>();
        var logger = sp.GetRequiredService<ILogger<Program>>();
        var connectionString = MCA_Shared.HELPERS.ConnectionHelper.GetHoroscopeConnectionString(config, logger);
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Connection string for MCA_HOROSCOPE_CS is null or empty!");
        }
        return Activator.CreateInstance((Type)userRadixDataServiceType, new object[] { connectionString })!;
    });
    Console.WriteLine($"  ✓ Registered UserRadixDataService");
}

// RadixService and ProgressionService are registered dynamically when MCA_HOROSCOPE_CS.dll is loaded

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

// Enable request body buffering to allow multiple reads of the request stream
// This prevents "The client reset the request stream" errors with HTTP/2 and [FromBody] parameters
app.Use(async (context, next) =>
{
    context.Request.EnableBuffering();
    await next();
});

app.UseSession(); // Moet voor de taal-handler staan

// Taal-handler Middleware (Centraal geregeld)
app.Use(async (context, next) =>
{
    if (context.Request.Query.ContainsKey("setlang"))
    {
        string? languageNumber = context.Request.Query["setlang"];
        if (int.TryParse(languageNumber, out int lngId) && lngId > 0)
        {
            context.Session.SetInt32("LanguageNumber", lngId);

            context.Response.Cookies.Append("MCA_Language", lngId.ToString(), new CookieOptions
            {
                Expires     = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly    = false,
                IsEssential = true,
                SameSite    = SameSiteMode.Lax
            });
            context.Response.Cookies.Delete("SelectedLanguage");
        }
        context.Response.Redirect(context.Request.Path);
        return;
    }
    await next();
});

app.UseAuthentication();
app.UseAuthorization();


app.MapRazorPages();
app.MapControllers(); // Add this line

// DEBUG ENDPOINT: Show all registered Razor Pages
app.MapGet("/debug/routes", (Microsoft.AspNetCore.Mvc.Infrastructure.IActionDescriptorCollectionProvider provider) =>
{
    var routes = provider.ActionDescriptors.Items
        .Where(x => x.AttributeRouteInfo != null)
        .Select(x => new
        {
            Template = x.AttributeRouteInfo?.Template,
            Name = x.AttributeRouteInfo?.Name,
            DisplayName = x.DisplayName
        })
        .OrderBy(x => x.Template)
        .ToList();

    var html = "<html><head><title>Registered Routes</title></head><body>";
    html += "<h1>Registered Razor Pages Routes</h1>";
    html += "<table border='1' cellpadding='5'>";
    html += "<tr><th>Route Template</th><th>Display Name</th></tr>";

    foreach (var route in routes)
    {
        html += $"<tr><td>{route.Template}</td><td>{route.DisplayName}</td></tr>";
    }

    html += "</table></body></html>";

    return Results.Content(html, "text/html");
});

// Default route: Ga direct naar de Homepage in het content gedeelte
app.MapGet("/", context =>
{
    context.Response.Redirect("/Index");
    return Task.CompletedTask;
});

app.MapGet("/api/lcm/help", async (HttpContext ctx, MCA_Shared.Services.LcmService lcm, int prj = 1, int frm = 0, int lab = 0, int? lng = null) =>
{
    var resolvedLng = MCA_Shared.Services.LcmService.ResolveLanguageId(ctx, lng);
    var (title, html) = await lcm.GetHelpTextAsync(prj, frm, resolvedLng, lab);
    return Results.Json(new { title, html });
});

app.Run();
