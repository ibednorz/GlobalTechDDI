import axios from 'axios'

const api = axios.create({
  baseURL: '/api',
})

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token')
      window.location.href = '/login'
    }
    return Promise.reject(error)
  }
)

export default api

// Auth
export const authApi = {
  login: (username: string, password: string) =>
    api.post('/auth/login', { username, password }),
  register: (data: { username: string; password: string; displayName?: string; email?: string }) =>
    api.post('/auth/register', data),
  me: () => api.get('/auth/me'),
}

// IPAM
export const routingDomainsApi = {
  getAll: (search?: string) => api.get('/routingdomains', { params: { search } }),
  get: (id: number) => api.get(`/routingdomains/${id}`),
  create: (data: any) => api.post('/routingdomains', data),
  update: (id: number, data: any) => api.put(`/routingdomains/${id}`, data),
  delete: (id: number) => api.delete(`/routingdomains/${id}`),
}

export const networksApi = {
  getAll: (params?: { routingDomainId?: number; search?: string; page?: number }) =>
    api.get('/networks', { params }),
  get: (id: number) => api.get(`/networks/${id}`),
  create: (data: any) => api.post('/networks', data),
  update: (id: number, data: any) => api.put(`/networks/${id}`, data),
  delete: (id: number) => api.delete(`/networks/${id}`),
}

export const ipBandsApi = {
  getAll: (params?: { networkId?: number; search?: string; page?: number }) =>
    api.get('/ipbands', { params }),
  get: (id: number) => api.get(`/ipbands/${id}`),
  create: (data: any) => api.post('/ipbands', data),
  update: (id: number, data: any) => api.put(`/ipbands/${id}`, data),
  delete: (id: number) => api.delete(`/ipbands/${id}`),
}

export const ipRangesApi = {
  getAll: (params?: { ipBandId?: number; search?: string; page?: number }) =>
    api.get('/ipranges', { params }),
  get: (id: number) => api.get(`/ipranges/${id}`),
  create: (data: any) => api.post('/ipranges', data),
  update: (id: number, data: any) => api.put(`/ipranges/${id}`, data),
  delete: (id: number) => api.delete(`/ipranges/${id}`),
}

export const ipAddressesApi = {
  getAll: (params?: { ipRangeId?: number; search?: string; registeredOnly?: boolean; page?: number }) =>
    api.get('/ipaddresses', { params }),
  get: (id: number) => api.get(`/ipaddresses/${id}`),
  create: (data: any) => api.post('/ipaddresses', data),
  update: (id: number, data: any) => api.put(`/ipaddresses/${id}`, data),
  delete: (id: number) => api.delete(`/ipaddresses/${id}`),
}

// IPAM Tree & Actions
export const ipamApi = {
  getTree: () => api.get('/ipam/tree'),
  search: (q: string) => api.get('/ipam/search', { params: { q } }),
  allocateIp: (rangeId: number, remark?: string) =>
    api.post(`/ipranges/${rangeId}/allocate`, { remark }),
  splitRange: (rangeId: number, splitAtIp: string) =>
    api.post(`/ipranges/${rangeId}/split`, { splitAtIp }),
  joinRanges: (rangeId1: number, rangeId2: number) =>
    api.post('/ipranges/join', { rangeId1, rangeId2 }),
}

// DNS
export const dnsDomainsApi = {
  getAll: (params?: { customerId?: number; search?: string; page?: number }) =>
    api.get('/dnsdomains', { params }),
  get: (id: number) => api.get(`/dnsdomains/${id}`),
  create: (data: any) => api.post('/dnsdomains', data),
  update: (id: number, data: any) => api.put(`/dnsdomains/${id}`, data),
  delete: (id: number) => api.delete(`/dnsdomains/${id}`),
}

export const dnsRecordsApi = {
  getByDomain: (domainId: number) => api.get('/dnsrecords', { params: { domainId } }),
  create: (data: any) => api.post('/dnsrecords', data),
  update: (id: number, data: any) => api.put(`/dnsrecords/${id}`, data),
  delete: (id: number) => api.delete(`/dnsrecords/${id}`),
}

export const dnsRecordTypesApi = {
  getAll: () => api.get('/dns-record-types'),
}

export const dnsApi = {
  exportZone: (domainId: number) => api.get(`/dns/export/${domainId}`, { responseType: 'blob' }),
  search: (q: string) => api.get('/dns/search', { params: { q } }),
  getSuggestions: (domainId: number) => api.get(`/dns/suggestions/${domainId}`),
}

// DDNS
export const ddnsZonesApi = {
  getAll: (params?: { customerId?: number; search?: string }) =>
    api.get('/ddnszones', { params }),
  get: (id: number) => api.get(`/ddnszones/${id}`),
  create: (data: any) => api.post('/ddnszones', data),
  update: (id: number, data: any) => api.put(`/ddnszones/${id}`, data),
  delete: (id: number) => api.delete(`/ddnszones/${id}`),
}

export const ddnsKeysApi = {
  getAll: (params?: { customerId?: number; search?: string }) =>
    api.get('/ddnskeys', { params }),
  get: (id: number) => api.get(`/ddnskeys/${id}`),
  create: (data: any) => api.post('/ddnskeys', data),
  update: (id: number, data: any) => api.put(`/ddnskeys/${id}`, data),
  delete: (id: number) => api.delete(`/ddnskeys/${id}`),
}

// DHCP
export const dhcpServersApi = {
  getAll: (search?: string) => api.get('/dhcpservers', { params: { search } }),
  get: (id: number) => api.get(`/dhcpservers/${id}`),
  create: (data: any) => api.post('/dhcpservers', data),
  update: (id: number, data: any) => api.put(`/dhcpservers/${id}`, data),
  delete: (id: number) => api.delete(`/dhcpservers/${id}`),
}

export const dhcpFailoversApi = {
  getAll: (search?: string) => api.get('/dhcpfailovers', { params: { search } }),
  get: (id: number) => api.get(`/dhcpfailovers/${id}`),
  create: (data: any) => api.post('/dhcpfailovers', data),
  update: (id: number, data: any) => api.put(`/dhcpfailovers/${id}`, data),
  delete: (id: number) => api.delete(`/dhcpfailovers/${id}`),
}

export const sharedNetworksApi = {
  getAll: (search?: string) => api.get('/sharednetworks', { params: { search } }),
  get: (id: number) => api.get(`/sharednetworks/${id}`),
  create: (data: any) => api.post('/sharednetworks', data),
  update: (id: number, data: any) => api.put(`/sharednetworks/${id}`, data),
  delete: (id: number) => api.delete(`/sharednetworks/${id}`),
}

export const dhcpParametersApi = {
  getAll: (customerId?: number) => api.get('/dhcp-parameters', { params: { customerId } }),
  get: (id: number) => api.get(`/dhcp-parameters/${id}`),
  create: (data: any) => api.post('/dhcp-parameters', data),
  update: (id: number, data: any) => api.put(`/dhcp-parameters/${id}`, data),
  delete: (id: number) => api.delete(`/dhcp-parameters/${id}`),
}

export const dhcpOptionsApi = {
  getAll: (customerId?: number) => api.get('/dhcp-options', { params: { customerId } }),
  get: (id: number) => api.get(`/dhcp-options/${id}`),
  create: (data: any) => api.post('/dhcp-options', data),
  update: (id: number, data: any) => api.put(`/dhcp-options/${id}`, data),
  delete: (id: number) => api.delete(`/dhcp-options/${id}`),
}

export const dhcpParameterSetsApi = {
  getAll: (params?: { isOptionSet?: boolean; customerId?: number }) =>
    api.get('/dhcp-parameter-sets', { params }),
  get: (id: number) => api.get(`/dhcp-parameter-sets/${id}`),
  create: (data: any) => api.post('/dhcp-parameter-sets', data),
  update: (id: number, data: any) => api.put(`/dhcp-parameter-sets/${id}`, data),
  delete: (id: number) => api.delete(`/dhcp-parameter-sets/${id}`),
}

export const dhcpExportsApi = {
  getAll: () => api.get('/dhcp-exports'),
  get: (id: number) => api.get(`/dhcp-exports/${id}`),
  create: (data: any) => api.post('/dhcp-exports', data),
  update: (id: number, data: any) => api.put(`/dhcp-exports/${id}`, data),
  delete: (id: number) => api.delete(`/dhcp-exports/${id}`),
}

export const dhcpApi = {
  getTree: () => api.get('/dhcp/tree'),
  getScopes: (serverId: number) => api.get(`/dhcp/scopes/${serverId}`),
  exportConfig: (serverId: number) => api.get(`/dhcp/export/${serverId}`, { responseType: 'text' }),
}

// VLANs
export const vlansApi = {
  getAll: (params?: { customerId?: number; nodeId?: number; zoneId?: number; search?: string; page?: number }) =>
    api.get('/vlans', { params }),
  get: (id: number) => api.get(`/vlans/${id}`),
  create: (data: any) => api.post('/vlans', data),
  update: (id: number, data: any) => api.put(`/vlans/${id}`, data),
  delete: (id: number) => api.delete(`/vlans/${id}`),
}

export const vlanTypesApi = {
  getAll: () => api.get('/vlan-types'),
  create: (data: any) => api.post('/vlan-types', data),
  update: (id: number, data: any) => api.put(`/vlan-types/${id}`, data),
  delete: (id: number) => api.delete(`/vlan-types/${id}`),
}

export const vlanServicesApi = {
  getAll: () => api.get('/vlan-services'),
  create: (data: any) => api.post('/vlan-services', data),
  update: (id: number, data: any) => api.put(`/vlan-services/${id}`, data),
  delete: (id: number) => api.delete(`/vlan-services/${id}`),
}

// Devices
export const devicesApi = {
  getAll: (params?: { typeId?: number; nodeId?: number; search?: string; page?: number }) =>
    api.get('/devices', { params }),
  get: (id: number) => api.get(`/devices/${id}`),
  create: (data: any) => api.post('/devices', data),
  update: (id: number, data: any) => api.put(`/devices/${id}`, data),
  delete: (id: number) => api.delete(`/devices/${id}`),
  getInterfaces: (id: number) => api.get(`/devices/${id}/interfaces`),
  addInterface: (id: number, data: any) => api.post(`/devices/${id}/interfaces`, data),
}

export const deviceInterfacesApi = {
  get: (id: number) => api.get(`/device-interfaces/${id}`),
  update: (id: number, data: any) => api.put(`/device-interfaces/${id}`, data),
  delete: (id: number) => api.delete(`/device-interfaces/${id}`),
}

export const deviceTypesApi = {
  getAll: () => api.get('/device-types'),
}

export const macAddressesApi = {
  getAll: (params?: { search?: string; page?: number }) =>
    api.get('/mac-addresses', { params }),
  create: (data: any) => api.post('/mac-addresses', data),
  delete: (id: number) => api.delete(`/mac-addresses/${id}`),
}

export const hostnamesApi = {
  getAll: (params?: { dnsDomainId?: number; search?: string; page?: number }) =>
    api.get('/hostnames', { params }),
  create: (data: any) => api.post('/hostnames', data),
  delete: (id: number) => api.delete(`/hostnames/${id}`),
}

// Global Search & Dashboard
export const globalSearchApi = {
  search: (q: string) => api.get('/search/global', { params: { q } }),
}

export const dashboardApi = {
  get: () => api.get('/dashboard'),
}

// Nodes & Customers (for dropdowns)
export const nodesApi = {
  getAll: () => api.get('/nodes'),
}

export const customersApi = {
  getAll: () => api.get('/customers'),
}

export const zonesApi = {
  getAll: () => api.get('/zones'),
}

// ═══════════════════════════════════════════════════════════════
// Import
// ═══════════════════════════════════════════════════════════════

export const importApi = {
  getAll: (params?: { type?: string; page?: number }) =>
    api.get('/import', { params }),
  importDevices: (file: File) => {
    const fd = new FormData()
    fd.append('file', file)
    return api.post('/import/devices', fd, { headers: { 'Content-Type': 'multipart/form-data' } })
  },
  importNetworks: (file: File) => {
    const fd = new FormData()
    fd.append('file', file)
    return api.post('/import/networks', fd, { headers: { 'Content-Type': 'multipart/form-data' } })
  },
}

// ═══════════════════════════════════════════════════════════════
// Exports
// ═══════════════════════════════════════════════════════════════

export const exportApi = {
  // DNS
  dnsCsvCustomer: (customerId: number) =>
    api.get(`/export/dns/csv/${customerId}`, { responseType: 'blob' }),
  dnsCsvAll: () =>
    api.get('/export/dns/csv/all', { responseType: 'blob' }),
  dnsNat: () =>
    api.get('/export/dns/nat', { responseType: 'blob' }),
  dnsIpv6Customer: (customerId: number) =>
    api.get(`/export/dns/ipv6/${customerId}`, { responseType: 'blob' }),
  dnsIpv6All: () =>
    api.get('/export/dns/ipv6/all', { responseType: 'blob' }),
  dnsCustomers: () =>
    api.get('/export/dns/customers'),

  // RADIUS
  radiusFqdn: () =>
    api.get('/export/radius/fqdn', { responseType: 'blob' }),
  radiusMac: () =>
    api.get('/export/radius/mac', { responseType: 'blob' }),
  radiusCustomers: () =>
    api.get('/export/radius/customers'),

  // DHCP
  dhcpConfig: (serverId: number) =>
    api.get(`/dhcp/export/${serverId}`, { responseType: 'blob' }),
  dhcpConfigGz: (serverId: number) =>
    api.get(`/dhcp/export/${serverId}/gz`, { responseType: 'blob' }),
  dhcpNwl: (serverId: number) =>
    api.get(`/dhcp/export/${serverId}/nwl`, { responseType: 'blob' }),
  dhcpFlag: (serverId: number) =>
    api.get(`/dhcp/export/${serverId}/flag`, { responseType: 'blob' }),
}

// ═══════════════════════════════════════════════════════════════
// Scheduling
// ═══════════════════════════════════════════════════════════════

export const scheduledTasksApi = {
  getAll: (params?: { type?: string; page?: number }) =>
    api.get('/scheduled-tasks', { params }),
  get: (id: number) => api.get(`/scheduled-tasks/${id}`),
  create: (data: any) => api.post('/scheduled-tasks', data),
  update: (id: number, data: any) => api.put(`/scheduled-tasks/${id}`, data),
  delete: (id: number) => api.delete(`/scheduled-tasks/${id}`),
  runNow: (id: number) => api.post(`/scheduled-tasks/${id}/run`),
}

// ═══════════════════════════════════════════════════════════════
// ACL
// ═══════════════════════════════════════════════════════════════

export const aclRulesApi = {
  getAll: (params?: { vlanId?: number; page?: number }) =>
    api.get('/acl-rules', { params }),
  get: (id: number) => api.get(`/acl-rules/${id}`),
  create: (data: any) => api.post('/acl-rules', data),
  update: (id: number, data: any) => api.put(`/acl-rules/${id}`, data),
  delete: (id: number) => api.delete(`/acl-rules/${id}`),
}

export const aclNamesApi = {
  getAll: () => api.get('/acl-names'),
  create: (data: any) => api.post('/acl-names', data),
  delete: (id: number) => api.delete(`/acl-names/${id}`),
}

export const aclPoliciesApi = {
  getAll: () => api.get('/acl-policies'),
}

// ═══════════════════════════════════════════════════════════════
// RADIUS Mappings
// ═══════════════════════════════════════════════════════════════

export const radiusMappingsApi = {
  getAll: (params?: { zoneId?: number; page?: number }) =>
    api.get('/radius-mappings', { params }),
  get: (id: number) => api.get(`/radius-mappings/${id}`),
  create: (data: any) => api.post('/radius-mappings', data),
  update: (id: number, data: any) => api.put(`/radius-mappings/${id}`, data),
  delete: (id: number) => api.delete(`/radius-mappings/${id}`),
}

// ═══════════════════════════════════════════════════════════════
// Profit Centers
// ═══════════════════════════════════════════════════════════════

export const profitCentersApi = {
  getAll: (params?: { customerId?: number; search?: string; page?: number }) =>
    api.get('/profit-centers', { params }),
  get: (id: number) => api.get(`/profit-centers/${id}`),
  create: (data: any) => api.post('/profit-centers', data),
  update: (id: number, data: any) => api.put(`/profit-centers/${id}`, data),
  delete: (id: number) => api.delete(`/profit-centers/${id}`),
}

// ═══════════════════════════════════════════════════════════════
// Connectivity Templates
// ═══════════════════════════════════════════════════════════════

export const connectivityTemplatesApi = {
  getAll: (params?: { customerId?: number; search?: string; page?: number }) =>
    api.get('/connectivity-templates', { params }),
  get: (id: number) => api.get(`/connectivity-templates/${id}`),
  create: (data: any) => api.post('/connectivity-templates', data),
  update: (id: number, data: any) => api.put(`/connectivity-templates/${id}`, data),
  delete: (id: number) => api.delete(`/connectivity-templates/${id}`),
}

// ═══════════════════════════════════════════════════════════════
// Admin — Nodes, Customers, Users, Roles, Audit
// ═══════════════════════════════════════════════════════════════

export const adminNodesApi = {
  getTree: () => api.get('/admin/nodes/tree'),
  getAll: (search?: string) => api.get('/admin/nodes', { params: { search } }),
  get: (id: number) => api.get(`/admin/nodes/${id}`),
  create: (data: any) => api.post('/admin/nodes', data),
  update: (id: number, data: any) => api.put(`/admin/nodes/${id}`, data),
  delete: (id: number) => api.delete(`/admin/nodes/${id}`),
  move: (id: number, newParentId: number | null) =>
    api.put(`/admin/nodes/${id}/move`, { newParentId }),
}

export const adminCustomersApi = {
  getAll: (search?: string) => api.get('/admin/customers', { params: { search } }),
  get: (id: number) => api.get(`/admin/customers/${id}`),
  create: (data: any) => api.post('/admin/customers', data),
  update: (id: number, data: any) => api.put(`/admin/customers/${id}`, data),
  delete: (id: number) => api.delete(`/admin/customers/${id}`),
}

export const adminUsersApi = {
  getAll: () => api.get('/admin/users'),
  get: (id: number) => api.get(`/admin/users/${id}`),
  update: (id: number, data: any) => api.put(`/admin/users/${id}`, data),
  resetPassword: (id: number, newPassword: string) =>
    api.put(`/admin/users/${id}/reset-password`, { newPassword }),
  getNodeRoles: (userId: number) => api.get(`/admin/users/${userId}/node-roles`),
  assignNodeRole: (userId: number, data: { nodeId: number; roleId: number }) =>
    api.post(`/admin/users/${userId}/node-roles`, data),
  removeNodeRole: (userId: number, assignmentId: number) =>
    api.delete(`/admin/users/${userId}/node-roles/${assignmentId}`),
}

export const adminRolesApi = {
  getAll: () => api.get('/admin/roles'),
  get: (id: number) => api.get(`/admin/roles/${id}`),
  create: (data: any) => api.post('/admin/roles', data),
  update: (id: number, data: any) => api.put(`/admin/roles/${id}`, data),
  delete: (id: number) => api.delete(`/admin/roles/${id}`),
}

export const auditApi = {
  getAll: (params?: {
    entity?: string; entityId?: number; userId?: number;
    operation?: string; from?: string; to?: string;
    page?: number; pageSize?: number
  }) => api.get('/admin/audit', { params }),
  getEntityTypes: () => api.get('/admin/audit/entities'),
}
