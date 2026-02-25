using Microsoft.Extensions.DependencyInjection;

namespace MCA_Shared.HELPERS
{
    public static class ProjectLinker
    {
        public static void AddMCAProjectLogic(this IServiceCollection services)
        {
            services.AddRazorPages()
                .AddRazorRuntimeCompilation(options =>
                {
                    // Hier vertellen we de engine waar de fysieke bestanden staan
                    // Dit zorgt ervoor dat Shared de pagina's van andere projecten 'ziet'
                });

            // Registreer hier alle services die overal nodig zijn
            // Zoals je DatabaseHelper, ProgressionService, etc.
        }
    }
}