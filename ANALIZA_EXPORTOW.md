# GlobalTech DDI — Analiza eksportów (oryginał vs nowa aplikacja)

**Data:** 2026-03-18

## Legenda

- ✅ — zaimplementowane i zgodne z oryginałem
- ⚠️ — zaimplementowane częściowo (brakuje elementów)
- ❌ — brak w nowej aplikacji

---

## 1. Przegląd eksportów z oryginalnej aplikacji

Na podstawie plików w folderze `exporty/` zidentyfikowano **4 typy eksportów**:

| Typ | Folder | Pliki | Opis |
|-----|--------|-------|------|
| DHCP Config | `NewConfigs/` | `dhcpd.<server>.conf.gz` + `.flag` | Konfiguracja ISC dhcpd, skompresowana gzip |
| NWL (Network List) | `NewConfigs/` | `<export>.nwl` | Lista subnetów z przypisaniem do serwerów DHCP |
| RADIUS Export | `RADIUS/` | `RadiusExport_FQDN.txt`, `RadiusExport_MAC.txt` + `.md5` | Eksport urządzeń dla RADIUS |
| DNS Export (CSV) | `DNSNEW/` | `DNS_<customer>.csv`, `DNS_ALL_Customer.csv`, `DNS_NAT_NEW.csv`, `DNSIPV6_*.csv` + `.md5` | Rekordy DNS w formacie CSV |

---

## 2. Szczegółowa analiza każdego typu eksportu

### 2.1 DHCP Config Export — ⚠️ częściowo

**Format oryginału:** `dhcpd.<servername>.conf.gz`

Plik `dhcpd.conf` w formacie ISC DHCP, skompresowany gzip. Struktura:
```
### Start description section
# DHCP Config generated for
# Database: production
# Export  : <export_name>
# Server  : <server_name>

### start option-definitions-layer
option x-server-defs code 222 = string;
option vlan-id code 132 = string;
...

### end option-definitions-layer, start export-layer
ddns-updates off;
option domain-name-servers 10.116.7.3,10.116.7.4;
...

### end export-layer, start failover-layer
### end failover-layer

### End parameter, start declaration section
subnet 10.116.8.0 netmask 255.255.255.0 {
    option routers 10.116.8.1;
    ...
}
host static-0000001 {
    option host-name "ATUFUECTX001";
    hardware ethernet fa:40:dd:ed:39:4d;
    fixed-address 10.116.8.66;
}
```

**Co generuje DDI:**
- ✅ Endpoint `GET /api/dhcp/export/{serverId}` — generuje `dhcpd.conf`
- ✅ Sekcje: parametry globalne, opcje, failover, subnety, hosty statyczne
- ✅ DDNS konfiguracja z kluczami

**Czego BRAKUJE:**

| # | Brak | Opis | Priorytet |
|---|------|------|-----------|
| 1 | **Kompresja gzip** | Oryginał generuje `.conf.gz`, DDI zwraca plain text | ŚREDNI |
| 2 | **Plik .flag** | Metadane eksportu: timestamp, ścieżka, MD5 hash, liczba linii | ŚREDNI |
| 3 | **Sekcja option-definitions** | Oryginał generuje pełną sekcję `option ... code N = type;` z komentarzami. DDI nie generuje custom option definitions | WYSOKI |
| 4 | **Komentarze sekcyjne** | Oryginał ma `### Start description section`, `### start option-definitions-layer`, `### start export-layer`, `### start failover-layer`, `### End parameter, start declaration section` — ułatwia parsowanie | NISKI |
| 5 | **Opis serwera w nagłówku** | `# Database: production`, `# Export: <name>`, `# Server: <name>` | NISKI |
| 6 | **Zapis na dysk** | Model `DhcpExport` ma pola `OutputPath`, `FlagName`, `ProcessName` ale brak implementacji zapisu plików na dysk i uruchamiania procesów | ŚREDNI |

---

### 2.2 NWL (Network List) Export — ❌ brak

**Format oryginału:** `<export_name>.nwl`

Lista subnetów przypisanych do eksportu DHCP. Format CSV (`:` jako separator):

```
<subnet/CIDR>:<mainServer>:<backupServer>:<sharedNetwork>:<location>:<customer>
```

**Przykłady:**
```
10.116.8.0/24:atufuevmdhcp001:atunuevmdhcp002::NBG_AT:ATU
10.27.0.0/23:sap03048:sap03047::MCH P:Siemens
10.27.14.96/27:sap03048:sap03047:"BE-HUZ-VL-YUN-WW-CW05-0001-Client-Zone":HUZ:Siemens
```

**Kolumny:**
1. Subnet/CIDR (np. `10.27.0.0/23`)
2. Main DHCP Server (hostname)
3. Backup DHCP Server (hostname, może być pusty)
4. Shared Network name (w cudzysłowie jeśli zawiera spacje, może być pusty)
5. Lokalizacja (skrót)
6. Customer name

**Potrzebne dane w DDI:** Wszystkie dane istnieją — IpBand (subnet), DhcpServer (main/backup), SharedNetwork, Node (lokalizacja), Customer. Brak jedynie endpointu eksportu.

**Akcja:** Dodać endpoint `GET /api/dhcp/export/{exportId}/nwl` lub `GET /api/dhcp/nwl/{serverId}`

---

### 2.3 RADIUS Export — ❌ brak

#### 2.3a RadiusExport_FQDN.txt

**Format:** semicolon-delimited (`;`), bez nagłówka

```
<MAC-dash>.<FQDN>;<DeviceType>;<Country>;<Location>;<Email>;<AuthType>;<VLAN:Customer>;<SecondaryVLAN:Customer>;
```

**Przykład:**
```
00-01-E3-22-38-88.ww001.siemens.net;Telefon;DE;MCH P;paul.ehm.ext@siemens.com;M;VL-G-DE-RT03-0001:Siemens;;
```

**Kolumny:**
1. `MAC.FQDN` — adres MAC (format dash) połączony z hostname FQDN
2. Device Type (Telefon, Printer, OTHER)
3. Country code (DE, US, AT, GB, ...)
4. Location (skrót lokalizacji)
5. Email (osoba odpowiedzialna)
6. Auth type (`M` = MAC, `C` = Certificate)
7. Primary VLAN:Customer
8. Secondary VLAN:Customer (opcjonalnie)
9. (puste pole końcowe)

#### 2.3b RadiusExport_MAC.txt

**Format:** semicolon-delimited (`;`), bez nagłówka — identyczny jak FQDN ale bez hostname w pierwszej kolumnie

```
<MAC-dash>;<DeviceType>;<Country>;<Location>;<Email>;<AuthType>;<VLAN:Customer>;<SecondaryVLAN:Customer>;
```

**Przykład:**
```
00-00-00-00-00-01;OTHER;DE;DE61;mansv.mosaic@atos.net;M;VL-SII-AD13-SVQA-0001:Siemens;:TEAMBANK;
```

#### Pliki .md5

Dla każdego eksportu RADIUS generowany jest plik `.md5` z hashsumą MD5 zawartości.

**Potrzebne dane w DDI:** Częściowo istnieją (MAC, hostname, device type, customer). Brakuje:
- Pole `Country` na urządzeniu/interfejsie
- Pole `Location` (skrót) — częściowo w Node
- Pole `Email` (osoba odpowiedzialna) — brak modelu Contact/Person
- Pole `AuthType` (M/C) — brak w modelu
- Powiązanie Device/Interface → VLAN

**Akcja:**
1. Rozszerzyć model DeviceInterface o pola: `AuthType`, `ContactEmail`
2. Dodać powiązanie DeviceInterface → VLAN (lub wyciągnąć z IpBand → Zone → VLAN)
3. Dodać endpoint `GET /api/export/radius/fqdn` i `GET /api/export/radius/mac`
4. Dodać generowanie plików `.md5`

---

### 2.4 DNS Export (CSV) — ❌ brak (jest tylko BIND zone file)

DDI ma `GET /api/dns/export/{domainId}` ale generuje format BIND zone file, nie CSV.

Oryginał generuje **kilka wariantów CSV**:

#### 2.4a DNS_<Customer>.csv — eksport per klient

**Format:** semicolon-delimited, nagłówek `DNSRecord`

```
DNSRecord
<hostname.domain>;;<recordType>;;<value>;;<customer>
```

**Przykłady:**
```
DNSRecord
00000C07AC0C.NO/DNS.atos;;a;;10.188.11.86;;Atos
86.11.188.10.in-addr.arpa;;ptr;;00000C07AC0C.NO/DNS.atos;;Atos
```

**Kolumny (separator `;;`):**
1. Name (hostname.domain lub reverse IP)
2. Record type (a, ptr, cname, mx, ...)
3. Value (IP dla A, FQDN dla PTR/CNAME)
4. Customer name

**Generowane pliki:** `DNS_ATOS.csv`, `DNS_ATU.csv`, `DNS_BAHLSEN.csv`, `DNS_SIEMENS.csv`, itd. — po jednym per Customer z flagą `DnsExport=true`.

#### 2.4b DNS_ALL_Customer.csv — wszystkie rekordy wszystkich klientów

Identyczny format jak per-customer, ale zawiera rekordy ze wszystkich klientów.

#### 2.4c DNS_ALL_Customer_ByRequest.csv

Identyczny jak DNS_ALL_Customer — prawdopodobnie generowany na żądanie (ad-hoc).

#### 2.4d DNS_NAT_NEW.csv — format rozszerzony (NAT)

**Format:** semicolon-delimited, nagłówek `results`

```
results
<RecordType>;;;<Hostname>;<Domain>;;<IP>;;<Zone>;;<Email>;;;;
```

**Przykład:**
```
results
A;;;00-00-74-D3-7D-F6;ppmd.siemens.net;;209.243.242.85;;SNX;;craig.tirico@siemens-energy.com;;;;
PTR;;;85;242.243.209.in-addr.arpa;;00-00-74-D3-7D-F6.ppmd.siemens.net;;SNX;;craig.tirico@siemens-energy.com;;;;
```

**Kolumny (separator `;`):**
1. Record Type (A, PTR)
2-3. (puste)
4. Hostname / PTR last octet
5. Domain
6. (puste)
7. Value (IP lub FQDN)
8. (puste)
9. Zone name
10. (puste)
11. Contact email
12-14. (puste)

#### 2.4e DNSIPV6_<Customer>.csv — rekordy AAAA per klient

Identyczny format jak DNS_<Customer>.csv, ale tylko rekordy AAAA (IPv6). Każdy plik ma `.md5`.

#### Pliki .md5

Każdy plik CSV DNS ma towarzyszący plik `.md5` z hashsumą.

**Akcja:**
1. Dodać endpoint `GET /api/export/dns/csv?customerId=X` — eksport CSV per klient
2. Dodać endpoint `GET /api/export/dns/csv/all` — wszystkie rekordy
3. Dodać endpoint `GET /api/export/dns/nat` — format NAT
4. Dodać endpoint `GET /api/export/dns/ipv6?customerId=X` — rekordy AAAA
5. Generowanie plików `.md5`
6. Wykorzystać flagę `Customer.DnsExport` do filtrowania klientów

---

## 3. Podsumowanie braków

| # | Typ eksportu | Status DDI | Brakujące elementy | Priorytet |
|---|-------------|------------|-------------------|-----------|
| 1 | DHCP dhcpd.conf | ⚠️ | Gzip, .flag, option-definitions, komentarze sekcyjne, zapis na dysk | WYSOKI |
| 2 | NWL (Network List) | ❌ | Cały eksport — endpoint + format | WYSOKI |
| 3 | RADIUS FQDN export | ❌ | Cały eksport — endpoint + format + brakujące pola w modelu | ŚREDNI |
| 4 | RADIUS MAC export | ❌ | Cały eksport — endpoint + format + brakujące pola w modelu | ŚREDNI |
| 5 | DNS CSV per-customer | ❌ | Cały eksport (jest tylko BIND zone file) | WYSOKI |
| 6 | DNS CSV all-customers | ❌ | Cały eksport | WYSOKI |
| 7 | DNS NAT format | ❌ | Cały eksport + rozszerzony format z zone/email | ŚREDNI |
| 8 | DNS IPv6 per-customer | ❌ | Cały eksport | NISKI |
| 9 | MD5 checksum files | ❌ | Brak generowania .md5 dla żadnego eksportu | ŚREDNI |
| 10 | .flag metadata files | ❌ | Brak generowania .flag (timestamp, path, md5, line count) | ŚREDNI |

---

## 4. Plan zmian

### Faza A — Uzupełnienie eksportu DHCP (WYSOKI priorytet)

#### A1. Rozbudowa generatora dhcpd.conf
- Dodać sekcję `option-definitions` z custom options (code, type, komentarz)
- Dodać komentarze sekcyjne (`### Start description section`, `### start option-definitions-layer`, itd.)
- Dodać nagłówek z `Database`, `Export`, `Server`
- **Pliki:** `DhcpService.cs` → metoda `GenerateConfigAsync()`

#### A2. Endpoint NWL
- Nowy endpoint: `GET /api/dhcp/export/{exportId}/nwl`
- Format: `<subnet/CIDR>:<mainServer>:<backupServer>:<sharedNetwork>:<location>:<customer>`
- Dane: IpBand + DhcpServer (main/backup) + SharedNetwork + Node + Customer
- **Pliki:** `DhcpController.cs` + `DhcpService.cs`

#### A3. Gzip + Flag + MD5
- Opcja zwracania skompresowanego `.conf.gz`
- Generowanie `.flag` z metadanymi (timestamp, filename, md5, num_of_lines)
- **Pliki:** `DhcpService.cs`, nowy `ExportFileService.cs`

---

### Faza B — DNS Export CSV (WYSOKI priorytet)

#### B1. DNS CSV per-customer
- Endpoint: `GET /api/export/dns/csv/{customerId}`
- Format: `DNSRecord` header + `<name>;;<type>;;<value>;;<customer>`
- Filtr: `Customer.DnsExport == true`
- **Pliki:** Nowy `ExportController.cs` + `DnsExportService.cs`

#### B2. DNS CSV all-customers
- Endpoint: `GET /api/export/dns/csv/all`
- Taki sam format, ale łączy wszystkie rekordy klientów z `DnsExport=true`

#### B3. DNS NAT format
- Endpoint: `GET /api/export/dns/nat`
- Format: `results` header + `<type>;;;<hostname>;<domain>;;<value>;;<zone>;;<email>;;;;`
- Wymaga dociągnięcia: zone, contact email (z interfejsu/urządzenia)

#### B4. DNS IPv6 per-customer
- Endpoint: `GET /api/export/dns/ipv6/{customerId}`
- Filtr: tylko rekordy typu AAAA

#### B5. MD5 dla DNS
- Każdy endpoint CSV z opcją `?includeMd5=true` lub osobny endpoint `.md5`

---

### Faza C — RADIUS Export (ŚREDNI priorytet)

#### C1. Rozszerzenie modelu
Dodać brakujące pola:
- `DeviceInterface.AuthType` (enum: MAC, Certificate)
- `DeviceInterface.ContactEmail` lub powiązanie z Contact/Person
- Powiązanie DeviceInterface → VLAN (przez IpBand → Zone → VLAN lub bezpośrednio)

#### C2. RADIUS FQDN export
- Endpoint: `GET /api/export/radius/fqdn`
- Format: `<MAC-dash>.<FQDN>;<DeviceType>;<Country>;<Location>;<Email>;<AuthType>;<VLAN:Customer>;<VLAN2:Customer>;`
- Filtr: `Customer.RadiusExport == true`

#### C3. RADIUS MAC export
- Endpoint: `GET /api/export/radius/mac`
- Format: `<MAC-dash>;<DeviceType>;<Country>;<Location>;<Email>;<AuthType>;<VLAN:Customer>;<VLAN2:Customer>;`

#### C4. MD5 dla RADIUS
- Pliki `.md5` z hashsumą

---

### Faza D — Wspólna infrastruktura eksportów (ŚREDNI priorytet)

#### D1. ExportFileService
- Wspólny serwis do:
  - Zapisu eksportów na dysk (ścieżka z konfiguracji `DhcpExport.OutputPath`)
  - Kompresji gzip
  - Generowania plików `.md5`
  - Generowania plików `.flag` (timestamp, path, md5, line count)

#### D2. Integracja z Schedulingiem
- Scheduled task `DhcpExport` → generuje `.conf.gz` + `.nwl` + `.flag` + `.md5`
- Scheduled task `DnsExport` → generuje CSV per-customer + all + `.md5`
- Scheduled task `RadiusExport` → generuje FQDN + MAC + `.md5`
- Uruchamianie `ProcessName` po eksporcie (z modelu `DhcpExport`)

---

## 5. Sugerowana kolejność implementacji

| Krok | Zadanie | Estymowane pliki do zmiany |
|------|---------|---------------------------|
| 1 | **DNS CSV export** (B1, B2) — najczęściej używany | `ExportController.cs`, `DnsExportService.cs` (nowe) |
| 2 | **NWL export** (A2) — prosty, dane istnieją | `DhcpController.cs`, `DhcpService.cs` |
| 3 | **DHCP option-definitions** (A1) — rozbudowa istniejącego | `DhcpService.cs` |
| 4 | **ExportFileService** (D1) — gzip, md5, flag | `ExportFileService.cs` (nowy) |
| 5 | **DNS NAT + IPv6** (B3, B4) | `ExportController.cs`, `DnsExportService.cs` |
| 6 | **RADIUS export** (C1-C4) — wymaga zmian modelu | Model changes + `RadiusExportService.cs` (nowy) |
| 7 | **Integracja z schedulerem** (D2) | `ScheduledTasksController.cs`, task runners |

---

## 6. Uwagi

1. **Customer.DnsExport / RadiusExport / DhcpExport** — flagi eksportu już istnieją w modelu Customer, ale nie są wykorzystywane do filtrowania eksportów. Należy je uwzględnić.

2. **Contact/Person** — eksporty RADIUS i DNS NAT wymagają emaila osoby odpowiedzialnej. Model Contact/Person jest na liście brakujących modułów w ANALIZA.md (sekcja 4.2 #3). Alternatywnie: dodać pole `ContactEmail` do `DeviceInterface`.

3. **VLAN name w RADIUS** — format RADIUS wymaga nazwy VLAN (np. `VL-G-DE-RT03-0001`). Powiązanie Device → Interface → IpAddress → IpBand → Zone → VLAN powinno dostarczyć tę informację, ale trzeba zweryfikować pełność łańcucha relacji.

4. **Country code** — oryginał eksportuje 2-literowy kod kraju (DE, US, AT). W DDI lokalizacja jest w Node, ale nie jako ISO country code. Może wymagać dodania pola `CountryCode` do Node lub Device.

5. **Separator w DNS CSV** — oryginał używa `;;` (podwójny średnik) jako separatora, nie pojedynczego. To ważne dla kompatybilności z systemami konsumującymi te pliki.
