using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace MCA_Shared.Helpers
{
    public static class LanguageMiddlewareExtensions
    {
        public static IApplicationBuilder UseMCALanguageSelector(this IApplicationBuilder app)
        {
            return app.Use(async (context, next) =>
            {
                // Ensure LanguageNumber is always set in session.
                // Priority: session (already set) → MCA_Language cookie → default 1
                if (!context.Session.GetInt32("LanguageNumber").HasValue)
                {
                    int lngNumber = 1;

                    if (context.Request.Cookies.TryGetValue("MCA_Language", out var cookieVal)
                        && int.TryParse(cookieVal, out var cookieNum)
                        && cookieNum > 0)
                    {
                        lngNumber = cookieNum;
                    }

                    context.Session.SetInt32("LanguageNumber", lngNumber);

                    // Write cookie when it was missing or invalid
                    if (!context.Request.Cookies.ContainsKey("MCA_Language"))
                    {
                        context.Response.Cookies.Append("MCA_Language", lngNumber.ToString(), new CookieOptions
                        {
                            Expires  = DateTimeOffset.UtcNow.AddYears(1),
                            IsEssential = true,
                            SameSite = SameSiteMode.Lax
                        });
                    }
                }

                await next();
            });
        }
    }
}