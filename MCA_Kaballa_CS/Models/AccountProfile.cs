// ===============================
// Date/Time: 2025-12-05 12:15:00 GMT
// File: AccountProfile.cs
// Location: W:\WEB\WWWROOT\MCA_Kaballa_CS\Models\AccountProfile.cs
// Summary: Account profile model matching KAB.tbl_KAB_KBP_KabbalaProfile table structure
// ===============================

namespace MCA_Kaballa_CS.Models
{
    public class AccountProfile
    {
        public int KBP_ID { get; set; }
        public string KBP_Email { get; set; } = string.Empty;
        public string KBP_UserName { get; set; } = string.Empty;
        public string KBP_FirstName { get; set; } = string.Empty;
        public string KBP_MiddleName { get; set; } = string.Empty;
        public string KBP_LastName { get; set; } = string.Empty;
        public string KBP_Password { get; set; } = string.Empty;
        public int KBP_SecurityLevel { get; set; }
        public bool KBP_IsActive { get; set; }
        public int? KBP_COU_ID { get; set; }
        public int? KBP_PRO_ID { get; set; }
        public int? KBP_LNG_ID { get; set; }
        public int? KBP_GEN_ID { get; set; }
        public DateTime KBP_CreatedOn { get; set; }
        public DateTime? KBP_LastLogin { get; set; }
        public string? KBP_PhoneNumber { get; set; } = string.Empty;
        public string? KBP_Notes { get; set; } = string.Empty;
        public string? KBP_Description { get; set; } = string.Empty;

        // ⭐ FIELDS FROM DATABASE TABLE
        public DateTime? KBP_Birthday { get; set; }
        public string? KBP_TimeOfBirth { get; set; } = string.Empty;  // varchar(8) in DB
        public string? KBP_BirthCity { get; set; } = string.Empty;     // Note: Capital C to match DB
        public string? KBP_LastSearchString { get; set; } = string.Empty;
        public DateTime? KBP_DateLastSearch { get; set; }
        public int? KBP_MaxSearchItems { get; set; }
        public int? KBP_EmailCheckForAccess { get; set; }

        public string? Message { get; set; } = string.Empty;

        public string FullName =>
            string.Join(" ", new[] { KBP_FirstName, KBP_MiddleName, KBP_LastName }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    public class AccountProfileList
    {
        public int KBP_ID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public int? MaxSearchItems { get; set; }
        public int SecurityLevel { get; set; }
        public int KBP_EmailCheckForAccess { get; set; }
    }
}