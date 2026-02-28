# LCM Label Architecture - Migration Guide

**Created:** 2025-01-07  
**Project:** MISTIC - MCA Horoscope Application  
**Purpose:** Guide for migrating hardcoded labels to LCM (Language Content Management) database

---

## 📋 TABLE OF CONTENTS

1. [Overview](#overview)
2. [Current Architecture](#current-architecture)
3. [Label Flow Principles](#label-flow-principles)
4. [Code Examples](#code-examples)
5. [LCM Migration Steps](#lcm-migration-steps)
6. [Label Naming Conventions](#label-naming-conventions)
7. [Critical Rules](#critical-rules)

---

## 🎯 OVERVIEW

### What is LCM?

**LCM (Language Content Management)** is a centralized system for managing all UI text (labels, messages, buttons) in multiple languages. Instead of hardcoding text in C#, all text comes from a database.

### Why LCM?

✅ **Multi-language support** - Easy to add new languages  
✅ **Centralized management** - All text in one place  
✅ **Runtime changes** - Update text without code deployment  
✅ **Consistency** - Same label keys across all pages  
✅ **Translation workflow** - Professional translators can work in database

---

## 🏗️ CURRENT ARCHITECTURE

### File Structure

```
MCA_HOROSCOPE_CS/
├── Pages/
│   └── RADIX/
│       ├── Calculate.cshtml           ← HTML with label references
│       └── Calculate.cshtml.cs        ← Labels dictionary (hardcoded for now)
├── Models/
│   └── UserRadixData.cs               ← Data models
└── Services/
    └── UserRadixDataService.cs        ← Database access
```

### Current Label Storage

**Location:** `Calculate.cshtml.cs`  
**Method:** `InitializeLabels(int languageId)`

```csharp
private Dictionary<string, string> Labels { get; set; } = new();

private void InitializeLabels(int languageId)
{
    // TODO: Later replace with LCM database call:
    // Labels = await _lcmService.GetLabelsForPage("Calculate", languageId);

    if (languageId == 2) // Dutch
    {
        Labels["lab_URD_Name"] = "Voornaam";
        Labels["msg_RadixLoaded"] = "Radix geladen: {0}";
        Labels["btn_Save"] = "💾 Opslaan";
        // ... etc
    }
}
```

---

## 🔄 LABEL FLOW PRINCIPLES

### ⚠️ CRITICAL RULE: DATA FIRST, LABELS SECOND

**ALWAYS follow this order:**

```
┌─────────────────────────────────────────────────────┐
│ STEP 1: Load ALL data from MCA_HOROSCOPE_CS        │
│         (URD_Name, URD_MiddleName, URD_LastName)    │
└─────────────────────────────────────────────────────┘
                        ↓
┌─────────────────────────────────────────────────────┐
│ STEP 2: Load label templates from LCM              │
│         Labels["msg_RadixLoaded"] = "Radix: {0}"    │
└─────────────────────────────────────────────────────┘
                        ↓
┌─────────────────────────────────────────────────────┐
│ STEP 3: C# fills placeholders                      │
│         string.Format("Radix: {0}", "Maurice")      │
└─────────────────────────────────────────────────────┘
                        ↓
┌─────────────────────────────────────────────────────┐
│ STEP 4: Send to client (HTML or AJAX JSON)         │
│         "Radix geladen: Maurice Privé Prive"        │
└─────────────────────────────────────────────────────┘
```

### Why This Order?

1. **Labels can be context-dependent** - May need user data to select correct template
2. **Placeholders need data** - Can't fill `{0}` if data doesn't exist yet
3. **Server is boss** - Client (JavaScript) is dumb, just displays what server sends

---

## 💻 CODE EXAMPLES

### Example 1: Page Load (OnGetAsync)

**File:** `Calculate.cshtml.cs`

```csharp
public async Task OnGetAsync()
{
    var languageId = HttpContext.Session.GetInt32("LanguageNumber") ?? 2;

    // ========================================================================
    // ✅ STEP 1: Load ALL DATA from MCA_HOROSCOPE_CS database FIRST
    // ========================================================================
    var userName = User.Identity?.Name;
    SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);
    var savedData = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);
    
    LoadRadixData(savedData);
    
    // Build placeholders BEFORE InitializeLabels (no labels needed yet!)
    var fullName = BuildDisplayNameWithoutLabels(savedData);  
    // Result: "Maurice Privé Prive"

    // ========================================================================
    // ✅ STEP 2: Initialize labels AFTER data is loaded
    // ========================================================================
    InitializeLabels(languageId);
    // Labels["msg_RadixLoaded"] = "Radix geladen: {0}"

    // ========================================================================
    // ✅ STEP 3: Fill placeholders using C# string.Format
    // ========================================================================
    SuccessMessage = string.Format(Labels["msg_RadixLoaded"], fullName);
    // Result: "Radix geladen: Maurice Privé Prive"

    // Message is now ready for HTML rendering
}
```

### Example 2: AJAX Handler (OnGetLoadRadixAsync)

**File:** `Calculate.cshtml.cs`

```csharp
public async Task<IActionResult> OnGetLoadRadixAsync(int urdId)
{
    // ========================================================================
    // ✅ STEP 1: Load ALL DATA from database FIRST
    // ========================================================================
    var radixData = await _userRadixDataService.GetRadixDataByIdAsync(urdId);
    if (radixData == null) { /* error */ }

    // Build placeholders
    var fullName = BuildDisplayNameWithoutLabels(radixData);

    // ========================================================================
    // ✅ STEP 2: Initialize labels AFTER data is loaded
    // ========================================================================
    var languageId = HttpContext.Session.GetInt32("LanguageNumber") ?? 2;
    InitializeLabels(languageId);

    // ========================================================================
    // ✅ STEP 3: Fill placeholders
    // ========================================================================
    var successMessage = string.Format(Labels["msg_RadixLoaded"], fullName);

    // ========================================================================
    // ✅ STEP 4: Return JSON with COMPLETE message
    // ========================================================================
    return new JsonResult(new
    {
        success = true,
        message = successMessage,  // ← Server-built message with placeholders filled!
        data = new { /* ... all fields ... */ }
    });
}
```

**JavaScript (Calculate.cshtml):**

```javascript
async function loadSelectedRadix() {
    const response = await fetch(`?handler=LoadRadix&urdId=${urdId}`);
    const result = await response.json();
    
    if (result.success) {
        // Fill form fields
        document.getElementById('Name').value = result.data.name;
        // ... etc
        
        // ✅ Show message FROM SERVER (already complete!)
        showMessage('success', result.message);  
        // Displays: "Radix geladen: Maurice Privé Prive"
    }
}
```

### Example 3: HTML Rendering

**File:** `Calculate.cshtml`

```razor
@{
    var labels = ViewData["Labels"] as Dictionary<string, string> ?? new();
}

<!-- Button text from labels -->
<button>@labels.GetValueOrDefault("btn_Save", "💾 Opslaan")</button>

<!-- Section header from labels -->
<th>@labels.GetValueOrDefault("hdr_PersonalData", "PERSOONLIJKE GEGEVENS")</th>

<!-- Field label from labels -->
<label>@labels.GetValueOrDefault("lab_URD_Name", "Voornaam")</label>

<!-- Server-built message with placeholders filled -->
@if (!string.IsNullOrEmpty(Model.SuccessMessage))
{
    <div class="alert alert-success">
        @Model.SuccessMessage  <!-- "Radix geladen: Maurice Privé Prive" -->
    </div>
}
```

---

## 🚀 LCM MIGRATION STEPS

### Phase 1: Database Setup

1. **Create LCM Tables:**

```sql
CREATE TABLE LCM_Labels (
    LBL_ID INT IDENTITY(1,1) PRIMARY KEY,
    LBL_Key VARCHAR(100) NOT NULL,        -- "msg_RadixLoaded"
    LNG_ID INT NOT NULL,                  -- 2 = Dutch, 1 = English
    LBL_Text NVARCHAR(500) NOT NULL,      -- "Radix geladen: {0}"
    LBL_Page VARCHAR(50) NOT NULL,        -- "Calculate"
    LBL_Category VARCHAR(50) NULL,        -- "Messages", "Buttons", etc.
    LBL_Description NVARCHAR(MAX) NULL,   -- For translators
    LBL_Created DATETIME DEFAULT GETDATE(),
    LBL_Modified DATETIME DEFAULT GETDATE(),
    CONSTRAINT UQ_LCM_Label UNIQUE (LBL_Key, LNG_ID, LBL_Page)
);

CREATE INDEX IX_LCM_Labels_Page_Lang ON LCM_Labels (LBL_Page, LNG_ID);
```

2. **Seed Data from Current Labels:**

```sql
-- Example inserts from Calculate.cshtml.cs InitializeLabels()
INSERT INTO LCM_Labels (LBL_Key, LNG_ID, LBL_Text, LBL_Page, LBL_Category)
VALUES 
    ('lab_URD_Name', 2, 'Voornaam', 'Calculate', 'FieldLabels'),
    ('msg_RadixLoaded', 2, 'Radix geladen: {0}', 'Calculate', 'Messages'),
    ('btn_Save', 2, '💾 Opslaan', 'Calculate', 'Buttons'),
    ('val_NameRequired', 2, 'Vul minimaal voornaam OF achternaam in.', 'Calculate', 'Validation');
```

### Phase 2: Create LCM Service

**File:** `Services/LCMService.cs`

```csharp
public class LCMService
{
    private readonly string _connectionString;
    private readonly ILogger<LCMService> _logger;

    public LCMService(IConfiguration configuration, ILogger<LCMService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection");
        _logger = logger;
    }

    /// <summary>
    /// Get all labels for a specific page and language
    /// </summary>
    public async Task<Dictionary<string, string>> GetLabelsForPageAsync(
        string pageName, 
        int languageId)
    {
        var labels = new Dictionary<string, string>();

        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync();

            var sql = @"
                SELECT LBL_Key, LBL_Text 
                FROM LCM_Labels 
                WHERE LBL_Page = @PageName 
                  AND LNG_ID = @LanguageId";

            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@PageName", pageName);
                command.Parameters.AddWithValue("@LanguageId", languageId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var key = reader.GetString(0);
                        var text = reader.GetString(1);
                        labels[key] = text;
                    }
                }
            }
        }

        _logger.LogInformation("Loaded {Count} labels for page {Page} (Language: {Lang})", 
            labels.Count, pageName, languageId);

        return labels;
    }

    /// <summary>
    /// Get a single label with fallback
    /// </summary>
    public async Task<string> GetLabelAsync(
        string key, 
        string pageName, 
        int languageId, 
        string fallback = "")
    {
        var labels = await GetLabelsForPageAsync(pageName, languageId);
        return labels.ContainsKey(key) ? labels[key] : fallback;
    }
}
```

### Phase 3: Update Page Model

**File:** `Calculate.cshtml.cs`

**BEFORE (Hardcoded):**
```csharp
private void InitializeLabels(int languageId)
{
    if (languageId == 2) // Dutch
    {
        Labels["lab_URD_Name"] = "Voornaam";
        Labels["msg_RadixLoaded"] = "Radix geladen: {0}";
        // ... 50+ more lines
    }
}
```

**AFTER (LCM Database):**
```csharp
private readonly LCMService _lcmService;

public CalculateModel(
    RadixService radixService,
    UserRadixDataService userRadixDataService,
    LCMService lcmService,  // ← Inject LCM service
    ILogger<CalculateModel> logger)
{
    _radixService = radixService;
    _userRadixDataService = userRadixDataService;
    _lcmService = lcmService;
    _logger = logger;
}

private async Task InitializeLabelsAsync(int languageId)
{
    // ✅ ONE LINE! All labels from database
    Labels = await _lcmService.GetLabelsForPageAsync("Calculate", languageId);
}
```

**Update OnGetAsync:**
```csharp
public async Task OnGetAsync()
{
    var languageId = HttpContext.Session.GetInt32("LanguageNumber") ?? 2;

    // STEP 1: Load data...
    // ...

    // STEP 2: Initialize labels (NOW ASYNC!)
    await InitializeLabelsAsync(languageId);  // ← Changed!

    // STEP 3: Build messages...
    // ...
}
```

### Phase 4: Register Service

**File:** `Program.cs`

```csharp
// Register LCM Service
builder.Services.AddScoped<LCMService>();
```

---

## 🏷️ LABEL NAMING CONVENTIONS

### Prefix System

| Prefix | Purpose | Example | Template |
|--------|---------|---------|----------|
| `lab_` | Database field labels | `lab_URD_Name` | "Voornaam" |
| `hdr_` | Section headers | `hdr_PersonalData` | "PERSOONLIJKE GEGEVENS" |
| `lbl_` | General labels | `lbl_Unknown` | "Onbekend" |
| `msg_` | Messages | `msg_RadixLoaded` | "Radix geladen: {0}" |
| `val_` | Validation messages | `val_NameRequired` | "Vul naam in" |
| `err_` | Error messages | `err_SaveFailed` | "Fout: {0}" |
| `btn_` | Button text | `btn_Save` | "💾 Opslaan" |

### Placeholder Format

Use `{0}`, `{1}`, `{2}`, etc. for placeholders:

```csharp
Labels["msg_RadixSaved"] = "{0}: {1} succesvol opgeslagen!";
// Usage:
string.Format(Labels["msg_RadixSaved"], "000024", "Maurice Privé")
// Result: "000024: Maurice Privé succesvol opgeslagen!"
```

---

## ⚠️ CRITICAL RULES

### ❌ NEVER DO THIS

**DON'T initialize labels BEFORE loading data:**
```csharp
// ❌ WRONG ORDER!
InitializeLabels(languageId);           // Labels first
var savedData = await LoadData();       // Data second
var message = BuildMessage(savedData);  // ← Might fail if labels are context-dependent!
```

**DON'T build messages in JavaScript:**
```javascript
// ❌ WRONG! JavaScript shouldn't know about label templates
var template = window.PageLabels["msg_RadixLoaded"];  // "Radix: {0}"
var message = template.replace("{0}", name);          // JavaScript builds message
showMessage('success', message);
```

**DON'T hardcode text in HTML:**
```razor
<!-- ❌ WRONG! Hardcoded Dutch text -->
<button>💾 Opslaan</button>
<label>Voornaam</label>
```

### ✅ ALWAYS DO THIS

**DO load data first, then labels:**
```csharp
// ✅ CORRECT ORDER!
var savedData = await LoadData();       // Data first
InitializeLabels(languageId);           // Labels second
var message = BuildMessage(savedData);  // ← Now safe!
```

**DO build messages on server:**
```csharp
// ✅ CORRECT! Server builds complete message
var fullName = BuildDisplayNameWithoutLabels(radixData);
var message = string.Format(Labels["msg_RadixLoaded"], fullName);

return new JsonResult(new { 
    success = true, 
    message = message  // ← Complete message sent to JavaScript
});
```

**DO use labels in HTML:**
```razor
<!-- ✅ CORRECT! Labels from dictionary -->
<button>@labels.GetValueOrDefault("btn_Save", "💾 Opslaan")</button>
<label>@labels.GetValueOrDefault("lab_URD_Name", "Voornaam")</label>
```

**DO provide fallbacks:**
```csharp
// ✅ CORRECT! Fallback if label missing
var text = labels.GetValueOrDefault("lab_URD_Name", "Voornaam");
```

---

## 📊 MIGRATION CHECKLIST

### Pre-Migration

- [ ] Document all current hardcoded labels in `InitializeLabels()`
- [ ] Count total labels per page
- [ ] Identify labels with placeholders (`{0}`, `{1}`)
- [ ] List all languages to support (Dutch, English, etc.)

### Database Setup

- [ ] Create `LCM_Labels` table
- [ ] Create indexes for performance
- [ ] Seed Dutch labels from existing code
- [ ] Add English translations
- [ ] Test database queries

### Code Changes

- [ ] Create `LCMService.cs`
- [ ] Register service in `Program.cs`
- [ ] Update `CalculateModel` constructor (inject LCMService)
- [ ] Change `InitializeLabels()` to `InitializeLabelsAsync()` (async)
- [ ] Update all page handlers to use async labels
- [ ] Test all AJAX handlers
- [ ] Verify HTML rendering

### Testing

- [ ] Test page load (OnGetAsync)
- [ ] Test dropdown selection (OnGetLoadRadixAsync)
- [ ] Test save (OnPostSaveRadixDataAsync)
- [ ] Test delete (OnPostDeleteRadixDataAsync)
- [ ] Test all validation messages
- [ ] Test language switching
- [ ] Test fallback values

### Deployment

- [ ] Run database migration scripts
- [ ] Deploy code changes
- [ ] Verify production database has labels
- [ ] Test all pages in production
- [ ] Monitor logs for missing labels

---

## 🔧 TROUBLESHOOTING

### Issue: Label Missing

**Symptom:** Label key not found, fallback shown

**Solution:**
```sql
-- Check if label exists in database
SELECT * FROM LCM_Labels 
WHERE LBL_Key = 'msg_RadixLoaded' AND LNG_ID = 2;

-- If missing, add it:
INSERT INTO LCM_Labels (LBL_Key, LNG_ID, LBL_Text, LBL_Page, LBL_Category)
VALUES ('msg_RadixLoaded', 2, 'Radix geladen: {0}', 'Calculate', 'Messages');
```

### Issue: Wrong Placeholder Count

**Symptom:** Exception: "Index (zero based) must be greater than or equal to zero and less than the size of the argument list."

**Solution:**
```csharp
// Template has 2 placeholders but only 1 argument provided
Labels["msg_RadixSaved"] = "{0}: {1} succesvol opgeslagen!";

// ❌ WRONG: Only 1 argument
string.Format(Labels["msg_RadixSaved"], "Maurice");

// ✅ CORRECT: 2 arguments
string.Format(Labels["msg_RadixSaved"], "000024", "Maurice Privé");
```

### Issue: Message Shows Template Instead of Final Text

**Symptom:** User sees "Radix geladen: {0}" instead of "Radix geladen: Maurice"

**Cause:** JavaScript is showing raw template without filling placeholders

**Solution:** Server must fill placeholders BEFORE sending to JavaScript:
```csharp
// ✅ Server builds complete message
var message = string.Format(Labels["msg_RadixLoaded"], fullName);
return new JsonResult(new { message = message });
```

---

## 📚 REFERENCES

### Related Files

- `MCA_HOROSCOPE_CS/Pages/RADIX/Calculate.cshtml.cs` - Page model with labels
- `MCA_HOROSCOPE_CS/Pages/RADIX/Calculate.cshtml` - HTML using labels
- `MCA_HOROSCOPE_CS/Services/UserRadixDataService.cs` - Data access
- `MCA_HOROSCOPE_CS/Models/UserRadixData.cs` - Data model

### Database Tables

- `MCA_HOROSCOPE_CS.dbo.UserRadixData` - Radix data storage
- `LCM.dbo.LCM_Labels` (future) - Label storage

---

## 📝 NOTES

### Performance Considerations

1. **Caching:** Consider caching labels in memory to avoid database queries on every request
2. **Bulk Loading:** Load all page labels in one query, not one-by-one
3. **CDN:** For static labels, consider serving via CDN

### Future Enhancements

1. **Translation Workflow:** Build admin UI for translators
2. **Version Control:** Track label changes over time
3. **A/B Testing:** Test different label phrasings
4. **Analytics:** Track which labels users interact with most

---

## ✅ CONCLUSION

This architecture ensures:

- **Separation of Concerns:** Data ↔ Labels ↔ Display
- **Server Control:** Server builds all messages with placeholders filled
- **Client Simplicity:** JavaScript only displays what server sends
- **Future-Proof:** Easy to swap hardcoded labels for LCM database

**Remember the golden rule:**

```
DATA FIRST → LABELS SECOND → FILL PLACEHOLDERS → SEND TO CLIENT
```

Follow this pattern EVERYWHERE and LCM migration will be smooth! 🚀

---

**Document Version:** 1.0  
**Last Updated:** 2025-01-07  
**Author:** MISTIC Development Team
