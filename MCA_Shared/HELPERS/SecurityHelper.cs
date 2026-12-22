/*
    Date/Time: 29 November 2025, 23:10 CET
    File: SecurityHelper.cs
    Location: /HELPERS
    Purpose: Identity-based security checks. Provides IsAdmin and GetSecurityLevel wrappers for PageModels.
*/

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MCA_Shared.HELPERS
{
    public static class SecurityHelper
    {
        /// <summary>
        /// Returns a numeric security level based on ASP.NET Core identity.
        /// 0 = not logged in
        /// 1 = normal authenticated user
        /// 99 = admin user
        /// </summary>
        public static int GetSecurityLevel(PageModel page)
        {
            if (page.User?.Identity?.IsAuthenticated != true)
                return 0; // not logged in

            if (page.User.IsInRole("Admin"))
                return 99; // admin

            return 1; // normal user
        }

        /// <summary>
        /// Convenience wrapper to check if current user is admin.
        /// </summary>
        public static bool IsAdmin(PageModel page)
        {
            return page.User?.Identity?.IsAuthenticated == true &&
                   page.User.IsInRole("Admin");
        }

        /// <summary>
        /// Checks if the current user is allowed to access/modify a radix record (Admin or case-insensitive owner match).
        /// </summary>
        public static bool CanAccessRadix(System.Security.Claims.ClaimsPrincipal? user, string? ownerUser)
        {
            if (user?.Identity?.IsAuthenticated != true) return false;
            if (user.IsInRole("Admin")) return true;
            var currentUser = user.Identity?.Name;
            return !string.IsNullOrWhiteSpace(currentUser)
                && string.Equals(currentUser.Trim(), (ownerUser ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}

