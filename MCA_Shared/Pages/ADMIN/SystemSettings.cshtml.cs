// ===============================
// Date/Time: 2025-11-19 23:25 (CET)
// File: SystemSettings.cshtml.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Pages\Admin\SystemSettings.cshtml.cs
// ===============================

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Kaballa_CS.Pages.Admin
{
	public class SystemSettingsModel : PageModel
	{
		private readonly IConfiguration _configuration;
		private readonly ILogger<SystemSettingsModel> _logger;

		public SystemSettingsModel(IConfiguration configuration, ILogger<SystemSettingsModel> logger)
		{
			_configuration = configuration;
			_logger = logger;
		}

		[BindProperty]
		public int MaxUsers { get; set; }

		[BindProperty]
		public bool EnableLogging { get; set; }

		[BindProperty]
		public string SystemEmail { get; set; } = string.Empty;

		public void OnGet()
		{
			// Load settings from appsettings.json or defaults
			MaxUsers = int.TryParse(_configuration["KaballaSettings:MaxUsers"], out var max) ? max : 100;
			EnableLogging = bool.TryParse(_configuration["KaballaSettings:EnableLogging"], out var log) ? log : true;
			SystemEmail = _configuration["KaballaSettings:SystemEmail"] ?? "admin@kaballa.local";
		}

		public IActionResult OnPost()
		{
			if (!ModelState.IsValid)
			{
				return Page();
			}

			// For now, just log the changes. In production, persist to DB or config file.
			_logger.LogInformation("System settings updated: MaxUsers={MaxUsers}, EnableLogging={EnableLogging}, SystemEmail={SystemEmail}",
				MaxUsers, EnableLogging, SystemEmail);

			TempData["Message"] = "Settings updated successfully.";
			return RedirectToPage();
		}
	}
}