namespace MCA_Shared.Services.Progression
{
    public interface IProgressionService
    {
        // Voorbeeld functie: berekent een percentage of status
        double CalculateProgress(double current, double total);
        string GetStatusMessage(string language, string stage);
    }
}