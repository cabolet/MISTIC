/*
    Date/Time: 04 December 2025, 18:34 CET
    File: v2_045_XXX_Kaballa_Calc.cshtml.cs
    Location: /Pages/FRAMESET/CONTENT
    Purpose: PageModel for Kaballa Calculation UI.
             - Supports KabType 1, 2, 3.
             - InputText can be typed or selected from ExistingCalculations.
             - Unified OnPostAsync handles Calculate and Delete.
             - Combo box change auto-calculates via hidden fld_Button_Insert.
             - Refreshes combobox list from DB (AccountID or SessionID) after each submit.
             - Tarot logic sets ViewData and toggles LEFT_NAV when KabType = 2.
             - Clicking an image passes ItemTranslationTotal + SelectedCalcId to PageModel for LN_Kaballa.
*/
using MCA_Shared.HELPERS;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Kaballa_CS.Pages.FRAMESET.CONTENT
{
    public class v2_045_XXX_Kaballa_CalcModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<v2_045_XXX_Kaballa_CalcModel> _logger;

        public v2_045_XXX_Kaballa_CalcModel(IConfiguration config, ILogger<v2_045_XXX_Kaballa_CalcModel> logger)
        {
            _config = config;
            _logger = logger;
        }

        [BindProperty] public string InputText { get; set; } = string.Empty;
        [BindProperty(SupportsGet = true)] public int KabType { get; set; } = 1;
        [BindProperty(SupportsGet = true)] public int? SelectedCalcId { get; set; }
        [BindProperty(SupportsGet = true)] public int? SelectedTotal { get; set; }

        public List<ExistingCalcItem> ExistingCalculations { get; set; } = new();
        public List<KaballaResult> Results { get; set; } = new();
        public string LastSql { get; set; } = string.Empty;
        public int LanguageId { get; set; } = 1;
        public object UserSecurityLevel { get; private set; } = 0;
        public int AccountID { get; private set; } = 0;

        public class ExistingCalcItem
        {
            public int Id { get; set; }
            public string Text { get; set; } = string.Empty;
        }

        public class KaballaResult
        {
            public int UserSecurityLevel { get; set; } = 0;
            public string ItemPiece { get; set; } = string.Empty;
            public string ItemTranslationSUM_01 { get; set; } = string.Empty;
            public string ItemTranslationSUM_02 { get; set; } = string.Empty;
            public string ItemTranslationSUM_03 { get; set; } = string.Empty;
            public string ItemTranslationTotal { get; set; } = string.Empty;
            public string ItemTranslationTotalSUM { get; set; } = string.Empty;
            public string ResultName { get; set; } = string.Empty;
            public string ResultPicture { get; set; } = string.Empty;
            public string ResultDescription { get; set; } = string.Empty;
        }

        public async Task OnGetAsync(string selectedTotal, int? kabType, int? selectedCalcId)
        {
            ViewData["LeftNavPath"] = "~/Pages/FRAMESET/LEFT_NAV/LN_Kaballa.cshtml";

            // Haal gegevens uit claims
            int? accountId = GetAccountIdFromClaims();
            UserSecurityLevel = GetSecurityLevelFromClaims();
            string sessionId = HttpContext.Session.Id;

            // 1. Haal de geschiedenis op
            await ExecuteSearchListAsync(accountId, sessionId, 25);

            // 2. AUTO-LOAD: Als er geen ID is, pak de eerste uit de lijst
            if (!selectedCalcId.HasValue && ExistingCalculations.Any())
            {
                SelectedCalcId = ExistingCalculations.First().Id;
            }
            else if (selectedCalcId.HasValue)
            {
                SelectedCalcId = selectedCalcId.Value;
            }

            if (kabType.HasValue) KabType = kabType.Value;

            // 3. Voer berekening uit als we een geselecteerd item hebben
            if (SelectedCalcId.HasValue)
            {
                var selected = ExistingCalculations.FirstOrDefault(c => c.Id == SelectedCalcId.Value);
                if (selected != null)
                {
                    InputText = selected.Text;
                    await LoadResultsAsync(accountId, sessionId, InputText);

                    // 4. Bepaal wat de Left Nav moet tonen
                    if (!string.IsNullOrEmpty(selectedTotal))
                    {
                        // Specifieke klik op een image in de tabel
                        var targetRow = Results.FirstOrDefault(r =>
                            r.ItemTranslationTotal == selectedTotal ||
                            r.ItemTranslationTotalSUM == selectedTotal);

                        if (targetRow != null) FillNavData(targetRow, selectedTotal);
                    }
                    else if (Results.Any())
                    {
                        // Standaard weergave: toon het eindtotaal (laatste rij)
                        var lastResult = Results.Last();
                        FillNavData(lastResult, lastResult.ItemTranslationTotalSUM);
                    }
                }
            }
        }
        public async Task<IActionResult> OnPostAsync()
        {
            ViewData["LeftNavPath"] = "~/Pages/FRAMESET/LEFT_NAV/LN_Kaballa.cshtml";

            string connStr = ConnectionHelper.GetConnectionString(_config, "KABALLA");
            int? accountId = GetAccountIdFromClaims();
            string sessionId = HttpContext.Session.Id;

            bool calculateClicked = !string.IsNullOrEmpty(Request.Form["fld_Button_Insert"]);
            bool deleteClicked = !string.IsNullOrEmpty(Request.Form["fld_Button_Delete"]);

            await ExecuteSearchListAsync(accountId, sessionId, 25);

            if (calculateClicked)
            {
                if (string.IsNullOrEmpty(InputText))
                {
                    ModelState.AddModelError("InputText", "Voer a.u.b. een tekst in.");
                    return Page();
                }

                await LoadResultsAsync(accountId, sessionId, InputText);
                await ExecuteSearchListAsync(accountId, sessionId, 25);

                var selected = ExistingCalculations.FirstOrDefault(c => c.Text == InputText);
                if (selected != null) SelectedCalcId = selected.Id;

                var lastResult = Results.LastOrDefault();
                if (lastResult != null)
                {
                    FillNavData(lastResult, lastResult.ItemTranslationTotalSUM);
                }
                return Page();
            }
            else if (deleteClicked)
            {
                if (SelectedCalcId.HasValue && SelectedCalcId > 0)
                {
                    string safeInput = (InputText ?? string.Empty).Replace("'", "''");
                    string sql = $"EXEC KAB.prc_KAB_KAS_KaballaSearch @iMethod = 'SEARCH_DELETE', @iAccountID = {(accountId ?? 0)}, @iSessionID = '{sessionId}', @iSearchText = N'{safeInput}'";

                    using (var conn = new SqlConnection(connStr))
                    {
                        using var cmd = new SqlCommand(sql, conn);
                        await conn.OpenAsync();
                        await cmd.ExecuteNonQueryAsync();
                    }

                    InputText = string.Empty;
                    SelectedCalcId = null;
                    Results.Clear();
                    await ExecuteSearchListAsync(accountId, sessionId, 25);
                }
            }

            return Page();
        }

        private void FillNavData(KaballaResult row, string number)
        {
            // Since MCA_Shared is now the main Web app, images are served directly from /IMAGE/
            string fullPath = $"/{row.ResultPicture.TrimStart('/')}";

            ViewData["NavTitle"] = row.ResultName;
            ViewData["NavNumber"] = number;
            ViewData["NavDescription"] = row.ResultDescription;
            ViewData["NavImage"] = fullPath;

            if (KabType == 2)
            {
                ViewData["TarotSignName"] = row.ResultName;
                ViewData["TarotSignImage"] = fullPath;
                ViewData["TarotSignDescription"] = row.ResultDescription;
                ViewData["TarotSignNumber"] = number;
            }
            else
            {
                ViewData["KaballaPlanetName"] = row.ResultName;
                ViewData["KaballaPlanetImage"] = fullPath;
                ViewData["KaballaPlanetDescription"] = row.ResultDescription;
                ViewData["KaballaPlanetNumber"] = number;
            }
        }

        private async Task LoadResultsAsync(int? accountId, string sessionId, string inputText)
        {
            if (string.IsNullOrEmpty(inputText)) return;
            string imagePath = (KabType == 2) ? "/IMAGE/TAROT" : "/IMAGE/ASTRO/PLANETS";
            string safeInput = inputText.Replace("'", "''");
            string sql = $"EXEC KAB.prc_KAB_KCA_KaballaCalculation @iMethod = 'KABALLA_TABLE', @iKabType = {KabType}, @iAccountID = {(accountId ?? 0)}, @iSessionID = '{sessionId}', @iText = N'{safeInput}', @iImagePath = '{imagePath}', @iLNG = {LanguageId}";

            LastSql = sql;
            using var conn = new SqlConnection(ConnectionHelper.GetConnectionString(_config, "KABALLA"));
            using var cmd = new SqlCommand(sql, conn);
            await conn.OpenAsync();
            Results.Clear();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                Results.Add(new KaballaResult
                {
                    ItemPiece = reader["ItemPiece"]?.ToString() ?? "",
                    ItemTranslationSUM_01 = reader["ItemTranslationSUM_01"]?.ToString() ?? "",
                    ItemTranslationSUM_02 = reader["ItemTranslationSUM_02"]?.ToString() ?? "",
                    ItemTranslationSUM_03 = reader["ItemTranslationSUM_03"]?.ToString() ?? "",
                    ItemTranslationTotal = reader["ItemTranslationTotal"]?.ToString() ?? "",
                    ItemTranslationTotalSUM = reader["ItemTranslationTotalSUM"]?.ToString() ?? "",
                    ResultName = reader["ResultName"]?.ToString() ?? "",
                    ResultPicture = reader["ResultPicture"]?.ToString() ?? "",
                    ResultDescription = reader["ResultDescription"]?.ToString() ?? ""
                });
            }
        }

        private async Task ExecuteSearchListAsync(int? accountId, string sessionId, int maxListItems)
        {
            ExistingCalculations.Clear();
            string connStr = ConnectionHelper.GetConnectionString(_config, "KABALLA");
            string sql = $"EXEC KAB.prc_KAB_KAS_KaballaSearch @iMethod = 'SEARCH_LIST', @iAccountID = {(accountId ?? 0)}, @iSessionID = '{sessionId}', @iMaxListItems = {maxListItems}";
            using var conn = new SqlConnection(connStr);
            using var cmd = new SqlCommand(sql, conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                ExistingCalculations.Add(new ExistingCalcItem
                {
                    Id = reader["ID"] != DBNull.Value ? Convert.ToInt32(reader["ID"]) : 0,
                    Text = reader["DATA"]?.ToString() ?? ""
                });
            }
        }

        private int? GetAccountIdFromClaims()
        {
            // Let op: in Logon gebruikten we "EmailAccount" of "Name"
            // Als de SP het ID teruggeeft als 'EmailAccount', pas dit dan hier aan:
            var claim = User.Claims.FirstOrDefault(c => c.Type == "EmailAccount" || c.Type == "AccountID");
            return (claim != null && int.TryParse(claim.Value, out var id)) ? id : null;
        }
        private int GetSecurityLevelFromClaims()
        {
            var claim = User.Claims.FirstOrDefault(c => c.Type == "SecurityLevel");
            return (claim != null && int.TryParse(claim.Value, out var level)) ? level : 0;
        }
    }
}