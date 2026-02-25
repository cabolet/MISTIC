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
                if (context.Request.Query["handler"] == "ChangeLanguage")
                {
                    string? culture = context.Request.Query["culture"];
                    if (!string.IsNullOrEmpty(culture))
                    {
                        context.Session.SetString("SelectedLanguage", culture.ToLower());
                    }

                    // Redirect naar de schone URL zonder parameters
                    context.Response.Redirect(context.Request.Path);
                    return;
                }
                await next();
            });
        }
    }
}