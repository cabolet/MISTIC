# 🌍 MOBILE DEPLOYMENT GUIDE - FRANKRIJK SCENARIO
**Win2022 Server Verhuist Naar Frankrijk**

---

## 🎯 DEPLOYMENT SCENARIO

### Huidige Situatie (December 2024 - Maart 2025):

**Nederland:**
```
W11-MIKE-10 (Werkstation Nederland)
├── MCA_HOROSCOPE: W11-Mike-10\SQL22 (LOCAL)
└── MCA_Kaballa: win2022\SQL19 (LOCAL NETWORK)

win2022 (Server Nederland)
└── SQL19\MCA_Kaballa (Centrale database)
```

**Frankrijk (Ouge):**
```
W11_MIKE_11 (Werkstation Frankrijk)
├── MCA_HOROSCOPE: W11_MIKE_11\SQL_2019 (LOCAL)
└── MCA_Kaballa: ??? (MOET VERBINDING MAKEN)
```

### Toekomstige Situatie (Maart 2025+):

**Frankrijk (Ouge):**
```
W11_MIKE_11 (Werkstation Frankrijk)
├── MCA_HOROSCOPE: W11_MIKE_11\SQL_2019 (LOCAL)
└── MCA_Kaballa: win2022\SQL19 (LOCAL NETWORK)

win2022 (Server Frankrijk)
└── SQL19\MCA_Kaballa (Centrale database)
```

**Nederland:**
```
W11-MIKE-10 (Werkstation Nederland)
├── MCA_HOROSCOPE: W11-Mike-10\SQL22 (LOCAL)
└── MCA_Kaballa: win2022\SQL19 (REMOTE via VPN/Internet)
   of
└── MCA_Kaballa: Lokale kopie? (TE BEPALEN)
```

---

## ⚙️ CONFIGURATIE: APPSETTINGS.JSON

### Voor W11_MIKE_11 (Frankrijk):

```json
{
  "ConnectionStrings": {
    "MCA_Kaballa_W11_MIKE_11": "Server=win2022\\SQL19;Database=MCA_Kaballa;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;",
    "MCA_Horoscope_W11_MIKE_11": "Server=W11_MIKE_11\\SQL_2019;Database=MCA_HOROSCOPE;User Id=SQLUSER_RW;Password=SQLUSER_RW;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

**Belangrijke Notes:**
- ✅ MCA_Kaballa verbindt naar **win2022\SQL19** (zelfde als Nederland)
- ✅ MCA_HOROSCOPE is **lokaal** op W11_MIKE_11\SQL_2019
- ✅ Na maart: win2022 staat in **lokaal netwerk** in Frankrijk
- ✅ Voor maart: win2022 moet bereikbaar zijn via **VPN of public IP**

---

## 🚚 DEPLOYMENT CHECKLIST - MAART 2025

### Voorbereiding (Voor Vertrek):

#### 1. Backup Alle Databases
```sql
-- Op win2022\SQL19
BACKUP DATABASE MCA_Kaballa 
TO DISK = 'E:\Backups\MCA_Kaballa_PreFrance.bak'
WITH COMPRESSION, INIT;

-- Verificatie
RESTORE VERIFYONLY 
FROM DISK = 'E:\Backups\MCA_Kaballa_PreFrance.bak';
```

#### 2. Documenteer Huidige Configuratie
```powershell
# Op win2022
# Exporteer SQL configuration
sqlcmd -S ".\SQL19" -Q "SELECT * FROM sys.configurations" -o "SQL19_Config.txt"

# IP configuratie
ipconfig /all > Network_Config.txt

# Firewall regels
Get-NetFirewallRule | Where-Object {$_.DisplayName -like "*SQL*"} | Export-Csv Firewall_Rules.csv
```

#### 3. Test Remote Access (VPN)
```powershell
# Van W11_MIKE_11 (Frankrijk), test connectie naar win2022 (Nederland) via VPN
Test-Connection -ComputerName win2022 -Count 5

# Test SQL connectie
sqlcmd -S "win2022\SQL19" -U SQLUSER_RW -P SQLUSER_RW -Q "SELECT @@VERSION"
```

#### 4. Maak Installatie Media
- [ ] Windows Server installation media
- [ ] SQL Server installation media
- [ ] Backup files op externe drive
- [ ] Documentatie (deze guide!)

---

### Transport (Tijdens Verhuizing):

#### 1. Veilig Transport
- [ ] Server correct uitschakelen
- [ ] Harde schijven beschermen
- [ ] Anti-statische verpakking
- [ ] Backup drives APART transporteren

#### 2. Backup Verificatie
- [ ] Verify backup op externe drive
- [ ] Test restore op laptop (optioneel)

---

### Setup Frankrijk (Na Aankomst):

#### 1. Fysieke Setup win2022
```
1. Plaats server in netwerk rack
2. Sluit aan op UPS
3. Verbind netwerk kabel
4. Start server
5. Verificeer Windows boot
```

#### 2. Netwerk Configuratie Frankrijk

**Optie A: Zelfde Server Naam (AANBEVOLEN)**
```
Server naam: win2022
IP: 192.168.1.10 (voorbeeld - gebruik lokaal IP)
Subnet: 255.255.255.0
Gateway: 192.168.1.1
DNS: 8.8.8.8, 8.8.4.4
```

**Voordeel:** Geen configuratie wijzigingen nodig!

**Optie B: Nieuwe Server Naam**
```
Server naam: win2022-fr (voorbeeld)
Gevolg: Alle connection strings moeten aangepast!
```

#### 3. Firewall Check Frankrijk
```powershell
# Op win2022 (Frankrijk)
# Verify SQL Browser port
Get-NetFirewallRule -DisplayName "*SQL*Browser*"

# Verify dynamic ports enabled
Get-NetFirewallRule -DisplayName "*SQL*Server*"

# Test from W11_MIKE_11
Test-NetConnection -ComputerName win2022 -Port 1434
```

#### 4. Verificeer Databases
```sql
-- Connect to win2022\SQL19
SELECT name, state_desc, recovery_model_desc
FROM sys.databases
WHERE name IN ('MCA_Kaballa', 'master', 'msdb', 'tempdb');

-- Check table counts
USE MCA_Kaballa;
SELECT 
    SCHEMA_NAME(schema_id) as SchemaName,
    COUNT(*) as TableCount
FROM sys.tables
GROUP BY SCHEMA_NAME(schema_id);
```

#### 5. Test van W11_MIKE_11
```powershell
# Op W11_MIKE_11 (Frankrijk)
cd "C:\...\MCA_Horoscope_Web"
.\TEST_SQL_CONNECTION.ps1
```

**Verwacht:**
```
✅ MCA_HOROSCOPE Connection Successful! (Local: W11_MIKE_11\SQL_2019)
✅ MCA_Kaballa Connection Successful! (Remote: win2022\SQL19)
✅ SQL Browser is Running
✅ Ping to win2022 successful
```

---

## 🔐 VPN SETUP (Voor Remote Access Nederland ↔ Frankrijk)

### Scenario: Na Maart, W11-MIKE-10 (NL) wil verbinden met win2022 (FR)

#### Optie 1: Site-to-Site VPN
```
Router Nederland ←→ VPN Tunnel ←→ Router Frankrijk
     ↓                                  ↓
W11-MIKE-10                         win2022
```

**Voordelen:**
- Transparant (lijkt alsof alles lokaal is)
- Alle devices kunnen communiceren
- Centraal beheerd

**Setup:**
- VPN router configuratie (bijv. Ubiquiti, pfSense)
- Static IP of Dynamic DNS voor Frankrijk locatie
- Port forwarding voor VPN protocol

#### Optie 2: Client VPN (Per Machine)
```
W11-MIKE-10 → VPN Client → Internet → VPN Server (FR) → win2022
```

**Voordelen:**
- Geen router configuratie nodig
- Werkt vanaf elke locatie
- Flexibeler

**Setup:**
- OpenVPN, WireGuard, of Windows VPN
- VPN server op win2022 of aparte device
- Port forwarding op Frankrijk router

#### Optie 3: SQL Server via Internet (NIET AANBEVOLEN)
```
W11-MIKE-10 → Internet → Public IP Frankrijk → win2022:1433
```

**Nadelen:**
- ⚠️ Security risk
- ⚠️ Complex firewall setup
- ⚠️ Dynamic IP probleem

**Alleen als:**
- Encrypted connection (SSL/TLS)
- Strong passwords
- Firewall restrictions (specific IP only)
- VPN backup beschikbaar

---

## 📋 PRE-DEPLOYMENT CHECKLIST

### Database Backup & Verificatie
- [ ] Full backup MCA_Kaballa
- [ ] Full backup MCA_HOROSCOPE (W11-MIKE-10)
- [ ] Full backup MCA_HOROSCOPE (W11_MIKE_11)
- [ ] Test restore van alle backups
- [ ] Backup op 2 externe drives (redundantie)

### Documentatie
- [ ] Connection strings gedocumenteerd
- [ ] IP adressen gedocumenteerd
- [ ] Passwords veilig opgeslagen (KeePass, 1Password)
- [ ] Network diagram gemaakt
- [ ] Contact info hosting provider Frankrijk

### Server Voorbereiding
- [ ] Windows updates geïnstalleerd
- [ ] SQL Server updates geïnstalleerd
- [ ] Disk space check (>50% vrij)
- [ ] Hardware inventory (RAM, CPU, Disk)
- [ ] Cooling system check

### Network Voorbereiding
- [ ] Frankrijk router configuratie bekend
- [ ] Dynamic DNS setup (als nodig)
- [ ] VPN plan gemaakt
- [ ] Firewall regels gedocumenteerd

### Testing
- [ ] Test SQL connection vanaf W11_MIKE_11
- [ ] Test applicatie op W11_MIKE_11
- [ ] Test backup restore procedure
- [ ] Test VPN connectie (als beschikbaar)

---

## 🛠️ POST-DEPLOYMENT VERIFICATIE

### Dag 1 (Frankrijk):
```powershell
# Op W11_MIKE_11
# Test lokale connectie naar win2022
.\TEST_SQL_CONNECTION.ps1

# Verify data integrity
sqlcmd -S "win2022\SQL19" -U SQLUSER_RW -P SQLUSER_RW -Q "SELECT COUNT(*) FROM MCA_Kaballa.dbo.TableName"
```

### Week 1 (Frankrijk):
- [ ] Monitor SQL Server performance
- [ ] Check backup jobs
- [ ] Verify application performance
- [ ] Test alle functionaliteit

### Maand 1 (Frankrijk):
- [ ] Review security logs
- [ ] Check disk space trends
- [ ] Optimize if needed
- [ ] Plan VPN voor Nederland toegang

---

## 🌐 INTERNET SCENARIO'S

### Scenario A: Beide Locaties Hebben Internet
**Frankrijk:** Fiber/ADSL met router
**Nederland:** Fiber/ADSL met router

**Oplossing:** Site-to-Site VPN tussen routers

### Scenario B: Alleen Frankrijk Heeft Internet
**Frankrijk:** Fiber/ADSL
**Nederland:** Mobiel/4G/5G

**Oplossing:** Client VPN vanaf W11-MIKE-10

### Scenario C: Geen Stabiel Internet Frankrijk
**Oplossing:** 
- Lokale kopie MCA_Kaballa op W11_MIKE_11
- Periodieke sync via manual backup/restore
- Merge conflicts manual oplossen

---

## 💾 DATABASE SYNC STRATEGIE (Als VPN Niet Mogelijk)

### Optie: Manual Sync via Backup/Restore

**Maandelijks (of naar behoefte):**

**Frankrijk → Nederland:**
```sql
-- Op win2022\SQL19 (Frankrijk)
BACKUP DATABASE MCA_Kaballa 
TO DISK = '\\NetworkShare\Kaballa_Sync_20250315.bak'
WITH COMPRESSION;

-- Download via internet (OneDrive, Dropbox, WeTransfer)

-- Op W11-MIKE-10 (Nederland)
RESTORE DATABASE MCA_Kaballa_FR
FROM DISK = 'C:\Downloads\Kaballa_Sync_20250315.bak'
WITH MOVE 'MCA_Kaballa' TO 'C:\SQLData\MCA_Kaballa_FR.mdf',
     MOVE 'MCA_Kaballa_Log' TO 'C:\SQLData\MCA_Kaballa_FR_Log.ldf';
```

**⚠️ Merge Conflicts:**
- Als beide locaties wijzigingen maken → manual merge nodig
- Beter: Één "master" database (Frankrijk of Nederland)

---

## 🎯 AANBEVELINGEN

### Voor Optimale Setup:

1. **Network:**
   - ✅ Site-to-Site VPN tussen Nederland en Frankrijk
   - ✅ Static IP of Dynamic DNS voor Frankrijk
   - ✅ Redundante internet verbinding (backup 4G/5G)

2. **Database:**
   - ✅ win2022 blijft master voor MCA_Kaballa
   - ✅ Lokale MCA_HOROSCOPE per machine
   - ✅ Dagelijkse backups naar cloud (OneDrive Business, Azure)

3. **Security:**
   - ✅ Encrypted VPN verbinding
   - ✅ Strong passwords
   - ✅ Firewall locked down
   - ✅ SQL Server SSL/TLS enabled

4. **Monitoring:**
   - ✅ UPS voor win2022 (power protection)
   - ✅ Temperature monitoring
   - ✅ Disk space alerts
   - ✅ Backup verification alerts

---

## 📞 SUPPORT TIJDENS DEPLOYMENT

### Voor Deployment Dag (Maart):
- [ ] Backup internet connection (mobiel hotspot)
- [ ] Backup power (UPS charged)
- [ ] Tools ready (screwdrivers, cables)
- [ ] Contact info internet provider Frankrijk
- [ ] Dit document beschikbaar offline (print!)

### Test Scenario:
```powershell
# Critical path test
1. Start win2022
2. Verify network (ping, ipconfig)
3. Verify SQL Server running
4. Test connection from W11_MIKE_11
5. Test application
6. Test backup
```

**Tijd:** ~2 uur voor volledige setup en verificatie

---

## 🎉 SUCCESS CRITERIA

- ✅ win2022 online in Frankrijk netwerk
- ✅ W11_MIKE_11 kan verbinden met win2022\SQL19
- ✅ MCA_Horoscope_Web applicatie werkt
- ✅ Alle data intact (verify record counts)
- ✅ Backups werken
- ✅ VPN werkt (als geïmplementeerd)

---

**VEEL SUCCES MET DE VERHUIZING NAAR FRANKRIJK!** 🇫🇷
