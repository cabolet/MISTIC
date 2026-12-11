using MCA_Shared.HELPERS;
using MCA_Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace MCA_Shared.ViewComponents
{
    public class FlagSelectorViewComponent : ViewComponent
    {
        private readonly DatabaseHelper _db;

        public FlagSelectorViewComponent(DatabaseHelper db)
        {
            _db = db;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var languages = new List<LanguageItem>();

            int lngId = int.TryParse(HttpContext.Request.Cookies["MCA_Language"], out var c) && c > 0 ? c : 1;

            await using var conn = await _db.GetSharedConnectionAsync();
            await using var cmd  = new SqlCommand("SHA.prc_SHA_GET_SHARED_ITEMS", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@iMethod", "LNG_LIST_SMALL");
            cmd.Parameters.AddWithValue("@LNG",     lngId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                languages.Add(new LanguageItem
                {
                    LanguageNumber = reader.GetInt32(reader.GetOrdinal("LanguageNumber")),
                    LanguageName   = reader.GetString(reader.GetOrdinal("LanguageName")),
                    FlagImage      = reader.GetString(reader.GetOrdinal("FlagImage"))
                });
            }

            return View(languages);
        }
    }
}
