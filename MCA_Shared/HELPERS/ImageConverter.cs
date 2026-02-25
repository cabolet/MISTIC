/// <summary>
/// Utility Service voor het converteren van ruwe binaire afbeeldingsdata (VARBINARY) 
/// naar een Base64-gecodeerde string die direct in een HTML <img> tag gebruikt kan worden.
/// </summary>
public static class ImageConverter
{
    // De klasse is nu statisch gemaakt, wat betekent dat deze direct kan worden aangeroepen
    // zonder eerst een object aan te maken (geen constructor nodig).

    /// <summary>
    /// Converteert de opgehaalde binaire data naar een Base64 Data URI string.
    /// Dit is het 'image object' dat u in een webpagina kunt gebruiken (in de HTML img src).
    /// </summary>
    /// <param name="imageBytes">De binaire data (byte[]) van de afbeelding, opgehaald uit de database.</param>
    /// <param name="mimeType">Het MIME-type van de afbeelding (bijv. image/png, image/jpeg).</param>
    /// <returns>Een Base64 string in het formaat: "data:[mimeType];base64,[data]".</returns>
    public static string ConvertBytesToBase64ImageSrc(byte[] imageBytes, string mimeType)
    {
        if (imageBytes == null || imageBytes.Length == 0)
        {
            // Retourneer een lege string als er geen data is, of u kunt hier een placeholder
            // Base64-string van een 'geen afbeelding' icoon retourneren.
            return string.Empty;
        }

        // 1. Converteer de byte array naar een Base64 string
        string base64String = Convert.ToBase64String(imageBytes);

        // 2. Formatteer als een data-URI voor de HTML <img> tag
        // Dit is het formaat dat webbrowsers begrijpen voor inline afbeeldingen.
        return $"data:{mimeType};base64,{base64String}";
    }

    // U kunt optioneel een functie toevoegen om de Base64 string terug te converteren naar bytes.
    /// <summary>
    /// Converteert een Base64 string terug naar een byte array.
    /// </summary>
    public static byte[] ConvertBase64ToBytes(string base64DataUri)
    {
        if (string.IsNullOrEmpty(base64DataUri))
        {
            return new byte[0];
        }

        // Zoek naar de positie na de komma (waar de Base64 data begint)
        int commaIndex = base64DataUri.IndexOf(',');
        if (commaIndex > 0)
        {
            string base64String = base64DataUri.Substring(commaIndex + 1);
            return Convert.FromBase64String(base64String);
        }

        // Als het geen geldige data-URI is, proberen we het als pure Base64
        return Convert.FromBase64String(base64DataUri);
    }
}

/*
// Voorbeeld in een ASP.NET Core Razor Page of Controller:

// Stap 1: Haal de bytes op (via de connection string die in de constructor is ingesteld)

byte[] planetImageBytes = imageService.GetPlanetSignImageBytes(1);

// Stap 2: Converteer naar een Base64-string die in HTML kan worden gebruikt
// (U moet weten welk type de afbeelding is, in dit geval gaan we uit van PNG)

string imageSource = imageService.ConvertBytesToBase64ImageSrc(planetImageBytes, "image/png");

// Stap 3: Geef de string door aan uw View/Frontend:
//In uw HTML/Razor bestand 
//<img src="@imageSource" alt="Planeet Sign">
*/