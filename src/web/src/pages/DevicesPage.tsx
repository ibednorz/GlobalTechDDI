import { useEffect, useState, useCallback } from 'react'
import {
  devicesApi,
  deviceTypesApi,
  deviceInterfacesApi,
  nodesApi,
  customersApi,
  zonesApi,
  dnsDomainsApi,
  ipAddressesApi,
  dashboardApi,
} from '../services/api'

type Tab = 'devices' | 'dashboard'

export default function DevicesPage() {
  const [tab, setTab] = useState<Tab>('devices')

  return (
    <div className="p-6">
      <h2 className="text-xl font-bold mb-4">Devices & DDI Integration</h2>
      <div className="flex gap-1 mb-4 border-b">
        {([
          { key: 'devices' as Tab, label: 'Devices' },
          { key: 'dashboard' as Tab, label: 'Dashboard' },
        ]).map((t) => (
          <button
            key={t.key}
            onClick={() => setTab(t.key)}
            className={`px-4 py-2 text-sm font-medium border-b-2 -mb-px transition-colors ${
              tab === t.key
                ? 'border-blue-600 text-blue-600'
                : 'border-transparent text-gray-500 hover:text-gray-700'
            }`}
          >
            {t.label}
          </button>
        ))}
      </div>

      {tab === 'devices' && <DevicesTab />}
      {tab === 'dashboard' && <DashboardTab />}
    </div>
  )
}

// ════════════════════════════════════════════════════════════════════
// Devices Tab
// ════════════════════════════════════════════════════════════════════

function DevicesTab() {
  const [devices, setDevices] = useState<any[]>([])
  const [deviceTypes, setDeviceTypes] = useState<any[]>([])
  const [nodes, setNodes] = useState<any[]>([])
  const [selectedDevice, setSelectedDevice] = useState<any | null>(null)
  const [interfaces, setInterfaces] = useState<any[]>([])
  const [search, setSearch] = useState('')
  const [filterTypeId, setFilterTypeId] = useState<number | undefined>()
  const [showDeviceModal, setShowDeviceModal] = useState(false)
  const [showInterfaceModal, setShowInterfaceModal] = useState(false)
  const [editingDevice, setEditingDevice] = useState<any | null>(null)
  const [error, setError] = useState('')

  const loadDevices = useCallback(async () => {
    try {
      const { data } = await devicesApi.getAll({
        search: search || undefined,
        typeId: filterTypeId,
      })
      setDevices(data)
    } catch {
      setError('Failed to load devices')
    }
  }, [search, filterTypeId])

  const loadInterfaces = useCallback(async (deviceId: number) => {
    try {
      const { data } = await devicesApi.getInterfaces(deviceId)
      setInterfaces(data)
    } catch {
      setError('Failed to load interfaces')
    }
  }, [])

  useEffect(() => { loadDevices() }, [loadDevices])

  useEffect(() => {
    Promise.all([deviceTypesApi.getAll(), nodesApi.getAll()])
      .then(([t, n]) => { setDeviceTypes(t.data); setNodes(n.data) })
  }, [])

  useEffect(() => {
    if (selectedDevice) {
      loadInterfaces(selectedDevice.id)
    } else {
      setInterfaces([])
    }
  }, [selectedDevice, loadInterfaces])

  const handleSelectDevice = async (device: any) => {
    try {
      const { data } = await devicesApi.get(device.id)
      setSelectedDevice(data)
    } catch {
      setSelectedDevice(device)
    }
  }

  const handleDeleteDevice = async (id: number) => {
    if (!confirm('Delete this device and all its interfaces?')) return
    try {
      await devicesApi.delete(id)
      if (selectedDevice?.id === id) {
        setSelectedDevice(null)
        setInterfaces([])
      }
      loadDevices()
    } catch (err: any) {
      setError(err.response?.data?.error || 'Failed to delete device')
    }
  }

  const handleDeleteInterface = async (id: number) => {
    if (!confirm('Delete this interface?')) return
    try {
      await deviceInterfacesApi.delete(id)
      if (selectedDevice) loadInterfaces(selectedDevice.id)
    } catch (err: any) {
      setError(err.response?.data?.error || 'Failed to delete interface')
    }
  }

  return (
    <>
      {error && (
        <div className="bg-red-50 border border-red-200 text-red-700 px-3 py-2 rounded mb-3 text-sm">
          {error}
          <button onClick={() => setError('')} className="float-right font-bold">&times;</button>
        </div>
      )}

      <div className="grid grid-cols-3 gap-4">
        {/* ── Left: Device List ───────────────────────────────── */}
        <div className="border rounded-lg">
          <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b flex justify-between items-center">
            <span>Devices ({devices.length})</span>
            <button
              onClick={() => { setEditingDevice(null); setShowDeviceModal(true) }}
              className="px-2 py-0.5 bg-blue-600 text-white rounded text-xs hover:bg-blue-700"
            >
              + Add
            </button>
          </div>
          <div className="p-2 space-y-2">
            <input
              type="text"
              placeholder="Search devices..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="px-2 py-1 border rounded w-full text-sm"
            />
            <select
              value={filterTypeId || ''}
              onChange={(e) => setFilterTypeId(e.target.value ? Number(e.target.value) : undefined)}
              className="px-2 py-1 border rounded w-full text-sm"
            >
              <option value="">All types</option>
              {deviceTypes.map((t) => (
                <option key={t.id} value={t.id}>{t.name}</option>
              ))}
            </select>
          </div>
          <div className="max-h-[500px] overflow-auto">
            {devices.map((device) => (
              <div
                key={device.id}
                onClick={() => handleSelectDevice(device)}
                className={`px-3 py-2 text-sm cursor-pointer border-b hover:bg-blue-50 flex justify-between items-center ${
                  selectedDevice?.id === device.id ? 'bg-blue-100' : ''
                }`}
              >
                <div>
                  <div className="font-mono font-medium">{device.label}</div>
                  <div className="text-xs text-gray-500">
                    {device.type?.name && <TypeBadge category={device.type.category} name={device.type.name} />}
                    {device.node?.name && <span className="ml-1">{device.node.name}</span>}
                  </div>
                </div>
                <div className="flex gap-1">
                  <button
                    onClick={(e) => { e.stopPropagation(); setEditingDevice(device); setShowDeviceModal(true) }}
                    className="text-gray-400 hover:text-blue-600 text-xs px-1"
                  >
                    Edit
                  </button>
                  <button
                    onClick={(e) => { e.stopPropagation(); handleDeleteDevice(device.id) }}
                    className="text-gray-400 hover:text-red-600 text-xs px-1"
                  >
                    Del
                  </button>
                </div>
              </div>
            ))}
            {devices.length === 0 && (
              <div className="px-3 py-8 text-center text-gray-400 text-sm">No devices found</div>
            )}
          </div>
        </div>

        {/* ── Right: Device Details + Interfaces ──────────────── */}
        <div className="col-span-2 space-y-4">
          {/* Device Details */}
          {selectedDevice && (
            <div className="border rounded-lg">
              <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b">
                Device: {selectedDevice.label}
              </div>
              <div className="p-4 grid grid-cols-2 gap-3 text-sm">
                <div>
                  <span className="text-gray-500">Type:</span>{' '}
                  {selectedDevice.type?.name && (
                    <TypeBadge category={selectedDevice.type.category} name={selectedDevice.type.name} />
                  )}
                </div>
                <div>
                  <span className="text-gray-500">Serial:</span>{' '}
                  <span className="font-mono">{selectedDevice.serialNo || '-'}</span>
                </div>
                <div>
                  <span className="text-gray-500">Location:</span>{' '}
                  {selectedDevice.node?.name || '-'}
                </div>
                <div>
                  <span className="text-gray-500">Parent:</span>{' '}
                  {selectedDevice.parent?.label || '-'}
                </div>
              </div>
            </div>
          )}

          {/* Interfaces */}
          <div className="border rounded-lg">
            <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b flex justify-between items-center">
              <span>
                Interfaces {selectedDevice ? `(${interfaces.length})` : ''}
              </span>
              {selectedDevice && (
                <button
                  onClick={() => setShowInterfaceModal(true)}
                  className="px-2 py-0.5 bg-blue-600 text-white rounded text-xs hover:bg-blue-700"
                >
                  + Add Interface
                </button>
              )}
            </div>
            <div className="max-h-[400px] overflow-auto">
              {interfaces.length > 0 && (
                <table className="w-full text-sm">
                  <thead className="bg-gray-50 sticky top-0">
                    <tr>
                      <th className="px-3 py-1.5 text-left">MAC Address</th>
                      <th className="px-3 py-1.5 text-left">IP Address</th>
                      <th className="px-3 py-1.5 text-left">Hostname</th>
                      <th className="px-3 py-1.5 text-left">Domain</th>
                      <th className="px-3 py-1.5 text-left">Zone</th>
                      <th className="px-3 py-1.5 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {interfaces.map((iface) => (
                      <tr key={iface.id} className="border-t hover:bg-gray-50">
                        <td className="px-3 py-1.5 font-mono text-xs">
                          {iface.macAddress?.address || '-'}
                        </td>
                        <td className="px-3 py-1.5 font-mono">
                          {iface.ipAddress ? (
                            <span className={iface.ipAddress.registered ? 'text-green-700' : 'text-gray-500'}>
                              {iface.ipAddress.address}
                            </span>
                          ) : '-'}
                        </td>
                        <td className="px-3 py-1.5 font-mono">
                          {iface.hostname?.name || '-'}
                        </td>
                        <td className="px-3 py-1.5 text-gray-500">
                          {iface.hostname?.dnsDomain?.domain || '-'}
                        </td>
                        <td className="px-3 py-1.5">
                          {iface.zone?.name ? (
                            <span className="text-xs bg-purple-100 text-purple-700 px-1.5 py-0.5 rounded">
                              {iface.zone.name}
                            </span>
                          ) : '-'}
                        </td>
                        <td className="px-3 py-1.5 text-right">
                          <button
                            onClick={() => handleDeleteInterface(iface.id)}
                            className="text-red-600 hover:underline text-xs"
                          >
                            Delete
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              {selectedDevice && interfaces.length === 0 && (
                <div className="px-3 py-8 text-center text-gray-400 text-sm">
                  No interfaces — click "+ Add Interface" to create one
                </div>
              )}
              {!selectedDevice && (
                <div className="px-3 py-8 text-center text-gray-400 text-sm">Select a device</div>
              )}
            </div>
          </div>

          {/* DDI Summary for selected device */}
          {selectedDevice && interfaces.length > 0 && (
            <div className="border rounded-lg">
              <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b">
                DDI Summary
              </div>
              <div className="p-4 grid grid-cols-3 gap-4 text-sm">
                <div>
                  <div className="text-xs font-medium text-gray-500 mb-1">IP Addresses</div>
                  {interfaces.filter(i => i.ipAddress).map(i => (
                    <div key={i.id} className="font-mono text-green-700">{i.ipAddress.address}</div>
                  ))}
                  {interfaces.filter(i => i.ipAddress).length === 0 && <div className="text-gray-400">None</div>}
                </div>
                <div>
                  <div className="text-xs font-medium text-gray-500 mb-1">DNS (FQDN)</div>
                  {interfaces.filter(i => i.hostname).map(i => (
                    <div key={i.id} className="font-mono">
                      {i.hostname.name}{i.hostname.dnsDomain ? `.${i.hostname.dnsDomain.domain}` : ''}
                    </div>
                  ))}
                  {interfaces.filter(i => i.hostname).length === 0 && <div className="text-gray-400">None</div>}
                </div>
                <div>
                  <div className="text-xs font-medium text-gray-500 mb-1">DHCP Scope</div>
                  {interfaces.filter(i => i.zone).map(i => (
                    <div key={i.id}>
                      <span className="text-xs bg-purple-100 text-purple-700 px-1.5 py-0.5 rounded">
                        {i.zone.name}
                      </span>
                    </div>
                  ))}
                  {interfaces.filter(i => i.zone).length === 0 && <div className="text-gray-400">None</div>}
                </div>
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Modals */}
      {showDeviceModal && (
        <DeviceModal
          device={editingDevice}
          deviceTypes={deviceTypes}
          nodes={nodes}
          devices={devices}
          onClose={() => setShowDeviceModal(false)}
          onSaved={() => {
            setShowDeviceModal(false)
            loadDevices()
          }}
          onError={setError}
        />
      )}

      {showInterfaceModal && selectedDevice && (
        <InterfaceModal
          deviceId={selectedDevice.id}
          onClose={() => setShowInterfaceModal(false)}
          onSaved={() => {
            setShowInterfaceModal(false)
            loadInterfaces(selectedDevice.id)
          }}
          onError={setError}
        />
      )}
    </>
  )
}

// ════════════════════════════════════════════════════════════════════
// Dashboard Tab
// ════════════════════════════════════════════════════════════════════

function DashboardTab() {
  const [stats, setStats] = useState<any>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    dashboardApi.get()
      .then(({ data }) => setStats(data))
      .catch(() => setError('Failed to load dashboard stats'))
  }, [])

  if (error) {
    return (
      <div className="bg-red-50 border border-red-200 text-red-700 px-3 py-2 rounded text-sm">
        {error}
      </div>
    )
  }

  if (!stats) {
    return <div className="text-gray-400 text-sm">Loading...</div>
  }

  const cards = [
    { label: 'Devices', value: stats.totalDevices, color: 'bg-blue-500' },
    { label: 'Interfaces', value: stats.totalInterfaces, color: 'bg-indigo-500' },
    { label: 'IP Addresses', value: stats.totalIpAddresses, color: 'bg-emerald-500' },
    { label: 'IPs Registered', value: stats.registeredIpAddresses, color: 'bg-green-500' },
    { label: 'IPs Free', value: stats.freeIpAddresses, color: 'bg-amber-500' },
    { label: 'DNS Domains', value: stats.totalDnsDomains, color: 'bg-purple-500' },
    { label: 'DNS Records', value: stats.totalDnsRecords, color: 'bg-violet-500' },
    { label: 'DHCP Servers', value: stats.totalDhcpServers, color: 'bg-cyan-500' },
    { label: 'MAC Addresses', value: stats.totalMacAddresses, color: 'bg-orange-500' },
    { label: 'Hostnames', value: stats.totalHostnames, color: 'bg-pink-500' },
  ]

  return (
    <div className="grid grid-cols-5 gap-4">
      {cards.map((card) => (
        <div key={card.label} className="border rounded-lg overflow-hidden">
          <div className={`${card.color} h-1`} />
          <div className="p-4">
            <div className="text-2xl font-bold">{card.value}</div>
            <div className="text-xs text-gray-500 mt-1">{card.label}</div>
          </div>
        </div>
      ))}
    </div>
  )
}

// ════════════════════════════════════════════════════════════════════
// Device Modal
// ════════════════════════════════════════════════════════════════════

function DeviceModal({ device, deviceTypes, nodes, devices, onClose, onSaved, onError }: {
  device: any | null
  deviceTypes: any[]
  nodes: any[]
  devices: any[]
  onClose: () => void
  onSaved: () => void
  onError: (e: string) => void
}) {
  const [form, setForm] = useState({
    label: device?.label || '',
    serialNo: device?.serialNo || '',
    typeId: device?.typeId || deviceTypes[0]?.id || null,
    nodeId: device?.nodeId || null,
    parentId: device?.parentId || null,
  })

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      const payload = {
        ...(device || {}),
        ...form,
        typeId: form.typeId || null,
        nodeId: form.nodeId || null,
        parentId: form.parentId || null,
      }
      if (device) {
        await devicesApi.update(device.id, payload)
      } else {
        await devicesApi.create(payload)
      }
      onSaved()
    } catch (err: any) {
      onError(err.response?.data?.error || 'Failed to save device')
    }
  }

  return (
    <Overlay onClose={onClose}>
      <form onSubmit={handleSubmit} className="p-6">
        <h3 className="text-lg font-semibold mb-4">{device ? 'Edit Device' : 'New Device'}</h3>
        <div className="space-y-3">
          <Field label="Label" required>
            <input value={form.label} onChange={(e) => setForm({ ...form, label: e.target.value })}
              className="input font-mono" placeholder="rtr-muc-core-01" required />
          </Field>
          <Field label="Serial Number">
            <input value={form.serialNo} onChange={(e) => setForm({ ...form, serialNo: e.target.value })}
              className="input" placeholder="Serial number (optional)" />
          </Field>
          <Field label="Type">
            <select value={form.typeId || ''} onChange={(e) => setForm({ ...form, typeId: Number(e.target.value) || null })} className="input">
              <option value="">-- Select --</option>
              {deviceTypes.map((t) => <option key={t.id} value={t.id}>{t.name} ({t.category})</option>)}
            </select>
          </Field>
          <Field label="Location (Node)">
            <select value={form.nodeId || ''} onChange={(e) => setForm({ ...form, nodeId: Number(e.target.value) || null })} className="input">
              <option value="">-- Select --</option>
              {nodes.map((n) => <option key={n.id} value={n.id}>{n.name}</option>)}
            </select>
          </Field>
          <Field label="Parent Device">
            <select value={form.parentId || ''} onChange={(e) => setForm({ ...form, parentId: Number(e.target.value) || null })} className="input">
              <option value="">-- None --</option>
              {devices.filter(d => d.id !== device?.id).map((d) => (
                <option key={d.id} value={d.id}>{d.label} ({d.type?.name || '?'})</option>
              ))}
            </select>
          </Field>
        </div>
        <div className="flex justify-end gap-2 mt-6">
          <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
          <button type="submit" className="btn-primary">{device ? 'Save' : 'Create'}</button>
        </div>
      </form>
    </Overlay>
  )
}

// ════════════════════════════════════════════════════════════════════
// Interface Modal
// ════════════════════════════════════════════════════════════════════

function InterfaceModal({ deviceId, onClose, onSaved, onError }: {
  deviceId: number
  onClose: () => void
  onSaved: () => void
  onError: (e: string) => void
}) {
  const [form, setForm] = useState({
    macAddress: '',
    ipAddressId: null as number | null,
    hostname: '',
    dnsDomainId: null as number | null,
    zoneId: null as number | null,
    customerId: null as number | null,
  })

  const [zones, setZones] = useState<any[]>([])
  const [customers, setCustomers] = useState<any[]>([])
  const [domains, setDomains] = useState<any[]>([])
  const [availableIps, setAvailableIps] = useState<any[]>([])
  const [ipSearch, setIpSearch] = useState('')

  useEffect(() => {
    Promise.all([
      zonesApi.getAll(),
      customersApi.getAll(),
      dnsDomainsApi.getAll(),
    ]).then(([z, c, d]) => {
      setZones(z.data)
      setCustomers(c.data)
      setDomains(d.data)
    })
  }, [])

  // Search for available IPs
  useEffect(() => {
    if (ipSearch.length >= 3) {
      ipAddressesApi.getAll({ search: ipSearch, registeredOnly: false })
        .then(({ data }) => setAvailableIps(data.filter((ip: any) => !ip.registered)))
        .catch(() => {})
    } else {
      setAvailableIps([])
    }
  }, [ipSearch])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      await devicesApi.addInterface(deviceId, {
        macAddress: form.macAddress || null,
        ipAddressId: form.ipAddressId,
        hostname: form.hostname || null,
        dnsDomainId: form.dnsDomainId,
        zoneId: form.zoneId,
        customerId: form.customerId,
      })
      onSaved()
    } catch (err: any) {
      onError(err.response?.data?.error || 'Failed to add interface')
    }
  }

  return (
    <Overlay onClose={onClose}>
      <form onSubmit={handleSubmit} className="p-6">
        <h3 className="text-lg font-semibold mb-4">Add Interface</h3>
        <div className="space-y-3">
          <Field label="MAC Address">
            <input value={form.macAddress} onChange={(e) => setForm({ ...form, macAddress: e.target.value })}
              className="input font-mono" placeholder="00:1A:2B:3C:4D:5E" />
            <div className="text-xs text-gray-400 mt-0.5">Format: XX:XX:XX:XX:XX:XX (or any separator)</div>
          </Field>

          <Field label="IP Address">
            <input
              type="text"
              placeholder="Type IP to search free addresses (min 3 chars)..."
              value={ipSearch}
              onChange={(e) => { setIpSearch(e.target.value); setForm({ ...form, ipAddressId: null }) }}
              className="input font-mono"
            />
            {availableIps.length > 0 && (
              <div className="border rounded mt-1 max-h-32 overflow-auto">
                {availableIps.map((ip) => (
                  <div
                    key={ip.id}
                    onClick={() => { setForm({ ...form, ipAddressId: ip.id }); setIpSearch(ip.address); setAvailableIps([]) }}
                    className={`px-2 py-1 text-sm font-mono cursor-pointer hover:bg-blue-50 ${
                      form.ipAddressId === ip.id ? 'bg-blue-100' : ''
                    }`}
                  >
                    {ip.address}
                    <span className="text-xs text-gray-400 ml-2">
                      {ip.ipRange?.ipBand?.ipAddress && `(${ip.ipRange.ipBand.ipAddress}/${ip.ipRange.ipBand.cidr})`}
                    </span>
                  </div>
                ))}
              </div>
            )}
            {form.ipAddressId && (
              <div className="text-xs text-green-600 mt-0.5">Selected IP: {ipSearch}</div>
            )}
          </Field>

          <Field label="Hostname">
            <input value={form.hostname} onChange={(e) => setForm({ ...form, hostname: e.target.value })}
              className="input font-mono" placeholder="server01" />
          </Field>

          <Field label="DNS Domain">
            <select value={form.dnsDomainId || ''} onChange={(e) => setForm({ ...form, dnsDomainId: Number(e.target.value) || null })} className="input">
              <option value="">-- Select --</option>
              {domains.map((d) => <option key={d.id} value={d.id}>{d.domain}</option>)}
            </select>
            {form.hostname && form.dnsDomainId && (
              <div className="text-xs text-blue-600 mt-0.5">
                FQDN: {form.hostname}.{domains.find(d => d.id === form.dnsDomainId)?.domain}
                {form.ipAddressId && ' (A record will be created automatically)'}
              </div>
            )}
          </Field>

          <Field label="Zone (VLAN)">
            <select value={form.zoneId || ''} onChange={(e) => setForm({ ...form, zoneId: Number(e.target.value) || null })} className="input">
              <option value="">-- Select --</option>
              {zones.map((z) => <option key={z.id} value={z.id}>{z.name}</option>)}
            </select>
          </Field>

          <Field label="Customer">
            <select value={form.customerId || ''} onChange={(e) => setForm({ ...form, customerId: Number(e.target.value) || null })} className="input">
              <option value="">-- Select --</option>
              {customers.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </Field>
        </div>
        <div className="flex justify-end gap-2 mt-6">
          <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
          <button type="submit" className="btn-primary">Add Interface</button>
        </div>
      </form>
    </Overlay>
  )
}

// ════════════════════════════════════════════════════════════════════
// Shared Components
// ════════════════════════════════════════════════════════════════════

function Overlay({ children, onClose }: { children: React.ReactNode; onClose: () => void }) {
  return (
    <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50" onClick={onClose}>
      <div className="bg-white rounded-lg shadow-xl max-w-lg w-full mx-4 max-h-[90vh] overflow-auto" onClick={(e) => e.stopPropagation()}>
        {children}
      </div>
    </div>
  )
}

function Field({ label, required, children }: { label: string; required?: boolean; children: React.ReactNode }) {
  return (
    <label className="block">
      <span className="text-sm font-medium text-gray-700">
        {label}{required && <span className="text-red-500 ml-0.5">*</span>}
      </span>
      <div className="mt-1">{children}</div>
    </label>
  )
}

const TYPE_CATEGORY_COLORS: Record<string, string> = {
  Network: 'bg-blue-100 text-blue-800',
  Compute: 'bg-green-100 text-green-800',
  Security: 'bg-red-100 text-red-800',
  Peripheral: 'bg-yellow-100 text-yellow-800',
}

function TypeBadge({ category, name }: { category?: string; name: string }) {
  const colors = TYPE_CATEGORY_COLORS[category || ''] || 'bg-gray-100 text-gray-800'
  return <span className={`text-xs px-1.5 py-0.5 rounded font-medium ${colors}`}>{name}</span>
}
