namespace MCA_Shared.Services.Progression
{
    public class ProgressionService : IProgressionService
    {
        public double CalculateProgress(double current, double total)
        {
            if (total <= 0) return 0;
            return (current / total) * 100;
        }

        public string GetStatusMessage(string language, string stage)
        {
            // Hier kun je later logica toevoegen die teksten uit de DB haalt
            // op basis van de 'SelectedLanguage' in de sessie.
            return $"Status: {stage} (Lang: {language})";
        }
    }
}