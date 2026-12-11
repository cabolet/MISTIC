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
                // Single source of truth: MCA_Language cookie -> sync Session["LanguageNumber"]
                int lngNumber = 1;
                if (context.Request.Cookies.TryGetValue("MCA_Language", out var cookieVal)
                    && int.TryParse(cookieVal, out var cookieNum)
                    && cookieNum > 0)
                {
                    lngNumber = cookieNum;
                }
                else
                {
                    context.Response.Cookies.Append("MCA_Language", lngNumber.ToString(), new CookieOptions
                    {
                        Expires     = DateTimeOffset.UtcNow.AddYears(1),
                        IsEssential = true,
                        SameSite    = SameSiteMode.Lax
                    });
                }

                if (context.Session.GetInt32("LanguageNumber") != lngNumber)
                {
                    context.Session.SetInt32("LanguageNumber", lngNumber);
                }

                await next();
            });
        }
    }
}