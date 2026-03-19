# GlobalTech DDI — Analiza stanu migracji

**Data:** 2026-03-12

## Legenda

- ✅ — zaimplementowane i działające
- ⚠️ — zaimplementowane częściowo (brakuje szczegółów z oryginału)
- ❌ — brak w nowej aplikacji
- 🔵 — nowe w DDI (nie było w oryginale)

---

## 1. Moduły — porównanie oryginał vs DDI

### 1.1 IPAM (IP Address Management) — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| RoutingDomain CRUD | ✅ | ✅ | ✅ |
| Network CRUD | ✅ | ✅ | ✅ |
| IpBand (subnet) CRUD | ✅ | ✅ | ✅ |
| IpRange CRUD | ✅ | ✅ | ✅ |
| IpAddress CRUD | ✅ | ✅ | ✅ |
| Drzewko hierarchiczne | ✅ | ✅ | ✅ |
| Alokacja następnego wolnego IP | ✅ | ✅ | ✅ |
| Split/Join zakresów | ✅ | ✅ | ✅ |
| Walidacja overlapping ranges | ✅ (SP: CheckIPRange) | ✅ (IpHelper) | ✅ |
| IPv6 dual stack | ✅ | ✅ | ✅ |
| Wyszukiwanie IPAM | ✅ | ✅ | ✅ |
| IpRange Types (Static/Dynamic/Reserved) | ✅ | ✅ | ✅ |
| **IP Move Request** (msc_ipaddress_moverequest) | ✅ | ❌ | ❌ |
| **Network Range** (msc_networkrange) | ✅ | ❌ | ❌ |
| **CIDR reference table** (msc_cidr) | ✅ | ❌ (logika w IpHelper) | ⚠️ |
| **IPBand Transfer** (msc_IPBand_transfer) | ✅ | ❌ | ❌ |
| **IpRange Transfer** (msc_iprange_transfer) | ✅ | ❌ | ❌ |
| **IPBand History** (msc_IPBand_history) | ✅ | ⚠️ (AuditLog) | ⚠️ |
| **IpRange History** (msc_iprange_history) | ✅ | ⚠️ (AuditLog) | ⚠️ |
| **Network History** (msc_network_history) | ✅ | ⚠️ (AuditLog) | ⚠️ |

### 1.2 DNS — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| DNS Domain CRUD | ✅ | ✅ | ✅ |
| DNS Records CRUD (A, AAAA, CNAME, PTR, MX, TXT, NS, SOA, SRV) | ✅ | ✅ | ✅ |
| DDNS Zones | ✅ | ✅ | ✅ |
| DDNS Keys (TSIG) | ✅ | ✅ | ✅ |
| Export BIND zone file | ✅ | ✅ | ✅ |
| Wyszukiwanie DNS | ✅ | ✅ | ✅ |
| Sugestie z IPAM | ✅ | ✅ | ✅ |
| **DNS History** (msc_dns_history) | ✅ | ⚠️ (AuditLog) | ⚠️ |
| **DDNS Domain Type** (msc_ddnsDomainType) | ✅ | ❌ | ❌ |
| **Hostname CNAME History** | ✅ | ❌ | ❌ |

### 1.3 DHCP — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| DHCP Server CRUD | ✅ | ✅ | ✅ |
| Failover (primary/secondary, MCLT, split) | ✅ | ✅ | ✅ |
| Shared Networks | ✅ | ✅ | ✅ |
| Parameter Sets | ✅ | ✅ | ✅ |
| Parameters & Options | ✅ | ✅ | ✅ |
| SubOptions | ✅ | ✅ | ✅ |
| Export ISC dhcpd.conf | ✅ | ✅ | ✅ |
| DDNS w eksporcie | ✅ | ✅ | ✅ |
| **DHCP Export Classes** (msc_dhcpexportClasses) | ✅ | ❌ | ❌ |
| **Failover Classes** (msc_failoverClasses) | ✅ | ❌ | ❌ |
| **DHCP Keys** (msc_dhcpKeys — osobne od DDNS) | ✅ | ❌ | ❌ |
| **DHCP Server Renamed history** | ✅ | ❌ | ❌ |
| **DHCP Export History** | ✅ | ⚠️ (AuditLog) | ⚠️ |
| **ParameterSet History** | ✅ | ⚠️ (AuditLog) | ⚠️ |

### 1.4 Devices — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| Device CRUD z hierarchią | ✅ | ✅ | ✅ |
| DeviceInterface (ipmade) CRUD | ✅ | ✅ | ✅ |
| MAC Address management | ✅ | ✅ | ✅ |
| Hostname management | ✅ | ✅ | ✅ |
| Device Types | ✅ | ✅ | ✅ |
| DDI integration (IP + DNS + DHCP) | ✅ | ✅ | ✅ |
| **Device Templates** (msc_DeviceTemplate) | ✅ | ❌ | ❌ |
| **Device Authentication** (msc_devauth) | ✅ | ❌ | ❌ |
| **Device Transfer** (msc_device_transfer) | ✅ | ❌ | ❌ |
| **Device History** (dedykowane tabele) | ✅ | ⚠️ (AuditLog) | ⚠️ |
| **IpMade History** (msc_ipmade_history) | ✅ | ⚠️ (AuditLog) | ⚠️ |
| **IpMade Transfer** (msc_ipmade_transfer) | ✅ | ❌ | ❌ |

### 1.5 VLAN — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| VLAN CRUD | ✅ | ✅ | ✅ |
| VLAN Types | ✅ | ✅ | ✅ |
| VLAN Services | ✅ | ✅ | ✅ |
| VLAN ↔ Zone ↔ IpBand | ✅ | ✅ | ✅ |
| **VLAN Location** (msc_vlan_location) | ✅ | ❌ | ❌ |
| **VLAN Person** (msc_vlan_person) — osoba odpowiedzialna | ✅ | ❌ | ❌ |
| **VLAN Distribution Block** (msc_vlanDistributionblock) | ✅ | ❌ | ❌ |
| **VTP Domain** (msc_vtpDomain) | ✅ | ❌ | ❌ |
| **Datacenter AVZ** (msc_datacenterAVZ) | ✅ | ❌ | ❌ |
| **Datacenter Area** (msc_datacenterArea) | ✅ | ❌ | ❌ |
| **ACL ↔ VLAN mapping** (msc_aclVLan) | ✅ | ⚠️ (ACL Rule ma vlanId) | ⚠️ |

### 1.6 ACL — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| ACL Rules CRUD | ✅ | ✅ | ✅ |
| ACL Names | ✅ | ✅ | ✅ |
| ACL Policies (Permit/Deny) | ✅ | ✅ | ✅ |
| **ACL ↔ VLAN History** | ✅ | ❌ | ❌ |

### 1.7 Organizacja & Admin — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| Node (drzewko) CRUD | ✅ | ✅ | ✅ |
| Customer/Mandant CRUD | ✅ | ✅ | ✅ |
| RBAC (roles, permissions) | ✅ | ✅ | ✅ |
| User-Node-Role mapping | ✅ | ✅ | ✅ |
| Audit Log | ✅ | ✅ | ✅ |
| JWT Auth | — (Windows/LDAP) | ✅ | 🔵 |
| **User Groups** (msc_usergroup) | ✅ | ❌ | ❌ |
| **User Group ↔ Node ↔ Role** | ✅ | ❌ | ❌ |
| **Contact/Person** (msc_contact, msc_persons) | ✅ | ❌ | ❌ |
| **Person Groups** (msc_persongroup) | ✅ | ❌ | ❌ |
| **Admin Areas** (msc_adminarea) | ✅ | ❌ | ❌ |
| **Session tracking** (msc_session) | ✅ | ❌ | ❌ |
| **Error Log UI** (msc_ErrorLog) | ✅ | ❌ | ❌ |
| **User Ticker** (msc_user_ticker) — komunikaty | ✅ | ❌ | ❌ |
| **Application/Portal config** | ✅ | ❌ | ❌ |
| **User-Node-Role ↔ Mandant** | ✅ | ❌ | ❌ |

### 1.8 Import — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| Import urządzeń (CSV) | ✅ | ✅ | ✅ |
| Import sieci (CSV) | ✅ | ✅ | ✅ |
| Walidacja i raport | ✅ | ✅ | ✅ |
| **Import ACL/VLAN** (msc_importACLVLan) | ✅ | ❌ | ❌ |
| **Import Parameter Sets** (msc_importParamOptSets) | ✅ | ❌ | ❌ |

### 1.9 Scheduling — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| Scheduled Tasks CRUD | ✅ | ✅ | ✅ |
| Manual Run | ✅ | ✅ | ✅ |
| Task types (DHCP/DNS/IP Utilization) | ✅ | ✅ | ✅ |
| **IHostedService (background)** | ✅ (GTScheduling console) | ❌ (manual only) | ❌ |
| **Auto-diff task** | ✅ | ❌ | ❌ |

### 1.10 Settings (RADIUS, ProfitCenter, ConnTemplates) — ✅ zrobione

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| RADIUS Mappings CRUD | ✅ | ✅ | ✅ |
| Profit Centers CRUD | ✅ | ✅ | ✅ |
| Connectivity Templates CRUD | ✅ | ✅ | ✅ |
| **Network Environment** (msc_msod_NetworkEnvironment) | ✅ | ❌ | ❌ |
| **NEnv ↔ IPRange mapping** | ✅ | ❌ | ❌ |
| **NEnv ↔ ConnTemplate mapping** | ✅ | ❌ | ❌ |
| **IPBand Purposes** (msc_msod_IPBandPurposes) | ✅ | ❌ | ❌ |
| **Zone ↔ RADIUS mapping** (msc_zone_radius_mapping) | ✅ | ❌ | ❌ |

### 1.11 Integracje zewnętrzne — ❌ brak

| Funkcjonalność | Oryginał | DDI | Status |
|---|---|---|---|
| **WiFi4Mobile** (msc_wifi4Mobile_VIA) | ✅ | ❌ | ❌ |
| **Softguard MAC/IP** (msc_softguard_macip) | ✅ | ❌ | ❌ |
| **FITS Export** | ✅ (SP) | ❌ | ❌ |
| **RADIUS Export** (SP_EXPORT_radius_metadb_devices) | ✅ | ❌ | ❌ |
| **CSED/SNOW Sync** | ✅ (SP) | ❌ | ❌ |
| **Account Creation Engine** | ✅ | ❌ | ❌ |

---

## 2. Podsumowanie ilościowe

| Kategoria | Oryginał | DDI | Pokrycie |
|---|---|---|---|
| Tabele bazy | ~218 | ~40 | ~18% (ale dużo to tabele historii) |
| Stored Procedures | ~360 | 0 (logika w C#) | n/a (inne podejście) |
| Web Services (ASMX) | ~30+ | 0 (REST API) | n/a (inne podejście) |
| REST Endpoints | — | ~100+ | 🔵 |
| Kontrolery API | — | 30+ | 🔵 |
| Strony frontend | ~20+ (Silverlight/WebForms) | 11 (React) | ~55% |
| Moduły główne | 13 | 13 | **100%** |

---

## 3. Co jest ZROBIONE (✅)

Wszystkie **13 głównych modułów** biznesowych są zaimplementowane:

1. ✅ **IPAM** — pełny CRUD, drzewko, alokacja IP, split/join, IPv6, wyszukiwanie
2. ✅ **DNS** — domeny, rekordy (9 typów), DDNS zones/keys, eksport BIND, wyszukiwanie
3. ✅ **DHCP** — serwery, failover, shared networks, parameter sets, eksport ISC dhcpd
4. ✅ **Devices** — hierarchia, interfejsy, MAC, hostname, DDI integration
5. ✅ **VLAN** — CRUD z types/services, powiązanie z subnet/zone
6. ✅ **ACL** — rules, names, policies
7. ✅ **Organizacja** — Nodes (drzewko), Customers, RBAC (23 permissions), Audit Log
8. ✅ **Import** — CSV (devices, networks) z walidacją
9. ✅ **Scheduling** — zadania z cron, manual run
10. ✅ **RADIUS Mappings** — CRUD
11. ✅ **Profit Centers** — CRUD
12. ✅ **Connectivity Templates** — CRUD
13. ✅ **Dashboard** — statystyki, globalne wyszukiwanie

---

## 4. Co ZOSTAŁO do zrobienia

### 4.1 Poprawki jakości (priorytet WYSOKI) ⚠️

Bezpośrednio z TODO.md sekcja 3:

| # | Zadanie | Opis |
|---|---|---|
| 1 | Audit endpoint paginacja | Endpoint zwraca listę zamiast obiektu z `totalCount`, `page`, `pageSize` |
| 2 | DNS Domains API — pole `domain` | Frontend może mieć problem z wyświetlaniem (`domain` vs `name`) |
| 3 | Circular reference JSON | DnsDomain → Customer → DnsDomains → null — użyć DTO |
| 4 | IPAM search test | Przetestować po załadowaniu seed data |
| 5 | Global search test | Przetestować po załadowaniu seed data |
| 6 | Frontend rendering test | Sprawdzić czy wszystkie 11 stron poprawnie renderuje |

### 4.2 Brakujące funkcjonalności z oryginału (priorytet ŚREDNI)

| # | Funkcjonalność | Oryginalne tabele | Opis |
|---|---|---|---|
| 1 | **Network Environment** | msc_msod_NetworkEnvironment, msc_msod_NEnvIPRange, msc_msod_NEnvCTmp | Środowiska sieciowe (DEV/staging/prod) z mapowaniem do IP range i connectivity templates |
| 2 | **User Groups** | msc_usergroup, msc_usergroup_user, msc_usergroup_node_role | Grupowanie użytkowników z przypisaniem ról per-node (jak w oryginale) |
| 3 | **Contact/Person** | msc_contact, msc_persons, msc_persongroup | Zarządzanie kontaktami i osobami powiązanymi z urządzeniami/VLAN |
| 4 | **Device Templates** | msc_DeviceTemplate | Szablony urządzeń do szybkiego tworzenia z predefiniowanymi parametrami |
| 5 | **VLAN Location/Person** | msc_vlan_location, msc_vlan_person | Lokalizacja VLAN i osoba odpowiedzialna |
| 6 | **VTP Domain** | msc_vtpDomain | Domeny VTP (VLAN Trunking Protocol) |
| 7 | **Datacenter AVZ/Area** | msc_datacenterAVZ, msc_datacenterArea | Strefy/obszary datacenter z powiązaniem do VLAN |
| 8 | **VLAN Distribution Block** | msc_vlanDistributionblock | Bloki dystrybucji VLAN |
| 9 | **Admin Areas** | msc_adminarea | Strefy administracyjne |
| 10 | **DHCP Classes** | msc_dhcpexportClasses, msc_failoverClasses | Klasy DHCP w eksporcie i failover |
| 11 | **IP Move Request** | msc_ipaddress_moverequest | Workflow przenoszenia IP między zakresami |
| 12 | **Transfer tables** | msc_IPBand_transfer, msc_device_transfer, msc_ipmade_transfer, msc_iprange_transfer | Mechanizm transferu zasobów między node'ami |
| 13 | **Session tracking** | msc_session | Historia sesji użytkowników |
| 14 | **Error Log UI** | msc_ErrorLog | Przeglądanie błędów systemowych w panelu admin |
| 15 | **User Ticker** | msc_user_ticker | Komunikaty/powiadomienia dla użytkowników |
| 16 | **Zone ↔ RADIUS mapping** | msc_zone_radius_mapping | Powiązanie stref z mapowaniami RADIUS (osobna tabela junction) |
| 17 | **IPBand Purposes** | msc_msod_IPBandPurposes | Przeznaczenie subnetów (w kontekście MsoD) |
| 18 | **DDNS Domain Type** | msc_ddnsDomainType | Typy domen DDNS |

### 4.3 Brakujące integracje (priorytet NISKI — specyficzne dla środowiska)

| # | Integracja | Opis |
|---|---|---|
| 1 | WiFi4Mobile | Integracja z systemem WiFi4Mobile (VIA) |
| 2 | Softguard | Mapowanie MAC/IP dla Softguard |
| 3 | FITS Export | Eksport danych do systemu FITS |
| 4 | RADIUS Export | Eksport urządzeń do RADIUS metadb |
| 5 | CSED/SNOW Sync | Synchronizacja z ServiceNow/CSED |
| 6 | Account Creation Engine | Automatyczne tworzenie kont |
| 7 | Auto-diff (provisioning) | Automatyczne wykrywanie zmian i provisioning |

### 4.4 Ulepszenia techniczne (priorytet NISKI)

| # | Ulepszenie | Opis |
|---|---|---|
| 1 | IHostedService | Background service dla schedulera (zamiast manual Run) |
| 2 | Export CSV/Excel | Eksport list urządzeń, IP, DNS records |
| 3 | Bulk operations | Masowe przypisywanie IP, usuwanie rekordów DNS |
| 4 | Device Authentication | msc_devauth — uwierzytelnianie urządzeń |

---

## 5. Rekomendowana kolejność dalszych prac

### Krok 1: Poprawki jakości (sekcja 4.1)
Naprawić 6 znanych problemów z TODO.md — to blokuje normalne użytkowanie.

### Krok 2: Network Environment (sekcja 4.2 #1)
Moduł MsoD (Network Environment + powiązania z ConnectivityTemplate i IPRange) — ważny element oryginalnej aplikacji.

### Krok 3: User Groups (sekcja 4.2 #2)
Grupowanie użytkowników — upraszcza zarządzanie uprawnieniami.

### Krok 4: Contact/Person (sekcja 4.2 #3)
Zarządzanie kontaktami — powiązane z urządzeniami i VLAN.

### Krok 5: Device Templates (sekcja 4.2 #4)
Szablony urządzeń — przyspieszają tworzenie nowych urządzeń.

### Krok 6: VLAN rozszerzenia (sekcja 4.2 #5-8)
Location, Person, VTP Domain, Datacenter AVZ/Area, Distribution Block.

### Krok 7: Pozostałe (sekcja 4.2 #9-18 + sekcja 4.3-4.4)
Według potrzeb i priorytetów biznesowych.

---

## 6. Architektura — co się zmieniło

| Aspekt | Oryginał | DDI |
|---|---|---|
| Historia zmian | Dedykowane tabele *_history (~50 tabel) | Uniwersalny AuditLog (1 tabela, JSON oldValues/newValues) |
| Logika biznesowa | ~360 stored procedures | C# Services (IpamService, DnsService, DhcpService, DeviceService) |
| Interfejs | Silverlight + WebForms + PHP(CNSWeb) | React 18 SPA + TailwindCSS |
| API | SOAP/ASMX Web Services | REST API (ASP.NET Core 8) |
| Auth | Windows Auth / LDAP | JWT tokens |
| Deployment | IIS on-premise | Docker Compose |
| ORM | Typed DataSets + TableAdapters | Entity Framework Core 8 |

**Uwaga:** Podejście z jedną tabelą AuditLog vs dedykowane tabele historii jest świadome uproszczenie. AuditLog pokrywa te same potrzeby (kto, co, kiedy zmienił), ale nie pozwala na łatwe "rollback" do poprzedniej wersji encji. Jeśli rollback jest potrzebny, trzeba dodać dedykowane tabele historii.
