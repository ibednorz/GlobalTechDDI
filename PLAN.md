# GlobalTech DDI — Plan migracji

## Stack docelowy
| Warstwa | Technologia |
|---|---|
| Frontend | React 18 + TypeScript + Vite + TailwindCSS |
| Backend | ASP.NET Core 8 Web API (REST) |
| ORM | Entity Framework Core 8 |
| Baza | SQL Server 2022 (Docker) |
| Auth | JWT |
| Infra | Docker Compose |

## Status faz

### Faza 1 — Fundament ✅ DONE
- Docker Compose (SQL Server + API + React)
- Schemat bazy z EF Core (~20 encji)
- JWT autentykacja (login/register, user seed)
- Podstawowy layout UI (sidebar IPAM/DNS/DHCP, routing)
- Swagger UI
- 8 kontrolerów REST API
- Kontenery: `docker compose up -d`
- Login: `admin` / `admin123`

---

### Faza 2 — IPAM (rdzeń systemu) ✅ DONE

**Backend:**
- [x] Seed data — załadować przykładowe dane (Networks, IpBands, IpRanges, RoutingDomains, Zones) z `scripts/seed.sql`
- [x] Walidacja IP/CIDR — klasa `IpHelper` do parsowania, normalizacji, walidacji adresów IPv4/IPv6
- [x] Kontrola nakładania zakresów IP (overlapping ranges) — logika z oryginalnego `CheckIPRange`
- [x] Licznik wolnych IP w zakresie — auto-aktualizacja `IpCountFree`
- [x] Endpoint: `GET /api/ipam/tree` — hierarchia RoutingDomain → Network → IpBand → IpRange
- [x] Endpoint: `POST /api/ipranges/{id}/allocate` — alokacja następnego wolnego IP z zakresu
- [x] Endpoint: `POST /api/ipranges/{id}/split` — podział zakresu na dwa
- [x] Endpoint: `POST /api/ipranges/join` — łączenie dwóch zakresów
- [x] Obsługa IPv6 (dual stack) — normalizacja, walidacja
- [x] Endpoint: `GET /api/ipam/search?q=` — globalne wyszukiwanie IPAM

**Frontend:**
- [x] Drzewko nawigacyjne sieci (RoutingDomain → Network → Band → Range) z rozwijaniem
- [x] Panel szczegółów wybranego elementu
- [x] Formularz tworzenia/edycji Network
- [x] Formularz tworzenia/edycji IpBand (subnet) z auto-kalkulacją gateway/broadcast
- [x] Formularz tworzenia/edycji IpRange
- [x] Widok listy IP adresów w zakresie (z oznaczeniem zajętych/wolnych)
- [x] Wyszukiwarka globalna IP (po adresie, hostname, MAC)
- [x] Akcje: split range, join ranges, allocate IP

---

### Faza 3 — DNS ✅ DONE

**Backend:**
- [x] Pełny CRUD domen DNS z walidacją unikalności (domain + customer)
- [x] CRUD rekordów DNS (A, AAAA, PTR, CNAME, MX, TXT, NS, SRV, SOA)
- [x] Walidacja rekordów — format wartości zależny od typu (IP dla A, FQDN dla CNAME, itp.)
- [x] Auto-generacja rekordów PTR dla reverse zones
- [x] DDNS Zones — CRUD z powiązaniem do forward domain i kluczy
- [x] DDNS Keys — CRUD z walidacją algorytmu i unikalności nazwy
- [x] Endpoint: `GET /api/dns/export/{domainId}` — eksport strefy w formacie BIND zone file
- [x] Endpoint: `GET /api/dns/search?q=` — globalne wyszukiwanie po rekordach DNS
- [x] Powiązanie DNS z IPAM — automatyczne sugestie rekordów na podstawie przypisań IP

**Frontend:**
- [x] Lista domen z filtrowaniem po kliencie i wyszukiwaniem
- [x] Widok szczegółów domeny z tabelą rekordów
- [x] Formularz dodawania/edycji rekordów DNS (dynamiczny wg typu)
- [x] Widok DDNS Zones z przypisanymi kluczami
- [x] Zarządzanie DDNS Keys (tworzenie, usuwanie z walidacją zależności)
- [x] Eksport strefy DNS (przycisk download zone file)
- [x] Wizualizacja: mapowanie IP ↔ hostname ↔ domena

---

### Faza 4 — DHCP ✅ DONE

**Backend:**
- [x] DHCP Server CRUD z powiązaniem do Node/Customer
- [x] Shared Network CRUD z przypisaniem do failover
- [x] Failover CRUD (primary/secondary server, parametry: MCLT, split ratio, max response delay, port, peer port, auto-partner-down, LB max seconds)
- [x] DHCP Parameter Sets — CRUD + przypisywanie do subnet/export/device interface (junction tables: DhcpServerParameterSet, DhcpFailoverParameterSet, DhcpIpBandParameterSet, DhcpExportParameterSet)
- [x] DHCP Parameters CRUD (lease time, DNS suffix, authoritative, log-facility, itp.)
- [x] DHCP Options CRUD (routers, bootfile, domain-name, ntp-servers, itp.)
- [x] DHCP SubOptions (opcje na poziomie klasy)
- [x] DHCP Export — CRUD + przypisywanie parameter sets i zones
- [x] Endpoint: `GET /api/dhcp/export/{serverId}` — generowanie konfiguracji ISC dhcpd
- [x] Endpoint: `GET /api/dhcp/scopes/{serverId}` — lista scope'ów (IpBands) przypisanych do serwera
- [x] Endpoint: `GET /api/dhcp/tree` — hierarchia Server → SharedNetwork → Subnet → Scope
- [x] Powiązanie DHCP z IPAM — IpBand.DhcpMainServer/BackupServer, SharedNetwork, Failover, DhcpLeaseTime/Renewal/Rebinding
- [x] Powiązanie DHCP z DNS — DDNS zones/keys na eksporcie (DdnsKey w konfiguracji)
- [x] Seed data — DHCP servers, failovers, shared networks, parameters, options, parameter sets

**Frontend:**
- [x] Tabbed interface: Servers | Failovers | Shared Networks | Parameter Sets | Exports
- [x] Panel konfiguracji serwera DHCP (lista, szczegóły, scopy/subnety)
- [x] Formularz Shared Network (+ przypisanie failover, podgląd subnetów)
- [x] Formularz Failover (primary/secondary, MCLT, split, port, peer port, max response delay, LB)
- [x] Zarządzanie Parameter Sets (tworzenie, przypisywanie params/options, podgląd)
- [x] Tworzenie nowych DHCP Parameters i Options
- [x] Konfiguracja eksportu DHCP (format ISC/Kea/Windows, DDNS ustawienia)
- [x] Podgląd wygenerowanej konfiguracji dhcpd.conf (ciemny terminal, download)

---

### Faza 5 — Urządzenia & integracja DDI ✅ DONE

**Backend:**
- [x] Device CRUD z hierarchią (parent/child), typem, lokalizacją
- [x] DeviceInterface (ipmade) CRUD — powiązanie Device ↔ MAC ↔ IP ↔ Hostname ↔ Zone
- [x] MacAddress CRUD z walidacją formatu
- [x] Hostname CRUD z powiązaniem do DnsDomain (auto-tworzenie rekordu A)
- [x] Endpoint: `GET /api/devices/{id}/interfaces` — interfejsy urządzenia z pełnym kontekstem DDI
- [x] Endpoint: `POST /api/devices/{id}/interfaces` — dodanie interfejsu z auto-alokacją IP + DNS + DHCP
- [x] Endpoint: `GET /api/search/global?q=` — globalne wyszukiwanie po IP, MAC, hostname, device label
- [x] Endpoint: `GET /api/dashboard` — statystyki: urządzenia, IP, DNS, DHCP, MAC, hostnames
- [x] Walidacja MAC (format XX:XX:XX:XX:XX:XX, normalizacja, duplikaty)
- [x] Auto-rejestracja IP przy przypisaniu do interfejsu
- [x] Seed data — 15 urządzeń, 13 MAC, 13 hostnames, 15 IP, 13 interfejsów
- [x] Dodatkowe endpointy: `GET /api/nodes`, `GET /api/customers`, `GET /api/zones`, `GET /api/device-types`

**Frontend:**
- [x] Lista urządzeń z filtrowaniem po typie, lokalizacji, nazwie
- [x] Widok szczegółów urządzenia z listą interfejsów
- [x] Formularz dodawania urządzenia (typ, lokalizacja, node, parent)
- [x] Formularz dodawania interfejsu — wybór IP z wolnych, wpisanie MAC, hostname, domena DNS, zone, customer
- [x] Widok powiązań DDI dla urządzenia (podsumowanie: IP, DNS FQDN, DHCP scope)
- [x] Globalna wyszukiwarka (pasek u góry) — szuka po IP, MAC, hostname, device label, DNS records
- [x] Dashboard podsumowujący: ile urządzeń, interfejsów, IP wolnych/zajętych, domen DNS, rekordów, DHCP serwerów, MAC, hostnames

---

### Faza 6 — Organizacja, uprawnienia & audit ✅ DONE

**Backend:**
- [x] Node (drzewko organizacyjne) — CRUD z hierarchią parent/child
- [x] Customer/Mandant CRUD z przypisaniem do node'ów
- [x] Role-based access control (RBAC): role (23 granularne uprawnienia jak oryginał), user-node-role mapping
- [x] Endpoint: `GET /api/admin/nodes/tree` — drzewko organizacyjne
- [x] Uprawnienia per-node — user-node-role z hierarchią (Admin/Operator/Viewer + custom roles)
- [x] Audit trail — tabela AuditLog (entityType, entityId, operation, oldValues, newValues, changedProperties, userId, username, timestamp)
- [x] Automatyczne logowanie zmian w encjach IPAM/DNS/DHCP/Device/Node/Customer/User/Role
- [x] Endpoint: `GET /api/admin/audit?entity=Network&entityId=5&userId=1&operation=Update&from=&to=&page=1` — historia zmian z paginacją
- [x] Soft-delete z filtrami — Node dodany do query filters (łącznie 18 encji z filtrami)
- [x] Multi-tenancy — Customer powiązany z Node'ami, wszystkie encje linkowane do Customer
- [x] JWT token zawiera role użytkownika (claims)
- [x] Endpoint: `GET /api/auth/me` — informacje o zalogowanym użytkowniku + role
- [x] Seeded roles: Admin (full), Operator (CRUD bez administracji), Viewer (readonly)

**Frontend:**
- [x] Drzewko organizacyjne (Nodes) z rozwijaniem, tworzeniem, edycją, usuwaniem
- [x] Zarządzanie klientami/mandantami (CRUD z wyszukiwaniem, eksport flags)
- [x] Panel administracyjny: użytkownicy (lista, aktywacja/deaktywacja, reset hasła), role, przypisania user-node-role
- [x] Widok historii zmian (audit log) z filtrowaniem po encji, operacji, dacie + paginacja + rozwijane szczegóły
- [x] Zakładka Admin w sidebar (⚙️) z 4 tabami: Nodes | Customers | Users & Roles | Audit Log

---

## Architektura (oryginał → nowy)

| Oryginał | Nowy stack |
|---|---|
| SOAP/ASMX Web Services | REST API (ASP.NET Core) |
| Silverlight + ASP.NET Web Forms | React SPA + TailwindCSS |
| Typed DataSets + TableAdapters | EF Core + DTO |
| Stored Procedures (logika) | C# business logic (Services) |
| Windows Auth / LDAP | JWT tokens |
| IIS | Docker + Kestrel |
| SQL Server (on-premise) | SQL Server 2022 (Docker) |
| PHP/Yii (CNSWeb) | Wchłonięte do React SPA |

## Kluczowe encje (odwzorowanie oryginał → nowy)

| Oryginalna tabela | Nowa encja |
|---|---|
| msc_routingdomain | RoutingDomain |
| msc_network | Network |
| msc_IPBand | IpBand |
| msc_iprange | IpRange |
| msc_ipaddress | IpAddress |
| msc_zone | Zone |
| msc_dns | DnsDomain |
| msc_dns_ip | DnsRecord |
| msc_dns_recordtyp | DnsRecordType |
| msc_ddnsZone | DdnsZone |
| msc_ddnsKeys | DdnsKey |
| msc_dhcpServer | DhcpServer |
| msc_failover | DhcpFailover |
| msc_sharednetwork | SharedNetwork |
| msc_device | Device |
| msc_ipmade | DeviceInterface |
| msc_macaddress | MacAddress |
| msc_hostname | Hostname |
| msc_node | Node |
| msc_customer | Customer |
| msc_type | DeviceType |
| msc_iprange_type | IpRangeType |
| msc_user | AppUser |

## Uruchamianie

```bash
cd /c/d/GlobalTechDDI
docker compose up -d

# Frontend: http://localhost:5173
# API/Swagger: http://localhost:8080/swagger
# Login: admin / admin123
```

## Seed data

Po uruchomieniu, załaduj przykładowe dane:
```bash
docker exec -i globaltechddi-db-1 /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "GlobalTech_DDI_2024!" -C -d GlobalTechDDI \
  -i /dev/stdin < scripts/seed.sql
```
