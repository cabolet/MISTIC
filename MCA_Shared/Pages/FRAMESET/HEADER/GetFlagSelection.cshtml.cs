/*
    Date/Time: 28 January 2026
    File: GetFlagSelection.cshtml.cs
    Location: MCA_Shared/Pages/FRAMESET/HEADER/GetFlagSelection.cshtml.cs
    Purpose: Loads the available languages from SHA.prc_SHA_GET_SHARED_ITEMS / LNG_LIST_SMALL
             to populate the flag/language selector in the header.
*/

using MCA_Shared.HELPERS;
using MCA_Shared.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace MCA_Shared.Pages.FRAMESET.HEADER
{
    public class GetFlagSelectionModel : PageModel
    {
        private readonly DatabaseHelper _db;

        public List<LanguageItem> Languages { get; set; } = [];

        public GetFlagSelectionModel(DatabaseHelper db)
        {
            _db = db;
        }

        public async Task OnGetAsync()
        {
            await using var conn = await _db.GetSharedConnectionAsync();
            await using var cmd  = new SqlCommand("SHA.prc_SHA_GET_SHARED_ITEMS", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "LNG_LIST_SMALL");
            cmd.Parameters.AddWithValue("@LNG",     2);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                Languages.Add(new LanguageItem
                {
                    LanguageNumber = reader.GetInt32(reader.GetOrdinal("LanguageNumber")),
                    LanguageName   = reader.GetString(reader.GetOrdinal("LanguageName")),
                    FlagImage      = reader.GetString(reader.GetOrdinal("FlagImage"))
                });
            }
        }
    }
}
