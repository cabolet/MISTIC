# 🎯 ACTUAL CONFIGURATION - MCA HOROSCOPE WEB
**Correcte Database Configuratie**

---

## ✅ MACHINE: W11-MIKE-10 (Primaire Werkstation)

### Database Configuratie:

| Database | Server | Instance | Status |
|----------|--------|----------|--------|
| **MCA_Kaballa** | win2022 | SQL19 | ✅ REMOTE |
| **MCA_HOROSCOPE** | W11-Mike-10 | SQL22 | ✅ LOCAL |

### Connection Strings in appsettings.json:

```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_W11-MIKE-10"  : "Server=win2022\\SQL19;Database=MCA_Kaballa;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;",
    "MCA_Horoscope_W11-MIKE-10": "Server=W11-Mike-10\\SQL22;Database=MCA_HOROSCOPE;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

### Architectuur:

```
┌─────────────────────────┐
│   W11-MIKE-10           │
│   (Lokale Machine)      │
│                         │
│  ┌──────────────────┐   │
│  │ MCA_Horoscope_Web│   │
│  │  Application      │   │
│  └────┬────────┬────┘   │
│       │        │         │
│       │        │         │
│       │        └─────────┼──────────┐
│       │                  │          │
│  ┌────▼──────┐          │     ┌────▼──────┐
│  │  SQL22    │          │     │ win2022   │
│  │           │          │     │  SQL19    │
│  │ MCA_      │          │     │           │
│  │ HOROSCOPE │          │     │ MCA_      │
│  │ (LOCAL)   │          │     │ Kaballa   │
│  └───────────┘          │     │ (REMOTE)  │
│                         │     └───────────┘
└─────────────────────────┘
         |                           |
         └───── Linked Server ───────┘
```

---

## 🔗 NETWORK REQUIREMENTS

### Voor Remote Kaballa Database:

1. **Network Connectivity:**
   - W11-MIKE-10 moet win2022 kunnen bereiken
   - Port 1433 moet open zijn
   - DNS of hosts file moet win2022 resolven

2. **Test Connectivity:**
```powershell
# Test ping
ping win2022

# Test SQL port
Test-NetConnection -ComputerName win2022 -Port 1433
```

3. **SQL Authentication:**
   - User: SQLUSER_RW
   - Password: SQLUSER_RW
   - Moet toegang hebben tot MCA_Kaballa database op win2022

---

## 🔐 LINKED SERVERS (Optioneel)

Als je cross-database queries wilt draaien tussen Horoscope en Kaballa:

### Setup Linked Server op W11-MIKE-10\SQL22:

```sql
-- Create linked server to win2022
EXEC sp_addlinkedserver 
    @server = 'KABALLA_SERVER',
    @srvproduct = '',
    @provider = 'SQLNCLI',
    @datasrc = 'win2022\SQL19'

-- Configure login mapping
EXEC sp_addlinkedsrvlogin 
    @rmtsrvname = 'KABALLA_SERVER',
    @useself = 'FALSE',
    @rmtuser = 'SQLUSER_RW',
    @rmtpassword = 'SQLUSER_RW'

-- Test connection
SELECT * FROM [KABALLA_SERVER].[MCA_Kaballa].[INFORMATION_SCHEMA].[TABLES]
```

---

## ⚠️ MACHINE: W11_MIKE_11 (Secundair/Backup)

**Status:** ⚠️ NEEDS CONFIGURATION

Als je deze machine gebruikt, moet je waarschijnlijk aanpassen waar de databases draaien.

**Huidige placeholder configuratie:**
```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_W11_MIKE_11": "Server=W11_MIKE_11\\SQL_2019;Database=MCA_Kaballa;...",
    "MCA_Horoscope_W11_MIKE_11": "Server=W11_MIKE_11\\SQL_2019;Database=MCA_HOROSCOPE;..."
  }
}
```

**Vraag:** Moet W11_MIKE_11 ook verbinden met win2022 voor Kaballa? Of heeft het een lokale kopie?

---

## ✅ VERIFICATIE CHECKLIST

### Test Database Connectivity:

**1. Test Horoscope (Local):**
```sql
-- Connect to: W11-Mike-10\SQL22
USE MCA_HOROSCOPE
SELECT @@SERVERNAME as CurrentServer, DB_NAME() as CurrentDatabase
SELECT COUNT(*) as TableCount FROM INFORMATION_SCHEMA.TABLES
```

**Expected:**
- CurrentServer: W11-MIKE-10\SQL22
- CurrentDatabase: MCA_HOROSCOPE
- TableCount: > 0

**2. Test Kaballa (Remote):**
```sql
-- Connect to: win2022\SQL19
USE MCA_Kaballa
SELECT @@SERVERNAME as CurrentServer, DB_NAME() as CurrentDatabase
SELECT COUNT(*) as TableCount FROM INFORMATION_SCHEMA.TABLES
```

**Expected:**
- CurrentServer: WIN2022\SQL19
- CurrentDatabase: MCA_Kaballa
- TableCount: > 0

**3. Test from Application:**
```csharp
// In Calculate.cshtml.cs OnGet()
public void OnGet()
{
    _logger.LogInformation("Machine: {Machine}", Environment.MachineName);
    
    var horoscopeConn = ConnectionHelper.GetHoroscopeConnectionString(_configuration, _logger);
    var kaballaConn = ConnectionHelper.GetKaballaConnectionString(_configuration, _logger);
    
    _logger.LogInformation("Horoscope: {Conn}", horoscopeConn);
    _logger.LogInformation("Kaballa: {Conn}", kaballaConn);
}
```

**Expected Log Output:**
```
Machine: W11-MIKE-10
Horoscope: Server=W11-Mike-10\SQL22;Database=MCA_HOROSCOPE;...
Kaballa: Server=win2022\SQL19;Database=MCA_Kaballa;...
```

---

## 🚨 TROUBLESHOOTING

### Error: "A network-related or instance-specific error"

**Problem:** Cannot connect to win2022

**Solutions:**
1. Verify win2022 is online: `ping win2022`
2. Check SQL Server is running on win2022
3. Verify firewall allows port 1433
4. Check SQL Server Configuration Manager → TCP/IP is enabled
5. Verify DNS or hosts file resolves win2022

### Error: "Login failed for user 'SQLUSER_RW'"

**Problem:** Authentication issue

**Solutions:**
1. Verify user exists on win2022:
   ```sql
   SELECT name, type_desc FROM sys.server_principals WHERE name = 'SQLUSER_RW'
   ```
2. Verify password is correct
3. Check user has access to MCA_Kaballa:
   ```sql
   USE MCA_Kaballa
   EXEC sp_helpuser 'SQLUSER_RW'
   ```

### Error: "Cannot open database 'MCA_Kaballa'"

**Problem:** Database doesn't exist or no permissions

**Solutions:**
1. Verify database exists:
   ```sql
   SELECT name FROM sys.databases WHERE name = 'MCA_Kaballa'
   ```
2. Grant permissions:
   ```sql
   USE MCA_Kaballa
   CREATE USER SQLUSER_RW FOR LOGIN SQLUSER_RW
   ALTER ROLE db_datareader ADD MEMBER SQLUSER_RW
   ALTER ROLE db_datawriter ADD MEMBER SQLUSER_RW
   ```

---

## 📋 DEPLOYMENT NOTES

### When Deploying to IIS:

1. **Application Pool Identity** moet toegang hebben tot beide databases:
   - Local: W11-Mike-10\SQL22 (meestal geen probleem)
   - Remote: win2022\SQL19 (kan extra configuratie vereisen)

2. **Connection String Encryption:**
   ```powershell
   # Encrypt connection strings in web.config (after publish)
   aspnet_regiis -pef "connectionStrings" "C:\inetpub\wwwroot\MCA_Horoscope_Web"
   ```

3. **Firewall Rules:**
   - IIS server moet win2022 kunnen bereiken op port 1433
   - Test from IIS server command prompt

---

## 🎯 SUMMARY

**Architecture Type:** Hybrid (Local + Remote)

**Local Database:** MCA_HOROSCOPE op W11-Mike-10\SQL22
- Used by: RadixService voor horoscope calculations
- Performance: Snelste (local)

**Remote Database:** MCA_Kaballa op win2022\SQL19
- Used by: Toekomstige Kaballa features (via DatabaseHelper)
- Performance: Network latency (acceptable voor remote)
- Benefit: Gedeeld tussen meerdere applicaties

**Benefits:**
✅ MCA_Kaballa centraal beheerd op win2022
✅ MCA_HOROSCOPE local voor snelle performance
✅ Linked servers mogelijk voor cross-database queries
✅ Schaalbaar: meer machines kunnen verbinden met win2022

---

**CONFIGURATIE IS NU CORRECT!** ✅
