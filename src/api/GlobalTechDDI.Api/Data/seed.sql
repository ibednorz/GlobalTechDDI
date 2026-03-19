SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
-- Seed data for GlobalTech DDI MVP
-- Run after EF Core migrations create the tables

-- Customers
SET IDENTITY_INSERT Customers ON;
INSERT INTO Customers (Id, Name, KdIdent, RadiusExport, DnsExport, DhcpExport) VALUES
(1, 'Siemens AG', 'SIE001', 1, 1, 1),
(2, 'Siemens Energy', 'SIE002', 1, 1, 1),
(3, 'Siemens Healthineers', 'SIE003', 0, 1, 0);
SET IDENTITY_INSERT Customers OFF;

-- Nodes (organizational tree)
SET IDENTITY_INSERT Nodes ON;
INSERT INTO Nodes (Id, Name, ParentId, CustomerId, [External], Branch, Deleted) VALUES
(1, 'Global', NULL, 1, 0, 0, 0),
(2, 'EMEA', 1, 1, 0, 1, 0),
(3, 'Americas', 1, 1, 0, 1, 0),
(4, 'APAC', 1, 1, 0, 1, 0),
(5, 'Munich HQ', 2, 1, 0, 0, 0),
(6, 'Berlin Office', 2, 1, 0, 0, 0),
(7, 'New York Office', 3, 1, 0, 0, 0);
SET IDENTITY_INSERT Nodes OFF;

-- Routing Domains
SET IDENTITY_INSERT RoutingDomains ON;
INSERT INTO RoutingDomains (Id, Name, Description, NodeId, CustomerId) VALUES
(1, 'GLOBAL-RD', 'Global Routing Domain', 1, 1),
(2, 'EMEA-RD', 'EMEA Routing Domain', 2, 1),
(3, 'AMERICAS-RD', 'Americas Routing Domain', 3, 1),
(4, 'DMZ-RD', 'DMZ Routing Domain', 1, 1);
SET IDENTITY_INSERT RoutingDomains OFF;

-- Networks
SET IDENTITY_INSERT Networks ON;
INSERT INTO Networks (Id, IpAddress, Name, Description, RoutingDomainId, Cidr, BeginNorm, EndNorm, Deleted) VALUES
(1, '10.0.0.0', 'Corporate-Global', 'Global corporate network', 1, 8, 167772160, 184549375, 0),
(2, '10.10.0.0', 'EMEA-Core', 'EMEA core network', 2, 16, 168427520, 168493055, 0),
(3, '10.20.0.0', 'Americas-Core', 'Americas core network', 3, 16, 169082880, 169148415, 0),
(4, '172.16.0.0', 'DMZ-Network', 'DMZ perimeter', 4, 12, 2886729728, 2886795263, 0),
(5, '10.10.10.0', 'Munich-LAN', 'Munich office LAN', 2, 24, 168430080, 168430335, 0),
(6, '10.10.20.0', 'Berlin-LAN', 'Berlin office LAN', 2, 24, 168432640, 168432895, 0),
(7, '10.20.10.0', 'NewYork-LAN', 'New York office LAN', 3, 24, 169085440, 169085695, 0);
SET IDENTITY_INSERT Networks OFF;

-- Zones
SET IDENTITY_INSERT Zones ON;
INSERT INTO Zones (Id, Name, NodeId, CustomerId, Dns, Dhcp, DhcpExport, Deleted) VALUES
(1, 'VLAN100-Munich-Office', 5, 1, 1, 1, 1, 0),
(2, 'VLAN200-Munich-Server', 5, 1, 1, 1, 1, 0),
(3, 'VLAN100-Berlin-Office', 6, 1, 1, 1, 1, 0),
(4, 'VLAN100-NY-Office', 7, 1, 1, 1, 1, 0),
(5, 'VLAN999-DMZ', 1, 1, 1, 0, 0, 0);
SET IDENTITY_INSERT Zones OFF;

-- DHCP Servers (before IpBands due to FK)
SET IDENTITY_INSERT DhcpServers ON;
INSERT INTO DhcpServers (Id, Name, IpAddress, Description, NodeId, CustomerId, Deleted) VALUES
(1, 'dhcp-muc-01', '10.10.10.51', 'Munich primary DHCP', 5, 1, 0),
(2, 'dhcp-muc-02', '10.10.10.52', 'Munich backup DHCP', 5, 1, 0),
(3, 'dhcp-ber-01', '10.10.20.51', 'Berlin DHCP', 6, 1, 0),
(4, 'dhcp-ny-01', '10.20.10.51', 'New York DHCP', 7, 1, 0);
SET IDENTITY_INSERT DhcpServers OFF;

-- DDNS Keys (before IpBands due to FK)
SET IDENTITY_INSERT DdnsKeys ON;
INSERT INTO DdnsKeys (Id, Name, Algorithm, Secret, CustomerId, Deleted) VALUES
(1, 'ddns-key-emea', 'HMAC-MD5', 'c2llbWVuc19lbWVhX2RkbnNfa2V5X3NlY3JldA==', 1, 0),
(2, 'ddns-key-us', 'HMAC-SHA256', 'c2llbWVuc191c19kZG5zX2tleV9zZWNyZXQ=', 1, 0);
SET IDENTITY_INSERT DdnsKeys OFF;

-- IP Bands (Subnets) — with DHCP server assignments
SET IDENTITY_INSERT IpBands ON;
INSERT INTO IpBands (Id, IpAddress, NetworkId, Cidr, Gateway, Broadcast, IpCount, ZoneId, Vlan, Deleted,
  DhcpMainServerId, DhcpBackupServerId, DhcpLeaseTime, DhcpPriDns, DhcpSecDns, DhcpDnsSuffix, DdnsKeyId) VALUES
(1, '10.10.10.0', 5, 25, '10.10.10.1', '10.10.10.127', 126, 1, '100', 0,
  1, 2, 86400, '10.10.10.51', '10.10.10.52', 'emea.corp.siemens.net', 1),
(2, '10.10.10.128', 5, 25, '10.10.10.129', '10.10.10.255', 126, 2, '200', 0,
  1, 2, 43200, '10.10.10.51', '10.10.10.52', 'emea.corp.siemens.net', 1),
(3, '10.10.20.0', 6, 24, '10.10.20.1', '10.10.20.255', 254, 3, '100', 0,
  3, NULL, 86400, '10.10.20.51', NULL, 'emea.corp.siemens.net', 1),
(4, '10.20.10.0', 7, 24, '10.20.10.1', '10.20.10.255', 254, 4, '100', 0,
  4, NULL, 86400, '10.20.10.51', NULL, 'us.corp.siemens.net', 2),
(5, '172.16.0.0', 4, 24, '172.16.0.1', '172.16.0.255', 254, 5, '999', 0,
  NULL, NULL, NULL, NULL, NULL, NULL, NULL);
SET IDENTITY_INSERT IpBands OFF;

-- IP Ranges
SET IDENTITY_INSERT IpRanges ON;
INSERT INTO IpRanges (Id, [Begin], [End], BeginNorm, EndNorm, IpBandId, IpCount, IpCountFree, [Dynamic], TypeId, Deleted) VALUES
(1, '10.10.10.10', '10.10.10.50', 168430090, 168430130, 1, 41, 35, 1, 2, 0),
(2, '10.10.10.51', '10.10.10.100', 168430131, 168430180, 1, 50, 50, 0, 1, 0),
(3, '10.10.10.130', '10.10.10.200', 168430210, 168430280, 2, 71, 60, 0, 1, 0),
(4, '10.10.20.10', '10.10.20.100', 168432650, 168432740, 3, 91, 80, 1, 2, 0),
(5, '10.10.20.101', '10.10.20.200', 168432741, 168432840, 3, 100, 95, 0, 1, 0),
(6, '10.20.10.10', '10.20.10.100', 169085450, 169085540, 4, 91, 85, 1, 2, 0),
(7, '172.16.0.10', '172.16.0.50', 2886729738, 2886729778, 5, 41, 30, 0, 3, 0);
SET IDENTITY_INSERT IpRanges OFF;

-- DNS Domains
SET IDENTITY_INSERT DnsDomains ON;
INSERT INTO DnsDomains (Id, Domain, Details, CustomerId, IsDefault, IsIpv6, Deleted) VALUES
(1, 'corp.siemens.net', 'Corporate domain', 1, 1, 0, 0),
(2, 'emea.corp.siemens.net', 'EMEA subdomain', 1, 0, 0, 0),
(3, 'us.corp.siemens.net', 'US subdomain', 1, 0, 0, 0),
(4, 'dmz.siemens.net', 'DMZ domain', 1, 0, 0, 0),
(5, '10.10.10.in-addr.arpa', 'Reverse zone Munich', 1, 0, 0, 0);
SET IDENTITY_INSERT DnsDomains OFF;

-- DNS Records
SET IDENTITY_INSERT DnsRecords ON;
INSERT INTO DnsRecords (Id, Name, Value, DnsDomainId, RecordTypeId, Ttl, Deleted) VALUES
(1, 'dc01', '10.10.10.51', 2, 1, 3600, 0),
(2, 'dc02', '10.10.10.52', 2, 1, 3600, 0),
(3, 'mail', '10.10.10.53', 2, 1, 3600, 0),
(4, 'www', '172.16.0.10', 4, 1, 300, 0),
(5, 'api', '172.16.0.11', 4, 1, 300, 0),
(6, 'webmail', 'mail.emea.corp.siemens.net', 1, 3, 3600, 0),
(7, '51', 'dc01.emea.corp.siemens.net', 5, 4, 3600, 0),
(8, '52', 'dc02.emea.corp.siemens.net', 5, 4, 3600, 0),
(9, 'corp.siemens.net', 'mail.emea.corp.siemens.net', 1, 5, 3600, 0),
(10, 'fileserver', '10.10.10.130', 2, 1, 3600, 0),
(11, 'printserver', '10.10.10.131', 2, 1, 3600, 0),
(12, 'ns1', '10.10.10.51', 1, 7, 86400, 0),
(13, 'ns2', '10.10.10.52', 1, 7, 86400, 0),
(14, '@', '10 mail.emea.corp.siemens.net', 1, 5, 3600, 0),
(15, '@', 'v=spf1 include:siemens.net ~all', 1, 6, 3600, 0),
(16, '@', 'ns1.corp.siemens.net admin.corp.siemens.net 2024010101 3600 900 604800 86400', 1, 8, 86400, 0),
(17, 'vpn', '172.16.0.20', 4, 1, 300, 0),
(18, 'dc01-ny', '10.20.10.51', 3, 1, 3600, 0),
(19, 'dc02-ny', '10.20.10.52', 3, 1, 3600, 0),
(20, 'fileserver-ny', '10.20.10.60', 3, 1, 3600, 0);
SET IDENTITY_INSERT DnsRecords OFF;

-- DDNS Zones
SET IDENTITY_INSERT DdnsZones ON;
INSERT INTO DdnsZones (Id, CustomerId, IsReverseZone, ForwardDomainId, ReverseOctetA, ReverseOctetB, ReverseOctetC, UpdatesEnabled, KeyId, Ttl, DomainType, ExportEnabled, Deleted) VALUES
(1, 1, 0, 2, NULL, NULL, NULL, 1, 1, 3600, 'primary', 1, 0),
(2, 1, 1, NULL, '10', '10', '10', 1, 1, 3600, 'primary', 1, 0),
(3, 1, 0, 3, NULL, NULL, NULL, 1, 2, 3600, 'primary', 1, 0);
SET IDENTITY_INSERT DdnsZones OFF;

-- DHCP Failovers
SET IDENTITY_INSERT DhcpFailovers ON;
INSERT INTO DhcpFailovers (Id, Name, PrimaryServerId, SecondaryServerId, MaxResponseDelay, MaxUnackedUpdates, McltSeconds, SplitRatio, AutoPartnerDown, LoadBalanceMaxSeconds, Port, PeerPort, IsWindows, Deleted) VALUES
(1, 'muc-failover', 1, 2, 60, 10, 3600, 254, 300, 3, 647, 647, 0, 0);
SET IDENTITY_INSERT DhcpFailovers OFF;

-- Shared Networks
SET IDENTITY_INSERT SharedNetworks ON;
INSERT INTO SharedNetworks (Id, Name, Description, CustomerId, FailoverId, Deleted) VALUES
(1, 'Munich-Office-SN', 'Munich office shared network', 1, 1, 0),
(2, 'Berlin-Office-SN', 'Berlin office shared network', 1, NULL, 0);
SET IDENTITY_INSERT SharedNetworks OFF;

-- Assign shared networks to IP bands
UPDATE IpBands SET SharedNetworkId = 1, FailoverId = 1 WHERE Id IN (1, 2);
UPDATE IpBands SET SharedNetworkId = 2 WHERE Id = 3;

-- DHCP Parameters (ISC directives)
SET IDENTITY_INSERT DhcpParameters ON;
INSERT INTO DhcpParameters (Id, Name, Value, Description, MultiUsed) VALUES
(1, 'default-lease-time', '86400', 'Default lease time in seconds', 0),
(2, 'max-lease-time', '172800', 'Maximum lease time in seconds', 0),
(3, 'authoritative', '', 'Server is authoritative for this network', 0),
(4, 'log-facility', 'local7', 'Syslog facility', 0),
(5, 'ddns-update-style', 'interim', 'DDNS update style', 0),
(6, 'deny', 'unknown-clients', 'Deny unknown clients', 1),
(7, 'allow', 'known-clients', 'Allow known clients', 1),
(8, 'ping-check', 'true', 'Ping check before lease', 0);
SET IDENTITY_INSERT DhcpParameters OFF;

-- DHCP Options
SET IDENTITY_INSERT DhcpOptions ON;
INSERT INTO DhcpOptions (Id, Name, Code, Description, Type, IsUserDefined) VALUES
(1, 'routers', 3, 'Default gateway', 'ip-address', 0),
(2, 'domain-name-servers', 6, 'DNS servers', 'ip-address', 0),
(3, 'domain-name', 15, 'Domain name', 'text', 0),
(4, 'broadcast-address', 28, 'Broadcast address', 'ip-address', 0),
(5, 'ntp-servers', 42, 'NTP servers', 'ip-address', 0),
(6, 'netbios-name-servers', 44, 'WINS servers', 'ip-address', 0),
(7, 'netbios-node-type', 46, 'NetBIOS node type', 'uint8', 0),
(8, 'dhcp-server-identifier', 54, 'DHCP server identifier', 'ip-address', 0),
(9, 'bootfile-name', 67, 'Boot file name', 'text', 0),
(10, 'tftp-server-name', 66, 'TFTP server', 'text', 0);
SET IDENTITY_INSERT DhcpOptions OFF;

-- DHCP Parameter Sets
SET IDENTITY_INSERT DhcpParameterSets ON;
INSERT INTO DhcpParameterSets (Id, Name, Description, IsOptionSet, CustomerId, TypeId, Deleted) VALUES
(1, 'Global-Params', 'Global DHCP parameters', 0, NULL, 1, 0),
(2, 'Munich-Options', 'Munich office options', 1, 1, 2, 0),
(3, 'Berlin-Options', 'Berlin office options', 1, 1, 2, 0);
SET IDENTITY_INSERT DhcpParameterSets OFF;

-- Assign params to parameter set
SET IDENTITY_INSERT DhcpParameterSetParams ON;
INSERT INTO DhcpParameterSetParams (Id, ParameterSetId, ParameterId, Value) VALUES
(1, 1, 1, '86400'),
(2, 1, 2, '172800'),
(3, 1, 3, NULL),
(4, 1, 4, 'local7'),
(5, 1, 5, 'interim'),
(6, 1, 8, 'true');
SET IDENTITY_INSERT DhcpParameterSetParams OFF;

-- Assign options to option sets
SET IDENTITY_INSERT DhcpParameterSetOptions ON;
INSERT INTO DhcpParameterSetOptions (Id, ParameterSetId, OptionId, Value, Condition) VALUES
(1, 2, 2, '10.10.10.51, 10.10.10.52', NULL),
(2, 2, 3, 'emea.corp.siemens.net', NULL),
(3, 2, 5, '10.10.10.51', NULL),
(4, 3, 2, '10.10.20.51', NULL),
(5, 3, 3, 'emea.corp.siemens.net', NULL);
SET IDENTITY_INSERT DhcpParameterSetOptions OFF;

-- Assign parameter sets to server
INSERT INTO DhcpServerParameterSets (ServerId, ParameterSetId) VALUES (1, 1);

-- Assign option sets to subnets
INSERT INTO DhcpIpBandParameterSets (IpBandId, ParameterSetId) VALUES (1, 2), (2, 2), (3, 3);

-- DHCP Export config
SET IDENTITY_INSERT DhcpExports ON;
INSERT INTO DhcpExports (Id, Name, ExportFormat, OutputPath, DdnsUpdates, DoForwardUpdates, DoReverseUpdates, DdnsKeyId, Deleted) VALUES
(1, 'Munich-Export', 'ISC', '/etc/dhcp/dhcpd.conf', 1, 1, 1, 1, 0);
SET IDENTITY_INSERT DhcpExports OFF;

-- Link export to parameter sets
INSERT INTO DhcpExportParameterSets (ExportId, ParameterSetId) VALUES (1, 1);

-- Link DHCP servers to export config so DhcpExportTaskHandler can find them
UPDATE DhcpServers SET ExportId = 1 WHERE Id IN (1, 2, 3, 4);

-- ═══════════════════════════════════════════════════════════════════
-- Phase 5: Devices, Interfaces, MAC Addresses, Hostnames
-- ═══════════════════════════════════════════════════════════════════

-- Devices
SET IDENTITY_INSERT Devices ON;
INSERT INTO Devices (Id, Label, SerialNo, TypeId, NodeId, LocationId, ParentId, Deleted, Timestamp, Editor) VALUES
(1, 'rtr-muc-core-01', 'RTR-SN-001', 1, 5, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(2, 'sw-muc-dist-01', 'SW-SN-001', 2, 5, NULL, 1, 0, GETUTCDATE(), 'seed'),
(3, 'sw-muc-dist-02', 'SW-SN-002', 2, 5, NULL, 1, 0, GETUTCDATE(), 'seed'),
(4, 'srv-muc-dc01', 'SRV-SN-001', 3, 5, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(5, 'srv-muc-dc02', 'SRV-SN-002', 3, 5, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(6, 'fw-muc-ext-01', 'FW-SN-001', 5, 5, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(7, 'ap-muc-floor1-01', 'AP-SN-001', 4, 5, NULL, 2, 0, GETUTCDATE(), 'seed'),
(8, 'ap-muc-floor1-02', 'AP-SN-002', 4, 5, NULL, 2, 0, GETUTCDATE(), 'seed'),
(9, 'prn-muc-floor1', 'PRN-SN-001', 6, 5, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(10, 'ws-muc-admin01', 'WS-SN-001', 7, 5, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(11, 'rtr-ber-core-01', 'RTR-SN-002', 1, 6, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(12, 'srv-ber-dc01', 'SRV-SN-003', 3, 6, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(13, 'rtr-ny-core-01', 'RTR-SN-003', 1, 7, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(14, 'srv-ny-dc01', 'SRV-SN-004', 3, 7, NULL, NULL, 0, GETUTCDATE(), 'seed'),
(15, 'srv-ny-dc02', 'SRV-SN-005', 3, 7, NULL, NULL, 0, GETUTCDATE(), 'seed');
SET IDENTITY_INSERT Devices OFF;

-- MAC Addresses
SET IDENTITY_INSERT MacAddresses ON;
INSERT INTO MacAddresses (Id, Address, RegisteredBy, CustomerId, Deleted) VALUES
(1, '00:1A:2B:3C:4D:01', 'seed', 1, 0),
(2, '00:1A:2B:3C:4D:02', 'seed', 1, 0),
(3, '00:1A:2B:3C:4D:03', 'seed', 1, 0),
(4, '00:1A:2B:3C:4D:04', 'seed', 1, 0),
(5, '00:1A:2B:3C:4D:05', 'seed', 1, 0),
(6, '00:1A:2B:3C:4D:06', 'seed', 1, 0),
(7, '00:1A:2B:3C:4D:07', 'seed', 1, 0),
(8, '00:1A:2B:3C:4D:08', 'seed', 1, 0),
(9, 'AA:BB:CC:DD:EE:01', 'seed', 1, 0),
(10, 'AA:BB:CC:DD:EE:02', 'seed', 1, 0),
(11, 'AA:BB:CC:DD:EE:03', 'seed', 1, 0),
(12, 'AA:BB:CC:DD:EE:04', 'seed', 1, 0),
(13, 'AA:BB:CC:DD:EE:05', 'seed', 1, 0);
SET IDENTITY_INSERT MacAddresses OFF;

-- Hostnames
SET IDENTITY_INSERT Hostnames ON;
INSERT INTO Hostnames (Id, Name, DnsDomainId, [Primary], ARecordId, Deleted) VALUES
(1, 'dc01', 2, 1, 1, 0),
(2, 'dc02', 2, 1, 2, 0),
(3, 'mail', 2, 1, 3, 0),
(4, 'fileserver', 2, 1, 10, 0),
(5, 'printserver', 2, 1, 11, 0),
(6, 'rtr-muc-core-01', 2, 1, NULL, 0),
(7, 'sw-muc-dist-01', 2, 1, NULL, 0),
(8, 'fw-muc-ext-01', 2, 1, NULL, 0),
(9, 'dc01-ny', 3, 1, 18, 0),
(10, 'dc02-ny', 3, 1, 19, 0),
(11, 'fileserver-ny', 3, 1, 20, 0),
(12, 'rtr-ber-core-01', 2, 1, NULL, 0),
(13, 'srv-ber-dc01', 2, 1, NULL, 0);
SET IDENTITY_INSERT Hostnames OFF;

-- IP Addresses (register some for device interfaces)
-- AddressNorm = octet1*16777216 + octet2*65536 + octet3*256 + octet4
SET IDENTITY_INSERT IpAddresses ON;
INSERT INTO IpAddresses (Id, Address, AddressNorm, IpRangeId, Registered, Deleted) VALUES
(1, '10.10.10.51', 168430131, 2, 1, 0),
(2, '10.10.10.52', 168430132, 2, 1, 0),
(3, '10.10.10.53', 168430133, 2, 1, 0),
(4, '10.10.10.54', 168430134, 2, 1, 0),
(5, '10.10.10.55', 168430135, 2, 1, 0),
(6, '10.10.10.1', 168430081, 2, 1, 0),
(7, '10.10.10.2', 168430082, 2, 1, 0),
(8, '10.10.10.130', 168430210, 3, 1, 0),
(9, '10.10.10.131', 168430211, 3, 1, 0),
(10, '10.10.20.1', 168432641, 4, 1, 0),
(11, '10.10.20.51', 168432691, 5, 1, 0),
(12, '10.20.10.1', 169085441, 6, 1, 0),
(13, '10.20.10.51', 169085491, 6, 1, 0),
(14, '10.20.10.52', 169085492, 6, 1, 0),
(15, '10.20.10.60', 169085500, 6, 1, 0);
SET IDENTITY_INSERT IpAddresses OFF;

-- Device Interfaces (connecting devices to MAC, IP, Hostname, Zone)
SET IDENTITY_INSERT DeviceInterfaces ON;
INSERT INTO DeviceInterfaces (Id, DeviceId, MacAddressId, IpAddressId, HostnameId, ZoneId, CustomerId, ZoneMaster, Deleted) VALUES
(1, 1, 1, 6, 6, 1, 1, 0, 0),
(2, 2, 2, 7, 7, 1, 1, 0, 0),
(3, 4, 3, 1, 1, 2, 1, 0, 0),
(4, 5, 4, 2, 2, 2, 1, 0, 0),
(5, 4, 5, 3, 3, 2, 1, 0, 0),
(6, 6, 6, 5, 8, 1, 1, 0, 0),
(7, 4, 7, 8, 4, 2, 1, 0, 0),
(8, 5, 8, 9, 5, 2, 1, 0, 0),
(9, 11, 9, 10, 12, 3, 1, 0, 0),
(10, 12, 10, 11, 13, 3, 1, 0, 0),
(11, 13, 11, 12, NULL, 4, 1, 0, 0),
(12, 14, 12, 13, 9, 4, 1, 0, 0),
(13, 15, 13, 14, 10, 4, 1, 0, 0);
SET IDENTITY_INSERT DeviceInterfaces OFF;

-- ═══════════════════════════════════════════════════════════════════
-- Phase 6: VLANs, ACL, RADIUS, Profit Centers, Connectivity, Scheduling
-- ═══════════════════════════════════════════════════════════════════

-- VLANs
SET IDENTITY_INSERT Vlans ON;
INSERT INTO Vlans (Id, Name, Number, Description, ZoneId, NodeId, CustomerId, TypeId, ServiceId, Deleted, Timestamp, Editor) VALUES
(1, 'VLAN100-Munich-Office', 100, 'Munich office user VLAN', 1, 5, 1, 1, 1, 0, GETUTCDATE(), 'seed'),
(2, 'VLAN200-Munich-Server', 200, 'Munich server VLAN', 2, 5, 1, 1, 1, 0, GETUTCDATE(), 'seed'),
(3, 'VLAN100-Berlin-Office', 100, 'Berlin office user VLAN', 3, 6, 1, 1, 1, 0, GETUTCDATE(), 'seed'),
(4, 'VLAN100-NY-Office', 100, 'New York office user VLAN', 4, 7, 1, 1, 1, 0, GETUTCDATE(), 'seed'),
(5, 'VLAN999-DMZ', 999, 'DMZ perimeter VLAN', 5, 1, 1, 1, 1, 0, GETUTCDATE(), 'seed'),
(6, 'VLAN300-Munich-VoIP', 300, 'Munich voice VLAN', NULL, 5, 1, 4, 2, 0, GETUTCDATE(), 'seed'),
(7, 'VLAN400-Munich-Guest', 400, 'Munich guest VLAN', NULL, 5, 1, 1, 4, 0, GETUTCDATE(), 'seed'),
(8, 'VLAN500-Munich-Mgmt', 500, 'Munich management VLAN', NULL, 5, 1, 3, 1, 0, GETUTCDATE(), 'seed'),
(9, 'VLAN300-Berlin-VoIP', 300, 'Berlin voice VLAN', NULL, 6, 1, 4, 2, 0, GETUTCDATE(), 'seed'),
(10, 'VLAN200-NY-Server', 200, 'New York server VLAN', NULL, 7, 1, 1, 1, 0, GETUTCDATE(), 'seed');
SET IDENTITY_INSERT Vlans OFF;

-- ACL Names
SET IDENTITY_INSERT AclNames ON;
INSERT INTO AclNames (Id, Name) VALUES
(1, 'OFFICE-IN'),
(2, 'OFFICE-OUT'),
(3, 'SERVER-IN'),
(4, 'DMZ-IN'),
(5, 'DMZ-OUT'),
(6, 'MGMT-IN');
SET IDENTITY_INSERT AclNames OFF;

-- ACL Rules
SET IDENTITY_INSERT AclRules ON;
INSERT INTO AclRules (Id, VlanId, DirectionIn, AclNameId, SourceIp, SourcePort, DestIp, DestPort, PolicyId, TcpSessionFilter, Comment, Editor, Deleted, Timestamp) VALUES
(1, 1, 1, 1, '10.10.10.0/25', NULL, '10.10.10.128/25', '443', 1, 0, 'Office to servers HTTPS', 'seed', 0, GETUTCDATE()),
(2, 1, 1, 1, '10.10.10.0/25', NULL, '10.10.10.128/25', '22', 1, 0, 'Office to servers SSH', 'seed', 0, GETUTCDATE()),
(3, 1, 1, 1, '10.10.10.0/25', NULL, '10.10.10.128/25', '3389', 1, 0, 'Office to servers RDP', 'seed', 0, GETUTCDATE()),
(4, 1, 0, 2, '10.10.10.0/25', NULL, NULL, NULL, 1, 0, 'Allow outbound from office', 'seed', 0, GETUTCDATE()),
(5, 2, 1, 3, NULL, NULL, '10.10.10.128/25', '80', 1, 0, 'HTTP to servers', 'seed', 0, GETUTCDATE()),
(6, 2, 1, 3, NULL, NULL, '10.10.10.128/25', '443', 1, 0, 'HTTPS to servers', 'seed', 0, GETUTCDATE()),
(7, 5, 1, 4, NULL, NULL, '172.16.0.0/24', '443', 1, 1, 'HTTPS to DMZ with TCP session filter', 'seed', 0, GETUTCDATE()),
(8, 5, 1, 4, NULL, NULL, '172.16.0.0/24', '80', 1, 1, 'HTTP to DMZ', 'seed', 0, GETUTCDATE()),
(9, 5, 0, 5, '172.16.0.0/24', NULL, NULL, NULL, 2, 0, 'Deny outbound from DMZ', 'seed', 0, GETUTCDATE()),
(10, 8, 1, 6, '10.10.10.0/25', NULL, NULL, '22', 1, 0, 'SSH to management VLAN', 'seed', 0, GETUTCDATE());
SET IDENTITY_INSERT AclRules OFF;

-- RADIUS Mappings
SET IDENTITY_INSERT RadiusMappings ON;
INSERT INTO RadiusMappings (Id, ZoneId, RadiusZone, DefaultVlanName, Priority, Timestamp, Editor) VALUES
(1, 1, 'EMEA-OFFICE', 'VLAN100', 10, GETUTCDATE(), 'seed'),
(2, 2, 'EMEA-SERVER', 'VLAN200', 20, GETUTCDATE(), 'seed'),
(3, 3, 'EMEA-BERLIN', 'VLAN100', 10, GETUTCDATE(), 'seed'),
(4, 4, 'US-OFFICE', 'VLAN100', 10, GETUTCDATE(), 'seed'),
(5, 5, 'GLOBAL-DMZ', 'VLAN999', 30, GETUTCDATE(), 'seed');
SET IDENTITY_INSERT RadiusMappings OFF;

-- Profit Centers
SET IDENTITY_INSERT ProfitCenters ON;
INSERT INTO ProfitCenters (Id, Code, Name, Abbreviation, CustomerId) VALUES
(1, 'PC-IT01', 'IT Infrastructure', 'IT-INFRA', 1),
(2, 'PC-IT02', 'IT Security', 'IT-SEC', 1),
(3, 'PC-NET1', 'Network Operations', 'NET-OPS', 1),
(4, 'PC-DEV1', 'Development', 'DEV', 1),
(5, 'PC-EN01', 'Energy Division IT', 'EN-IT', 2),
(6, 'PC-HE01', 'Healthineers IT', 'HE-IT', 3);
SET IDENTITY_INSERT ProfitCenters OFF;

-- Connectivity Templates
SET IDENTITY_INSERT ConnectivityTemplates ON;
INSERT INTO ConnectivityTemplates (Id, Name, Description, TemplateConfig, CustomerId, Deleted, Timestamp, Editor) VALUES
(1, 'Standard Office Port', 'Standard office workstation port configuration', '{"vlan":"access","speed":"auto","duplex":"auto","portSecurity":true,"maxMac":3,"stp":"portfast","dhcpSnooping":true}', 1, 0, GETUTCDATE(), 'seed'),
(2, 'Server Port', 'Server port with trunk configuration', '{"vlan":"trunk","allowedVlans":"100,200,300","speed":"10G","duplex":"full","portSecurity":false,"stp":"normal"}', 1, 0, GETUTCDATE(), 'seed'),
(3, 'VoIP Port', 'Voice over IP phone port', '{"vlan":"access","voiceVlan":300,"speed":"auto","duplex":"auto","portSecurity":true,"maxMac":2,"stp":"portfast","qos":"trust cos"}', 1, 0, GETUTCDATE(), 'seed'),
(4, 'AP Uplink', 'Wireless access point uplink port', '{"vlan":"trunk","allowedVlans":"100,300,400","speed":"1G","duplex":"full","portSecurity":false,"stp":"portfast"}', 1, 0, GETUTCDATE(), 'seed'),
(5, 'DMZ Port', 'DMZ server port with strict ACLs', '{"vlan":"access","speed":"10G","duplex":"full","portSecurity":true,"maxMac":1,"stp":"normal","aclIn":"DMZ-IN","aclOut":"DMZ-OUT"}', 1, 0, GETUTCDATE(), 'seed');
SET IDENTITY_INSERT ConnectivityTemplates OFF;

-- Scheduled Tasks
SET IDENTITY_INSERT ScheduledTasks ON;
INSERT INTO ScheduledTasks (Id, Name, TaskType, CronExpression, Enabled, LastRun, NextRun, Status, LastResult, Config, CreatedAt, CreatedBy) VALUES
(1, 'DHCP Export - All Servers', 'DhcpExport', '0 */6 * * *', 1, NULL, NULL, 'Idle', NULL, '{"outputPath":"/export/dhcp"}', GETUTCDATE(), 'admin'),
(2, 'DNS CSV Export', 'DnsExport', '0 2 * * *', 1, NULL, NULL, 'Idle', NULL, '{"outputPath":"/export/dns"}', GETUTCDATE(), 'admin'),
(3, 'IP Utilization Report', 'IpUtilization', '0 8 * * 1', 1, NULL, NULL, 'Idle', NULL, '{"routingDomainIds":[1,2,3],"threshold":80,"emailTo":"netops@siemens.net"}', GETUTCDATE(), 'admin'),
(4, 'DHCP Export - Munich Only', 'DhcpExport', '0 */6 * * *', 0, NULL, NULL, 'Idle', NULL, '{"serverIds":[1,2],"outputPath":"/export/dhcp/munich"}', GETUTCDATE(), 'admin'),
(5, 'DHCP Export - New York Only', 'DhcpExport', '0 */6 * * *', 0, NULL, NULL, 'Idle', NULL, '{"serverIds":[4],"outputPath":"/export/dhcp/newyork"}', GETUTCDATE(), 'admin'),
(6, 'RADIUS Export', 'RadiusExport', '0 3 * * *', 1, NULL, NULL, 'Idle', NULL, '{"outputPath":"/export/radius"}', GETUTCDATE(), 'admin'),
(7, 'DNS CSV Export - US Only', 'DnsExport', '0 2 * * *', 0, NULL, NULL, 'Idle', NULL, '{"domainIds":[3],"outputPath":"/export/dns/us"}', GETUTCDATE(), 'admin');
SET IDENTITY_INSERT ScheduledTasks OFF;

-- Admin user is created by Program.cs with proper BCrypt hashing
