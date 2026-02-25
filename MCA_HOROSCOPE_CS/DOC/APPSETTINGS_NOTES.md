# ⚙️ APPSETTINGS.JSON - CONFIGURATIE NOTES
**Voor Multi-Location Deployment**

---

## 🎯 HUIDIGE CONFIGURATIE

### appsettings.json (Beide Machines):

```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_W11-MIKE-10": "Server=win2022\\SQL19;Database=MCA_Kaballa;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;",
    "MCA_Horoscope_W11-MIKE-10": "Server=W11-Mike-10\\SQL22;Database=MCA_HOROSCOPE;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;",
    
    "MCA_Kaballa_W11_MIKE_11": "Server=win2022\\SQL19;Database=MCA_Kaballa;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;",
    "MCA_Horoscope_W11_MIKE_11": "Server=W11_MIKE_11\\SQL_2019;Database=MCA_HOROSCOPE;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

---

## 🌍 DEPLOYMENT SCENARIO'S

### NU (December 2024 - Maart 2025):

| Machine | Locatie | Kaballa | Horoscope |
|---------|---------|---------|-----------|
| W11-MIKE-10 | Nederland | win2022\SQL19 (LOCAL) | W11-Mike-10\SQL22 (LOCAL) |
| W11_MIKE_11 | Frankrijk | win2022\SQL19 (REMOTE) | W11_MIKE_11\SQL_2019 (LOCAL) |
| win2022 | Nederland | - | - |

**Notes:**
- W11_MIKE_11 moet nu via **VPN of internet** verbinden met win2022
- Als VPN niet werkt: Tijdelijk lokale Kaballa kopie op W11_MIKE_11\SQL_2019

### NA MAART 2025:

| Machine | Locatie | Kaballa | Horoscope |
|---------|---------|---------|-----------|
| W11_MIKE_11 | Frankrijk | win2022\SQL19 (LOCAL) | W11_MIKE_11\SQL_2019 (LOCAL) |
| W11-MIKE-10 | Nederland | win2022\SQL19 (REMOTE) | W11-Mike-10\SQL22 (LOCAL) |
| win2022 | **Frankrijk** | - | - |

**Notes:**
- win2022 verhuist naar Frankrijk (Ouge)
- W11_MIKE_11 heeft nu lokale toegang
- W11-MIKE-10 moet via **VPN** verbinden (of lokale kopie)

---

## 🔧 CONFIGURATIE WIJZIGINGEN

### Geen Wijzigingen Nodig! ✅

**Waarom?**
- Connection strings gebruiken **server naam** (win2022\SQL19)
- Server naam blijft hetzelfde na verhuizing
- Lokaal netwerk of VPN: maakt niet uit voor connection string
- DNS of hosts file resolved de naam naar juiste IP

### Alleen Als Server Naam Verandert:

**Als win2022 hernoemd wordt naar win2022-fr:**

```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_W11_MIKE_11": "Server=win2022-fr\\SQL19;Database=MCA_Kaballa;..."
  }
}
```

**⚠️ Aanbeveling:** Houd server naam **win2022** voor eenvoud!

---

## 🌐 VPN SCENARIO (Als win2022 in Frankrijk)

### W11-MIKE-10 (Nederland) → win2022 (Frankrijk)

**Optie 1: VPN Actief**
```
Connection string: Server=win2022\SQL19;...
DNS/hosts resolve: win2022 = 10.0.0.10 (VPN IP)
Result: ✅ Werkt via VPN tunnel
```

**Optie 2: Geen VPN**
```
Connection string: Server=win2022\SQL19;...
DNS/hosts resolve: Mislukt (win2022 niet bereikbaar)
Result: ❌ Connection failed
```

**Optie 3: Public IP (NIET AANBEVOLEN)**
```
Connection string: Server=82.123.45.67,1433;...
Result: ⚠️ Werkt maar onveilig
Alternative: VPN gebruiken!
```

---

## 🔐 HOSTS FILE CONFIGURATIE (Optioneel)

### Als DNS niet werkt, gebruik hosts file:

**Locatie:** `C:\Windows\System32\drivers\etc\hosts`

**Nederland (W11-MIKE-10):**
```
# Local network (nu)
192.168.1.10    win2022

# VPN network (na maart)
10.0.0.10       win2022
```

**Frankrijk (W11_MIKE_11):**
```
# Local network (na maart)
192.168.1.10    win2022
```

**Edit hosts file:**
```powershell
# Open als Administrator
notepad C:\Windows\System32\drivers\etc\hosts

# Add line:
192.168.1.10    win2022

# Save and test:
ping win2022
```

---

## 💾 LOKALE KOPIE SCENARIO

### Als VPN Niet Mogelijk/Stabiel:

**Maak lokale Kaballa kopie op elke machine:**

**appsettings.json (W11-MIKE-10):**
```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_W11-MIKE-10": "Server=W11-Mike-10\\SQL22;Database=MCA_Kaballa_Local;...",
    "MCA_Horoscope_W11-MIKE-10": "Server=W11-Mike-10\\SQL22;Database=MCA_HOROSCOPE;..."
  }
}
```

**appsettings.json (W11_MIKE_11):**
```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_W11_MIKE_11": "Server=W11_MIKE_11\\SQL_2019;Database=MCA_Kaballa_Local;...",
    "MCA_Horoscope_W11_MIKE_11": "Server=W11_MIKE_11\\SQL_2019;Database=MCA_HOROSCOPE;..."
  }
}
```

**Sync Strategy:**
```sql
-- Maandelijkse sync via backup/restore
BACKUP DATABASE MCA_Kaballa TO DISK = '...'
-- Transfer via cloud
RESTORE DATABASE MCA_Kaballa_Local FROM DISK = '...'
```

---

## 🎯 AANBEVOLEN CONFIGURATIE

### Best Practice Setup:

1. **Server Naam:** Blijft **win2022** (niet hernoemen)
2. **VPN:** Setup tussen Nederland ↔ Frankrijk
3. **Connection Strings:** Geen wijzigingen nodig!
4. **Hosts File:** Alleen als DNS problemen
5. **Backup:** win2022 is master, dagelijkse backups naar cloud

### Huidige appsettings.json is Perfect Voor:
- ✅ Lokale toegang (nu in Nederland)
- ✅ VPN toegang (na maart naar Frankrijk)
- ✅ Multi-machine deployment
- ✅ Geen code changes bij verhuizing

---

## 📋 VERIFICATIE CHECKLIST

### Voor Deployment (Nu):
- [ ] W11-MIKE-10: Test connection naar win2022
- [ ] W11_MIKE_11: Setup VPN (of tijdelijke oplossing)
- [ ] Beide: Test `.\TEST_SQL_CONNECTION.ps1`

### Na Frankrijk Deployment (Maart):
- [ ] W11_MIKE_11: Test lokale connection naar win2022
- [ ] W11-MIKE-10: Setup VPN (of lokale kopie strategie)
- [ ] Beide: Test `.\TEST_SQL_CONNECTION.ps1`

### VPN Check:
```powershell
# Van W11-MIKE-10 (Nederland) met VPN actief
ping win2022
# Expected: Reply from 10.0.0.10 (VPN IP)

Test-NetConnection -ComputerName win2022 -Port 1434
# Expected: TcpTestSucceeded: True
```

---

## 🆘 TROUBLESHOOTING

### Error: "Server was not found" (Na Maart)

**Oplossing 1: Check VPN**
```powershell
# Is VPN actief?
Get-VpnConnection
# Start VPN als inactief
```

**Oplossing 2: Check Hosts File**
```powershell
# Heeft hosts entry voor win2022?
Get-Content C:\Windows\System32\drivers\etc\hosts | Select-String "win2022"
```

**Oplossing 3: Gebruik IP Direct**
```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_...": "Server=10.0.0.10\\SQL19;..."
  }
}
```

---

**CONFIGURATIE IS KLAAR VOOR MOBIELE DEPLOYMENT!** ✅

_Zie DEPLOYMENT_FRANCE.md voor complete deployment guide._
