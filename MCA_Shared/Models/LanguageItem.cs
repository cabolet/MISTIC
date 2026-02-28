/*
    Date/Time: 28 January 2026
    File: LanguageItem.cs
    Location: MCA_Shared/Models/LanguageItem.cs
    Purpose: Represents a single language entry returned by prc_SHA_GET_SHARED_ITEMS / LNG_LIST_SMALL.
*/

namespace MCA_Shared.Models
{
    public class LanguageItem
    {
        public int    LanguageNumber { get; set; }
        public string LanguageName   { get; set; } = string.Empty;
        public string FlagImage      { get; set; } = string.Empty;
    }
}
