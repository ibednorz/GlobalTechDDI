# GlobalTech DDI — Co dalej

## Status: Faza 1 (seed) + Faza 2 (brakujace moduly) — UKONCZONE

---

## 1. Naprawa seed data (UKONCZONE)

- [x] Wyczysc baze (docker compose down -v && docker compose up -d)
- [x] Napraw seed.sql — usun konflikty z istniejacymi danymi
- [x] Dodaj auto-ladowanie seed.sql w Program.cs
- [x] Zweryfikuj po zaladowaniu

---

## 2. Brakujace moduly z oryginalnego GlobalTech (UKONCZONE)

### 2a. VLAN Management — DONE
- [x] Model: Vlan (id, name, number, description, zone, node, customer, type, service)
- [x] Modele ref: VlanType, VlanService (z seed data)
- [x] CRUD API: GET/POST/PUT/DELETE /api/vlans, /api/vlan-types, /api/vlan-services
- [x] Powiazanie Vlan ↔ Zone ↔ IpBand (subnet w VLANie)
- [x] Frontend: zakladka VLAN w sidebar, lista z filtrowaniem, szczegoly z subnets, formularz CRUD

### 2b. Import danych — DONE
- [x] Model: ImportJob (id, type, filename, status, successCount, errorCount)
- [x] Endpoint: POST /api/import/devices — import urzadzen z CSV (semicolon-delimited)
- [x] Endpoint: POST /api/import/networks — import sieci z CSV
- [x] Walidacja i raport bledow (ile zaimportowano, ile odrzucono)
- [x] Frontend: strona Import z drag-and-drop, podglad, historia importow

### 2c. Scheduling / automatyczny eksport — DONE
- [x] Model: ScheduledTask (id, name, taskType, cronExpression, enabled, lastRun, nextRun, status, config)
- [x] CRUD API: /api/scheduled-tasks + POST /api/scheduled-tasks/{id}/run
- [x] Typy zadan: DhcpExport, DnsExport, IpUtilization
- [x] Frontend: lista zadan, formularz tworzenia, przycisk Run Now

### 2d. ACL Management — DONE
- [x] Modele: AclName, AclPolicy, AclRule (z powiazaniem do Vlan)
- [x] CRUD API: /api/acl-rules, /api/acl-names, /api/acl-policies
- [x] Seed: Permit/Deny policies
- [x] Frontend: osobna zakladka ACL w sidebar, filtrowanie po VLAN, CRUD

### 2e. RADIUS Mapping — DONE
- [x] Model: RadiusMapping (zone, radiusZone, defaultVlanName, priority)
- [x] CRUD API: /api/radius-mappings
- [x] Frontend: zakladka w Settings (RADIUS Mappings)

### 2f. Profit Center / rozliczenia — DONE
- [x] Model: ProfitCenter (id, code, name, abbreviation, customer)
- [x] CRUD API: /api/profit-centers
- [x] Frontend: zakladka w Settings (Profit Centers)

### 2g. Connectivity Templates — DONE
- [x] Model: ConnectivityTemplate (id, name, description, templateConfig, customer)
- [x] CRUD API: /api/connectivity-templates
- [x] Frontend: zakladka w Settings (Connectivity Templates)

---

## 3. Poprawki jakosci i UX

- [ ] Audit endpoint — zwraca liste zamiast obiektu z paginacja (brak totalCount, page, pageSize w response)
- [ ] DNS Domains API — pole `domain` nie `name` (frontend moze miec problem z wyswietlaniem)
- [ ] Circular reference w JSON (DnsDomain → Customer → DnsDomains → null) — uzyc DTO zamiast zwracac pelne encje
- [ ] IPAM search — przetestowac po zaladowaniu seed data
- [ ] Global search — przetestowac po zaladowaniu seed data
- [ ] Sprawdzic czy frontend poprawnie renderuje wszystkie strony (IPAM, DNS, DHCP, Devices, Admin, VLAN, ACL, Import, Scheduling, Settings)

---

## 4. Opcjonalne ulepszenia

- [ ] Admin Areas (msc_adminarea) — strefy administracyjne
- [ ] Network Environment (DEV/staging/prod) — srodowiska sieciowe
- [ ] Session tracking — historia sesji uzytkownikow
- [ ] Error log UI — przegladanie bledow systemowych w panelu admin
- [ ] Export do CSV/Excel — listy urzadzen, IP, DNS records
- [ ] Bulk operations — masowe przypisywanie IP, usuwanie rekordow DNS
- [ ] IHostedService — prawdziwy background service dla schedulera (obecnie manual Run)

---

## Kolejnosc realizacji (sugerowana)

1. ~~**Seed data**~~ DONE
2. ~~**Brakujace moduly**~~ DONE (VLAN, Import, Scheduling, ACL, RADIUS, ProfitCenter, ConnectivityTemplates)
3. **Poprawki jakosci** — audit paginacja, DTO, testy
4. **Opcjonalne ulepszenia** — wg potrzeb
