import { useEffect, useState, useCallback } from 'react'
import {
  dhcpServersApi,
  dhcpFailoversApi,
  sharedNetworksApi,
  dhcpParameterSetsApi,
  dhcpParametersApi,
  dhcpOptionsApi,
  dhcpExportsApi,
  dhcpApi,
} from '../services/api'

type Tab = 'servers' | 'failovers' | 'sharedNetworks' | 'parameterSets' | 'exports'

export default function DhcpPage() {
  const [tab, setTab] = useState<Tab>('servers')

  return (
    <div className="p-6">
      <h2 className="text-xl font-bold mb-4">DHCP Management</h2>

      <div className="flex gap-1 mb-4 border-b">
        {([
          ['servers', 'Servers'],
          ['failovers', 'Failovers'],
          ['sharedNetworks', 'Shared Networks'],
          ['parameterSets', 'Parameter Sets'],
          ['exports', 'Exports'],
        ] as [Tab, string][]).map(([t, label]) => (
          <button
            key={t}
            onClick={() => setTab(t)}
            className={`px-4 py-2 text-sm font-medium border-b-2 -mb-px transition-colors ${
              tab === t
                ? 'border-blue-600 text-blue-600'
                : 'border-transparent text-gray-500 hover:text-gray-700'
            }`}
          >
            {label}
          </button>
        ))}
      </div>

      {tab === 'servers' && <ServersTab />}
      {tab === 'failovers' && <FailoversTab />}
      {tab === 'sharedNetworks' && <SharedNetworksTab />}
      {tab === 'parameterSets' && <ParameterSetsTab />}
      {tab === 'exports' && <ExportsTab />}
    </div>
  )
}

// ════════════════════════════════════════════════════════════════════
// Shared Modal Component
// ════════════════════════════════════════════════════════════════════

function Modal({ title, onClose, children }: { title: string; onClose: () => void; children: React.ReactNode }) {
  return (
    <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50" onClick={onClose}>
      <div className="bg-white rounded-lg shadow-xl w-full max-w-lg max-h-[90vh] overflow-y-auto" onClick={(e) => e.stopPropagation()}>
        <div className="flex items-center justify-between px-4 py-3 border-b">
          <h3 className="font-semibold">{title}</h3>
          <button onClick={onClose} className="text-gray-400 hover:text-gray-600 text-xl">&times;</button>
        </div>
        <div className="p-4">{children}</div>
      </div>
    </div>
  )
}

function Field({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="mb-3">
      <label className="block text-sm font-medium text-gray-700 mb-1">{label}</label>
      {children}
    </div>
  )
}

const inputCls = 'w-full px-3 py-2 border rounded-md text-sm focus:outline-none focus:ring-2 focus:ring-blue-500'
const btnPrimary = 'px-4 py-2 bg-blue-600 text-white text-sm rounded-md hover:bg-blue-700'
const btnSecondary = 'px-4 py-2 bg-gray-100 text-gray-700 text-sm rounded-md hover:bg-gray-200'
const btnDanger = 'px-3 py-1 bg-red-50 text-red-600 text-xs rounded hover:bg-red-100'

// ════════════════════════════════════════════════════════════════════
// SERVERS TAB — tree view with scopes & config export
// ════════════════════════════════════════════════════════════════════

function ServersTab() {
  const [servers, setServers] = useState<any[]>([])
  const [search, setSearch] = useState('')
  const [selected, setSelected] = useState<any | null>(null)
  const [scopes, setScopes] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editing, setEditing] = useState<any | null>(null)
  const [showConfig, setShowConfig] = useState(false)
  const [config, setConfig] = useState('')
  const [error, setError] = useState('')

  const load = useCallback(() => {
    dhcpServersApi.getAll(search || undefined).then((r) => setServers(r.data))
  }, [search])

  useEffect(() => { load() }, [load])

  const selectServer = async (srv: any) => {
    setSelected(srv)
    setShowConfig(false)
    try {
      const r = await dhcpApi.getScopes(srv.id)
      setScopes(r.data)
    } catch {
      setScopes([])
    }
  }

  const handleSave = async (data: any) => {
    try {
      if (editing?.id) {
        await dhcpServersApi.update(editing.id, { ...editing, ...data })
      } else {
        await dhcpServersApi.create(data)
      }
      setShowModal(false)
      setEditing(null)
      load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Error saving server')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this DHCP server?')) return
    await dhcpServersApi.delete(id)
    if (selected?.id === id) { setSelected(null); setScopes([]) }
    load()
  }

  const showExport = async () => {
    if (!selected) return
    try {
      const r = await dhcpApi.exportConfig(selected.id)
      setConfig(r.data)
      setShowConfig(true)
    } catch {
      setConfig('# Error generating configuration')
      setShowConfig(true)
    }
  }

  return (
    <div className="flex gap-4">
      {/* Server list */}
      <div className="w-80 shrink-0">
        <div className="flex items-center gap-2 mb-3">
          <input
            type="text"
            placeholder="Search servers..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="px-3 py-2 border rounded-md text-sm flex-1"
          />
          <button onClick={() => { setEditing(null); setShowModal(true) }} className={btnPrimary}>+ Add</button>
        </div>

        <div className="border rounded-lg">
          <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b">
            DHCP Servers ({servers.length})
          </div>
          <div className="max-h-[60vh] overflow-y-auto">
            {servers.map((srv) => (
              <div
                key={srv.id}
                onClick={() => selectServer(srv)}
                className={`px-3 py-2 border-b cursor-pointer hover:bg-blue-50 text-sm ${
                  selected?.id === srv.id ? 'bg-blue-50 border-l-4 border-l-blue-600' : ''
                }`}
              >
                <div className="font-medium">{srv.name}</div>
                <div className="text-gray-500 text-xs font-mono">{srv.ipAddress || '-'}</div>
              </div>
            ))}
            {servers.length === 0 && (
              <div className="px-3 py-8 text-center text-gray-400 text-sm">No DHCP servers</div>
            )}
          </div>
        </div>
      </div>

      {/* Detail panel */}
      <div className="flex-1 min-w-0">
        {selected ? (
          <>
            <div className="border rounded-lg mb-4">
              <div className="bg-gray-100 px-4 py-3 border-b flex items-center justify-between">
                <div>
                  <span className="font-semibold">{selected.name}</span>
                  <span className="text-gray-500 text-sm ml-3 font-mono">{selected.ipAddress}</span>
                </div>
                <div className="flex gap-2">
                  <button onClick={showExport} className={btnSecondary}>Export Config</button>
                  <button onClick={() => { setEditing(selected); setShowModal(true) }} className={btnSecondary}>Edit</button>
                  <button onClick={() => handleDelete(selected.id)} className={btnDanger}>Delete</button>
                </div>
              </div>
              <div className="p-4 text-sm">
                <div className="grid grid-cols-2 gap-2">
                  <div><span className="text-gray-500">Description:</span> {selected.description || '-'}</div>
                  <div><span className="text-gray-500">Node:</span> {selected.node?.name || '-'}</div>
                  <div><span className="text-gray-500">Customer:</span> {selected.customer?.name || '-'}</div>
                </div>
              </div>
            </div>

            {/* Config preview */}
            {showConfig && (
              <div className="border rounded-lg mb-4">
                <div className="bg-gray-800 text-gray-200 px-4 py-2 text-sm font-semibold rounded-t-lg flex items-center justify-between">
                  <span>dhcpd.conf — {selected.name}</span>
                  <button
                    onClick={() => {
                      const blob = new Blob([config], { type: 'text/plain' })
                      const a = document.createElement('a')
                      a.href = URL.createObjectURL(blob)
                      a.download = `dhcpd-${selected.name}.conf`
                      a.click()
                    }}
                    className="px-3 py-1 bg-gray-600 text-white text-xs rounded hover:bg-gray-500"
                  >
                    Download
                  </button>
                </div>
                <pre className="bg-gray-900 text-green-400 p-4 text-xs font-mono overflow-x-auto max-h-96 overflow-y-auto rounded-b-lg">
                  {config}
                </pre>
              </div>
            )}

            {/* Scopes / Subnets */}
            <div className="border rounded-lg">
              <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b">
                Subnets / Scopes ({scopes.length})
              </div>
              <table className="w-full text-sm">
                <thead className="bg-gray-50">
                  <tr>
                    <th className="px-3 py-2 text-left">Subnet</th>
                    <th className="px-3 py-2 text-left">Gateway</th>
                    <th className="px-3 py-2 text-left">Shared Network</th>
                    <th className="px-3 py-2 text-left">Failover</th>
                    <th className="px-3 py-2 text-left">Lease Time</th>
                    <th className="px-3 py-2 text-left">Ranges</th>
                  </tr>
                </thead>
                <tbody>
                  {scopes.map((s: any) => (
                    <tr key={s.id} className="border-t hover:bg-gray-50">
                      <td className="px-3 py-2 font-mono">{s.subnet}</td>
                      <td className="px-3 py-2 font-mono">{s.gateway || '-'}</td>
                      <td className="px-3 py-2">{s.sharedNetworkName || '-'}</td>
                      <td className="px-3 py-2">{s.failoverName || '-'}</td>
                      <td className="px-3 py-2">{s.dhcpLeaseTime ? `${s.dhcpLeaseTime}s` : '-'}</td>
                      <td className="px-3 py-2">
                        {s.ranges?.map((r: any) => (
                          <div key={r.id} className="font-mono text-xs">
                            {r.begin} - {r.end}
                            {r.dynamic && <span className="ml-1 text-blue-600">(dynamic)</span>}
                          </div>
                        ))}
                      </td>
                    </tr>
                  ))}
                  {scopes.length === 0 && (
                    <tr>
                      <td colSpan={6} className="px-3 py-8 text-center text-gray-400">
                        No subnets assigned to this server
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
          </>
        ) : (
          <div className="text-center text-gray-400 mt-20">Select a DHCP server to view details</div>
        )}
      </div>

      {/* Server modal */}
      {showModal && (
        <ServerModal
          server={editing}
          error={error}
          onSave={handleSave}
          onClose={() => { setShowModal(false); setError('') }}
        />
      )}
    </div>
  )
}

function ServerModal({ server, error, onSave, onClose }: { server: any; error: string; onSave: (data: any) => void; onClose: () => void }) {
  const [name, setName] = useState(server?.name || '')
  const [ipAddress, setIpAddress] = useState(server?.ipAddress || '')
  const [description, setDescription] = useState(server?.description || '')

  return (
    <Modal title={server?.id ? 'Edit DHCP Server' : 'New DHCP Server'} onClose={onClose}>
      {error && <div className="mb-3 p-2 bg-red-50 text-red-700 text-sm rounded">{error}</div>}
      <Field label="Name">
        <input value={name} onChange={(e) => setName(e.target.value)} className={inputCls} />
      </Field>
      <Field label="IP Address">
        <input value={ipAddress} onChange={(e) => setIpAddress(e.target.value)} className={inputCls} placeholder="10.0.0.1" />
      </Field>
      <Field label="Description">
        <input value={description} onChange={(e) => setDescription(e.target.value)} className={inputCls} />
      </Field>
      <div className="flex justify-end gap-2 mt-4">
        <button onClick={onClose} className={btnSecondary}>Cancel</button>
        <button onClick={() => onSave({ name, ipAddress, description })} className={btnPrimary}>Save</button>
      </div>
    </Modal>
  )
}

// ════════════════════════════════════════════════════════════════════
// FAILOVERS TAB
// ════════════════════════════════════════════════════════════════════

function FailoversTab() {
  const [failovers, setFailovers] = useState<any[]>([])
  const [servers, setServers] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editing, setEditing] = useState<any | null>(null)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    dhcpFailoversApi.getAll().then((r) => setFailovers(r.data))
    dhcpServersApi.getAll().then((r) => setServers(r.data))
  }, [])

  useEffect(() => { load() }, [load])

  const handleSave = async (data: any) => {
    try {
      if (editing?.id) {
        await dhcpFailoversApi.update(editing.id, { ...editing, ...data })
      } else {
        await dhcpFailoversApi.create(data)
      }
      setShowModal(false)
      setEditing(null)
      load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Error saving failover')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this failover?')) return
    await dhcpFailoversApi.delete(id)
    load()
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-3">
        <span className="text-sm text-gray-500">{failovers.length} failover(s)</span>
        <button onClick={() => { setEditing(null); setShowModal(true) }} className={btnPrimary}>+ Add Failover</button>
      </div>

      <div className="border rounded-lg">
        <table className="w-full text-sm">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-3 py-2 text-left">Name</th>
              <th className="px-3 py-2 text-left">Primary Server</th>
              <th className="px-3 py-2 text-left">Secondary Server</th>
              <th className="px-3 py-2 text-left">MCLT</th>
              <th className="px-3 py-2 text-left">Split</th>
              <th className="px-3 py-2 text-left">Port</th>
              <th className="px-3 py-2 text-left">Actions</th>
            </tr>
          </thead>
          <tbody>
            {failovers.map((fo) => (
              <tr key={fo.id} className="border-t hover:bg-gray-50">
                <td className="px-3 py-2 font-medium">{fo.name}</td>
                <td className="px-3 py-2">{fo.primaryServer?.name || '-'}</td>
                <td className="px-3 py-2">{fo.secondaryServer?.name || '-'}</td>
                <td className="px-3 py-2">{fo.mcltSeconds}s</td>
                <td className="px-3 py-2">{fo.splitRatio}/256</td>
                <td className="px-3 py-2">{fo.port}/{fo.peerPort}</td>
                <td className="px-3 py-2">
                  <div className="flex gap-1">
                    <button onClick={() => { setEditing(fo); setShowModal(true) }} className="px-2 py-1 text-xs bg-gray-100 rounded hover:bg-gray-200">Edit</button>
                    <button onClick={() => handleDelete(fo.id)} className={btnDanger}>Delete</button>
                  </div>
                </td>
              </tr>
            ))}
            {failovers.length === 0 && (
              <tr><td colSpan={7} className="px-3 py-8 text-center text-gray-400">No failovers configured</td></tr>
            )}
          </tbody>
        </table>
      </div>

      {showModal && (
        <FailoverModal
          failover={editing}
          servers={servers}
          error={error}
          onSave={handleSave}
          onClose={() => { setShowModal(false); setError('') }}
        />
      )}
    </div>
  )
}

function FailoverModal({ failover, servers, error, onSave, onClose }: {
  failover: any; servers: any[]; error: string; onSave: (data: any) => void; onClose: () => void
}) {
  const [name, setName] = useState(failover?.name || '')
  const [primaryServerId, setPrimaryServerId] = useState(failover?.primaryServerId || '')
  const [secondaryServerId, setSecondaryServerId] = useState(failover?.secondaryServerId || '')
  const [mcltSeconds, setMclt] = useState(failover?.mcltSeconds ?? 3600)
  const [splitRatio, setSplit] = useState(failover?.splitRatio ?? 254)
  const [maxResponseDelay, setMaxResp] = useState(failover?.maxResponseDelay ?? 60)
  const [maxUnackedUpdates, setMaxUnacked] = useState(failover?.maxUnackedUpdates ?? 10)
  const [loadBalanceMaxSeconds, setLbMax] = useState(failover?.loadBalanceMaxSeconds ?? 3)
  const [port, setPort] = useState(failover?.port ?? 647)
  const [peerPort, setPeerPort] = useState(failover?.peerPort ?? 647)

  return (
    <Modal title={failover?.id ? 'Edit Failover' : 'New Failover'} onClose={onClose}>
      {error && <div className="mb-3 p-2 bg-red-50 text-red-700 text-sm rounded">{error}</div>}
      <Field label="Name">
        <input value={name} onChange={(e) => setName(e.target.value)} className={inputCls} />
      </Field>
      <div className="grid grid-cols-2 gap-3">
        <Field label="Primary Server">
          <select value={primaryServerId} onChange={(e) => setPrimaryServerId(Number(e.target.value))} className={inputCls}>
            <option value="">-- Select --</option>
            {servers.map((s) => <option key={s.id} value={s.id}>{s.name} ({s.ipAddress})</option>)}
          </select>
        </Field>
        <Field label="Secondary Server">
          <select value={secondaryServerId} onChange={(e) => setSecondaryServerId(Number(e.target.value))} className={inputCls}>
            <option value="">-- Select --</option>
            {servers.map((s) => <option key={s.id} value={s.id}>{s.name} ({s.ipAddress})</option>)}
          </select>
        </Field>
      </div>
      <div className="grid grid-cols-3 gap-3">
        <Field label="MCLT (sec)">
          <input type="number" value={mcltSeconds} onChange={(e) => setMclt(Number(e.target.value))} className={inputCls} />
        </Field>
        <Field label="Split (0-256)">
          <input type="number" value={splitRatio} onChange={(e) => setSplit(Number(e.target.value))} className={inputCls} min={0} max={256} />
        </Field>
        <Field label="Max Resp Delay">
          <input type="number" value={maxResponseDelay} onChange={(e) => setMaxResp(Number(e.target.value))} className={inputCls} />
        </Field>
      </div>
      <div className="grid grid-cols-3 gap-3">
        <Field label="Max Unacked">
          <input type="number" value={maxUnackedUpdates} onChange={(e) => setMaxUnacked(Number(e.target.value))} className={inputCls} />
        </Field>
        <Field label="Port">
          <input type="number" value={port} onChange={(e) => setPort(Number(e.target.value))} className={inputCls} />
        </Field>
        <Field label="Peer Port">
          <input type="number" value={peerPort} onChange={(e) => setPeerPort(Number(e.target.value))} className={inputCls} />
        </Field>
      </div>
      <Field label="LB Max Seconds">
        <input type="number" value={loadBalanceMaxSeconds} onChange={(e) => setLbMax(Number(e.target.value))} className={inputCls} />
      </Field>
      <div className="flex justify-end gap-2 mt-4">
        <button onClick={onClose} className={btnSecondary}>Cancel</button>
        <button
          onClick={() => onSave({
            name, primaryServerId: primaryServerId || null, secondaryServerId: secondaryServerId || null,
            mcltSeconds, splitRatio, maxResponseDelay, maxUnackedUpdates, loadBalanceMaxSeconds, port, peerPort
          })}
          className={btnPrimary}
        >Save</button>
      </div>
    </Modal>
  )
}

// ════════════════════════════════════════════════════════════════════
// SHARED NETWORKS TAB
// ════════════════════════════════════════════════════════════════════

function SharedNetworksTab() {
  const [networks, setNetworks] = useState<any[]>([])
  const [failovers, setFailovers] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editing, setEditing] = useState<any | null>(null)
  const [selected, setSelected] = useState<any | null>(null)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    sharedNetworksApi.getAll().then((r) => setNetworks(r.data))
    dhcpFailoversApi.getAll().then((r) => setFailovers(r.data))
  }, [])

  useEffect(() => { load() }, [load])

  const selectNetwork = async (sn: any) => {
    const r = await sharedNetworksApi.get(sn.id)
    setSelected(r.data)
  }

  const handleSave = async (data: any) => {
    try {
      if (editing?.id) {
        await sharedNetworksApi.update(editing.id, { ...editing, ...data })
      } else {
        await sharedNetworksApi.create(data)
      }
      setShowModal(false)
      setEditing(null)
      load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Error saving shared network')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this shared network?')) return
    await sharedNetworksApi.delete(id)
    if (selected?.id === id) setSelected(null)
    load()
  }

  return (
    <div className="flex gap-4">
      <div className="w-80 shrink-0">
        <div className="flex items-center justify-between mb-3">
          <span className="text-sm text-gray-500">{networks.length} shared network(s)</span>
          <button onClick={() => { setEditing(null); setShowModal(true) }} className={btnPrimary}>+ Add</button>
        </div>
        <div className="border rounded-lg">
          <div className="max-h-[60vh] overflow-y-auto">
            {networks.map((sn) => (
              <div
                key={sn.id}
                onClick={() => selectNetwork(sn)}
                className={`px-3 py-2 border-b cursor-pointer hover:bg-blue-50 text-sm ${
                  selected?.id === sn.id ? 'bg-blue-50 border-l-4 border-l-blue-600' : ''
                }`}
              >
                <div className="font-medium">{sn.name}</div>
                <div className="text-gray-500 text-xs">
                  {sn.failover?.name ? `Failover: ${sn.failover.name}` : 'No failover'}
                </div>
              </div>
            ))}
            {networks.length === 0 && (
              <div className="px-3 py-8 text-center text-gray-400 text-sm">No shared networks</div>
            )}
          </div>
        </div>
      </div>

      <div className="flex-1 min-w-0">
        {selected ? (
          <div className="border rounded-lg">
            <div className="bg-gray-100 px-4 py-3 border-b flex items-center justify-between">
              <span className="font-semibold">{selected.name}</span>
              <div className="flex gap-2">
                <button onClick={() => { setEditing(selected); setShowModal(true) }} className={btnSecondary}>Edit</button>
                <button onClick={() => handleDelete(selected.id)} className={btnDanger}>Delete</button>
              </div>
            </div>
            <div className="p-4 text-sm">
              <div className="grid grid-cols-2 gap-2 mb-4">
                <div><span className="text-gray-500">Description:</span> {selected.description || '-'}</div>
                <div><span className="text-gray-500">Failover:</span> {selected.failover?.name || '-'}</div>
                <div><span className="text-gray-500">Customer:</span> {selected.customer?.name || '-'}</div>
              </div>

              <h4 className="font-semibold mb-2">Subnets ({selected.ipBands?.length || 0})</h4>
              <table className="w-full text-sm">
                <thead className="bg-gray-50">
                  <tr>
                    <th className="px-3 py-2 text-left">Subnet</th>
                    <th className="px-3 py-2 text-left">Gateway</th>
                    <th className="px-3 py-2 text-left">Lease Time</th>
                  </tr>
                </thead>
                <tbody>
                  {(selected.ipBands || []).map((b: any) => (
                    <tr key={b.id} className="border-t">
                      <td className="px-3 py-2 font-mono">{b.ipAddress}/{b.cidr}</td>
                      <td className="px-3 py-2 font-mono">{b.gateway || '-'}</td>
                      <td className="px-3 py-2">{b.dhcpLeaseTime ? `${b.dhcpLeaseTime}s` : '-'}</td>
                    </tr>
                  ))}
                  {(!selected.ipBands || selected.ipBands.length === 0) && (
                    <tr><td colSpan={3} className="px-3 py-4 text-center text-gray-400">No subnets in this shared network</td></tr>
                  )}
                </tbody>
              </table>
            </div>
          </div>
        ) : (
          <div className="text-center text-gray-400 mt-20">Select a shared network</div>
        )}
      </div>

      {showModal && (
        <Modal title={editing?.id ? 'Edit Shared Network' : 'New Shared Network'} onClose={() => { setShowModal(false); setError('') }}>
          {error && <div className="mb-3 p-2 bg-red-50 text-red-700 text-sm rounded">{error}</div>}
          <SharedNetworkForm
            initial={editing}
            failovers={failovers}
            onSave={handleSave}
            onClose={() => { setShowModal(false); setError('') }}
          />
        </Modal>
      )}
    </div>
  )
}

function SharedNetworkForm({ initial, failovers, onSave, onClose }: {
  initial: any; failovers: any[]; onSave: (data: any) => void; onClose: () => void
}) {
  const [name, setName] = useState(initial?.name || '')
  const [description, setDescription] = useState(initial?.description || '')
  const [failoverId, setFailoverId] = useState(initial?.failoverId || '')

  return (
    <>
      <Field label="Name">
        <input value={name} onChange={(e) => setName(e.target.value)} className={inputCls} />
      </Field>
      <Field label="Description">
        <input value={description} onChange={(e) => setDescription(e.target.value)} className={inputCls} />
      </Field>
      <Field label="Failover">
        <select value={failoverId} onChange={(e) => setFailoverId(e.target.value ? Number(e.target.value) : null)} className={inputCls}>
          <option value="">-- None --</option>
          {failovers.map((f) => <option key={f.id} value={f.id}>{f.name}</option>)}
        </select>
      </Field>
      <div className="flex justify-end gap-2 mt-4">
        <button onClick={onClose} className={btnSecondary}>Cancel</button>
        <button onClick={() => onSave({ name, description, failoverId: failoverId || null })} className={btnPrimary}>Save</button>
      </div>
    </>
  )
}

// ════════════════════════════════════════════════════════════════════
// PARAMETER SETS TAB
// ════════════════════════════════════════════════════════════════════

function ParameterSetsTab() {
  const [sets, setSets] = useState<any[]>([])
  const [params, setParams] = useState<any[]>([])
  const [options, setOptions] = useState<any[]>([])
  const [selected, setSelected] = useState<any | null>(null)
  const [showModal, setShowModal] = useState(false)
  const [editing, setEditing] = useState<any | null>(null)
  const [showParamModal, setShowParamModal] = useState(false)
  const [showOptionModal, setShowOptionModal] = useState(false)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    dhcpParameterSetsApi.getAll().then((r) => setSets(r.data))
    dhcpParametersApi.getAll().then((r) => setParams(r.data))
    dhcpOptionsApi.getAll().then((r) => setOptions(r.data))
  }, [])

  useEffect(() => { load() }, [load])

  const selectSet = async (ps: any) => {
    const r = await dhcpParameterSetsApi.get(ps.id)
    setSelected(r.data)
  }

  const handleSave = async (data: any) => {
    try {
      if (editing?.id) {
        await dhcpParameterSetsApi.update(editing.id, data)
      } else {
        await dhcpParameterSetsApi.create(data)
      }
      setShowModal(false)
      setEditing(null)
      load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Error saving parameter set')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this parameter set?')) return
    await dhcpParameterSetsApi.delete(id)
    if (selected?.id === id) setSelected(null)
    load()
  }

  const handleSaveParam = async (data: any) => {
    try {
      await dhcpParametersApi.create(data)
      setShowParamModal(false)
      load()
    } catch (e: any) {
      setError(e.response?.data || 'Error saving parameter')
    }
  }

  const handleSaveOption = async (data: any) => {
    try {
      await dhcpOptionsApi.create(data)
      setShowOptionModal(false)
      load()
    } catch (e: any) {
      setError(e.response?.data || 'Error saving option')
    }
  }

  return (
    <div className="flex gap-4">
      <div className="w-80 shrink-0">
        <div className="flex items-center gap-2 mb-3">
          <button onClick={() => { setEditing(null); setShowModal(true) }} className={btnPrimary}>+ Parameter Set</button>
          <button onClick={() => setShowParamModal(true)} className={btnSecondary}>+ Param</button>
          <button onClick={() => setShowOptionModal(true)} className={btnSecondary}>+ Option</button>
        </div>

        <div className="border rounded-lg">
          <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b">
            Parameter Sets ({sets.length})
          </div>
          <div className="max-h-[60vh] overflow-y-auto">
            {sets.map((ps) => (
              <div
                key={ps.id}
                onClick={() => selectSet(ps)}
                className={`px-3 py-2 border-b cursor-pointer hover:bg-blue-50 text-sm ${
                  selected?.id === ps.id ? 'bg-blue-50 border-l-4 border-l-blue-600' : ''
                }`}
              >
                <div className="font-medium">{ps.name}</div>
                <div className="text-xs text-gray-500">
                  {ps.isOptionSet ? 'Option Set' : 'Parameter Set'}
                  {ps.setType ? ` (${ps.setType.name})` : ''}
                </div>
              </div>
            ))}
            {sets.length === 0 && (
              <div className="px-3 py-8 text-center text-gray-400 text-sm">No parameter sets</div>
            )}
          </div>
        </div>
      </div>

      <div className="flex-1 min-w-0">
        {selected ? (
          <div className="border rounded-lg">
            <div className="bg-gray-100 px-4 py-3 border-b flex items-center justify-between">
              <div>
                <span className="font-semibold">{selected.name}</span>
                <span className="ml-2 px-2 py-0.5 bg-blue-100 text-blue-700 text-xs rounded">
                  {selected.isOptionSet ? 'Option Set' : 'Parameter Set'}
                </span>
              </div>
              <div className="flex gap-2">
                <button onClick={() => { setEditing(selected); setShowModal(true) }} className={btnSecondary}>Edit</button>
                <button onClick={() => handleDelete(selected.id)} className={btnDanger}>Delete</button>
              </div>
            </div>
            <div className="p-4 text-sm">
              {selected.description && <p className="text-gray-600 mb-3">{selected.description}</p>}

              {/* Parameters in set */}
              {selected.params?.length > 0 && (
                <div className="mb-4">
                  <h4 className="font-semibold mb-2">Parameters ({selected.params.length})</h4>
                  <table className="w-full text-sm border">
                    <thead className="bg-gray-50">
                      <tr>
                        <th className="px-3 py-1 text-left">Name</th>
                        <th className="px-3 py-1 text-left">Value</th>
                        <th className="px-3 py-1 text-left">Default</th>
                      </tr>
                    </thead>
                    <tbody>
                      {selected.params.map((p: any) => (
                        <tr key={p.id} className="border-t">
                          <td className="px-3 py-1 font-mono">{p.parameter?.name}</td>
                          <td className="px-3 py-1 font-mono text-blue-700">{p.value || '-'}</td>
                          <td className="px-3 py-1 text-gray-400 font-mono">{p.parameter?.value || '-'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              {/* Options in set */}
              {selected.options?.length > 0 && (
                <div>
                  <h4 className="font-semibold mb-2">Options ({selected.options.length})</h4>
                  <table className="w-full text-sm border">
                    <thead className="bg-gray-50">
                      <tr>
                        <th className="px-3 py-1 text-left">Option</th>
                        <th className="px-3 py-1 text-left">Code</th>
                        <th className="px-3 py-1 text-left">Value</th>
                        <th className="px-3 py-1 text-left">Condition</th>
                      </tr>
                    </thead>
                    <tbody>
                      {selected.options.map((o: any) => (
                        <tr key={o.id} className="border-t">
                          <td className="px-3 py-1 font-mono">{o.option?.name}</td>
                          <td className="px-3 py-1">{o.option?.code}</td>
                          <td className="px-3 py-1 font-mono text-blue-700">{o.value || '-'}</td>
                          <td className="px-3 py-1 text-gray-400">{o.condition || '-'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              {(!selected.params?.length && !selected.options?.length) && (
                <div className="text-gray-400 text-center py-4">No parameters or options assigned yet</div>
              )}
            </div>
          </div>
        ) : (
          <div className="text-center text-gray-400 mt-20">Select a parameter set to view details</div>
        )}
      </div>

      {/* Parameter Set Modal */}
      {showModal && (
        <Modal title={editing?.id ? 'Edit Parameter Set' : 'New Parameter Set'} onClose={() => { setShowModal(false); setError('') }}>
          {error && <div className="mb-3 p-2 bg-red-50 text-red-700 text-sm rounded">{error}</div>}
          <ParameterSetForm
            initial={editing}
            params={params}
            options={options}
            onSave={handleSave}
            onClose={() => { setShowModal(false); setError('') }}
          />
        </Modal>
      )}

      {/* New Parameter Modal */}
      {showParamModal && (
        <Modal title="New DHCP Parameter" onClose={() => setShowParamModal(false)}>
          <NewParamForm onSave={handleSaveParam} onClose={() => setShowParamModal(false)} />
        </Modal>
      )}

      {/* New Option Modal */}
      {showOptionModal && (
        <Modal title="New DHCP Option" onClose={() => setShowOptionModal(false)}>
          <NewOptionForm onSave={handleSaveOption} onClose={() => setShowOptionModal(false)} />
        </Modal>
      )}
    </div>
  )
}

function ParameterSetForm({ initial, params, options, onSave, onClose }: {
  initial: any; params: any[]; options: any[]; onSave: (data: any) => void; onClose: () => void
}) {
  const [name, setName] = useState(initial?.name || '')
  const [description, setDescription] = useState(initial?.description || '')
  const [isOptionSet, setIsOptionSet] = useState(initial?.isOptionSet || false)
  const [selectedParams, setSelectedParams] = useState<{ parameterId: number; value: string }[]>(
    initial?.params?.map((p: any) => ({ parameterId: p.parameterId, value: p.value || '' })) || []
  )
  const [selectedOptions, setSelectedOptions] = useState<{ optionId: number; value: string; condition: string }[]>(
    initial?.options?.map((o: any) => ({ optionId: o.optionId, value: o.value || '', condition: o.condition || '' })) || []
  )

  const addParam = () => {
    if (params.length > 0)
      setSelectedParams([...selectedParams, { parameterId: params[0].id, value: '' }])
  }

  const addOption = () => {
    if (options.length > 0)
      setSelectedOptions([...selectedOptions, { optionId: options[0].id, value: '', condition: '' }])
  }

  return (
    <>
      <Field label="Name">
        <input value={name} onChange={(e) => setName(e.target.value)} className={inputCls} />
      </Field>
      <Field label="Description">
        <input value={description} onChange={(e) => setDescription(e.target.value)} className={inputCls} />
      </Field>
      <Field label="Type">
        <select value={isOptionSet ? 'option' : 'param'} onChange={(e) => setIsOptionSet(e.target.value === 'option')} className={inputCls}>
          <option value="param">Parameter Set</option>
          <option value="option">Option Set</option>
        </select>
      </Field>

      {/* Parameters */}
      {!isOptionSet && (
        <div className="mb-3">
          <div className="flex items-center justify-between mb-1">
            <label className="text-sm font-medium text-gray-700">Parameters</label>
            <button onClick={addParam} className="text-xs text-blue-600 hover:underline">+ Add</button>
          </div>
          {selectedParams.map((sp, i) => (
            <div key={i} className="flex gap-2 mb-1">
              <select
                value={sp.parameterId}
                onChange={(e) => {
                  const arr = [...selectedParams]
                  arr[i].parameterId = Number(e.target.value)
                  setSelectedParams(arr)
                }}
                className="flex-1 px-2 py-1 border rounded text-sm"
              >
                {params.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
              </select>
              <input
                value={sp.value}
                onChange={(e) => {
                  const arr = [...selectedParams]
                  arr[i].value = e.target.value
                  setSelectedParams(arr)
                }}
                placeholder="Override value"
                className="w-32 px-2 py-1 border rounded text-sm"
              />
              <button
                onClick={() => setSelectedParams(selectedParams.filter((_, j) => j !== i))}
                className="text-red-500 text-sm hover:text-red-700"
              >&times;</button>
            </div>
          ))}
        </div>
      )}

      {/* Options */}
      {isOptionSet && (
        <div className="mb-3">
          <div className="flex items-center justify-between mb-1">
            <label className="text-sm font-medium text-gray-700">Options</label>
            <button onClick={addOption} className="text-xs text-blue-600 hover:underline">+ Add</button>
          </div>
          {selectedOptions.map((so, i) => (
            <div key={i} className="flex gap-2 mb-1">
              <select
                value={so.optionId}
                onChange={(e) => {
                  const arr = [...selectedOptions]
                  arr[i].optionId = Number(e.target.value)
                  setSelectedOptions(arr)
                }}
                className="flex-1 px-2 py-1 border rounded text-sm"
              >
                {options.map((o) => <option key={o.id} value={o.id}>{o.name} ({o.code})</option>)}
              </select>
              <input
                value={so.value}
                onChange={(e) => {
                  const arr = [...selectedOptions]
                  arr[i].value = e.target.value
                  setSelectedOptions(arr)
                }}
                placeholder="Value"
                className="w-28 px-2 py-1 border rounded text-sm"
              />
              <button
                onClick={() => setSelectedOptions(selectedOptions.filter((_, j) => j !== i))}
                className="text-red-500 text-sm hover:text-red-700"
              >&times;</button>
            </div>
          ))}
        </div>
      )}

      <div className="flex justify-end gap-2 mt-4">
        <button onClick={onClose} className={btnSecondary}>Cancel</button>
        <button onClick={() => onSave({
          name, description, isOptionSet,
          params: selectedParams.map((p) => ({ parameterId: p.parameterId, value: p.value || null })),
          options: selectedOptions.map((o) => ({ optionId: o.optionId, value: o.value || null, condition: o.condition || null })),
        })} className={btnPrimary}>Save</button>
      </div>
    </>
  )
}

function NewParamForm({ onSave, onClose }: { onSave: (data: any) => void; onClose: () => void }) {
  const [name, setName] = useState('')
  const [value, setValue] = useState('')
  const [description, setDescription] = useState('')

  return (
    <>
      <Field label="Name (ISC directive)">
        <input value={name} onChange={(e) => setName(e.target.value)} className={inputCls} placeholder="default-lease-time" />
      </Field>
      <Field label="Default Value">
        <input value={value} onChange={(e) => setValue(e.target.value)} className={inputCls} placeholder="86400" />
      </Field>
      <Field label="Description">
        <input value={description} onChange={(e) => setDescription(e.target.value)} className={inputCls} />
      </Field>
      <div className="flex justify-end gap-2 mt-4">
        <button onClick={onClose} className={btnSecondary}>Cancel</button>
        <button onClick={() => onSave({ name, value: value || null, description: description || null })} className={btnPrimary}>Save</button>
      </div>
    </>
  )
}

function NewOptionForm({ onSave, onClose }: { onSave: (data: any) => void; onClose: () => void }) {
  const [name, setName] = useState('')
  const [code, setCode] = useState(0)
  const [description, setDescription] = useState('')
  const [type, setType] = useState('')

  return (
    <>
      <Field label="Name">
        <input value={name} onChange={(e) => setName(e.target.value)} className={inputCls} placeholder="domain-name-servers" />
      </Field>
      <div className="grid grid-cols-2 gap-3">
        <Field label="Code">
          <input type="number" value={code} onChange={(e) => setCode(Number(e.target.value))} className={inputCls} />
        </Field>
        <Field label="Type">
          <input value={type} onChange={(e) => setType(e.target.value)} className={inputCls} placeholder="ip-address" />
        </Field>
      </div>
      <Field label="Description">
        <input value={description} onChange={(e) => setDescription(e.target.value)} className={inputCls} />
      </Field>
      <div className="flex justify-end gap-2 mt-4">
        <button onClick={onClose} className={btnSecondary}>Cancel</button>
        <button onClick={() => onSave({ name, code, type: type || null, description: description || null })} className={btnPrimary}>Save</button>
      </div>
    </>
  )
}

// ════════════════════════════════════════════════════════════════════
// EXPORTS TAB
// ════════════════════════════════════════════════════════════════════

function ExportsTab() {
  const [exports, setExports] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editing, setEditing] = useState<any | null>(null)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    dhcpExportsApi.getAll().then((r) => setExports(r.data))
  }, [])

  useEffect(() => { load() }, [load])

  const handleSave = async (data: any) => {
    try {
      if (editing?.id) {
        await dhcpExportsApi.update(editing.id, { ...editing, ...data })
      } else {
        await dhcpExportsApi.create(data)
      }
      setShowModal(false)
      setEditing(null)
      load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Error saving export')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this export configuration?')) return
    await dhcpExportsApi.delete(id)
    load()
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-3">
        <span className="text-sm text-gray-500">{exports.length} export(s)</span>
        <button onClick={() => { setEditing(null); setShowModal(true) }} className={btnPrimary}>+ Add Export</button>
      </div>

      <div className="border rounded-lg">
        <table className="w-full text-sm">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-3 py-2 text-left">Name</th>
              <th className="px-3 py-2 text-left">Format</th>
              <th className="px-3 py-2 text-left">Output Path</th>
              <th className="px-3 py-2 text-left">DDNS</th>
              <th className="px-3 py-2 text-left">DDNS Key</th>
              <th className="px-3 py-2 text-left">Parameter Sets</th>
              <th className="px-3 py-2 text-left">Actions</th>
            </tr>
          </thead>
          <tbody>
            {exports.map((exp) => (
              <tr key={exp.id} className="border-t hover:bg-gray-50">
                <td className="px-3 py-2 font-medium">{exp.name}</td>
                <td className="px-3 py-2">{exp.exportFormat || 'ISC'}</td>
                <td className="px-3 py-2 font-mono text-xs">{exp.outputPath || '-'}</td>
                <td className="px-3 py-2">
                  {exp.ddnsUpdates ? (
                    <span className="px-2 py-0.5 bg-green-100 text-green-700 text-xs rounded">On</span>
                  ) : (
                    <span className="px-2 py-0.5 bg-gray-100 text-gray-500 text-xs rounded">Off</span>
                  )}
                </td>
                <td className="px-3 py-2">{exp.ddnsKey?.name || '-'}</td>
                <td className="px-3 py-2">
                  {exp.parameterSets?.map((ps: any) => (
                    <span key={ps.id} className="inline-block mr-1 px-2 py-0.5 bg-blue-50 text-blue-700 text-xs rounded">
                      {ps.parameterSet?.name}
                    </span>
                  ))}
                </td>
                <td className="px-3 py-2">
                  <div className="flex gap-1">
                    <button onClick={() => { setEditing(exp); setShowModal(true) }} className="px-2 py-1 text-xs bg-gray-100 rounded hover:bg-gray-200">Edit</button>
                    <button onClick={() => handleDelete(exp.id)} className={btnDanger}>Delete</button>
                  </div>
                </td>
              </tr>
            ))}
            {exports.length === 0 && (
              <tr><td colSpan={7} className="px-3 py-8 text-center text-gray-400">No export configurations</td></tr>
            )}
          </tbody>
        </table>
      </div>

      {showModal && (
        <Modal title={editing?.id ? 'Edit Export' : 'New Export'} onClose={() => { setShowModal(false); setError('') }}>
          {error && <div className="mb-3 p-2 bg-red-50 text-red-700 text-sm rounded">{error}</div>}
          <ExportForm
            initial={editing}
            onSave={handleSave}
            onClose={() => { setShowModal(false); setError('') }}
          />
        </Modal>
      )}
    </div>
  )
}

function ExportForm({ initial, onSave, onClose }: { initial: any; onSave: (data: any) => void; onClose: () => void }) {
  const [name, setName] = useState(initial?.name || '')
  const [exportFormat, setExportFormat] = useState(initial?.exportFormat || 'ISC')
  const [outputPath, setOutputPath] = useState(initial?.outputPath || '')
  const [logFilePath, setLogFilePath] = useState(initial?.logFilePath || '')
  const [ddnsUpdates, setDdnsUpdates] = useState(initial?.ddnsUpdates || false)
  const [doForwardUpdates, setDoForwardUpdates] = useState(initial?.doForwardUpdates || false)
  const [doReverseUpdates, setDoReverseUpdates] = useState(initial?.doReverseUpdates || false)

  return (
    <>
      <Field label="Name">
        <input value={name} onChange={(e) => setName(e.target.value)} className={inputCls} />
      </Field>
      <div className="grid grid-cols-2 gap-3">
        <Field label="Export Format">
          <select value={exportFormat} onChange={(e) => setExportFormat(e.target.value)} className={inputCls}>
            <option value="ISC">ISC dhcpd</option>
            <option value="KEA">Kea DHCP</option>
            <option value="Windows">Windows DHCP</option>
          </select>
        </Field>
        <Field label="Output Path">
          <input value={outputPath} onChange={(e) => setOutputPath(e.target.value)} className={inputCls} placeholder="/etc/dhcp/dhcpd.conf" />
        </Field>
      </div>
      <Field label="Log File Path">
        <input value={logFilePath} onChange={(e) => setLogFilePath(e.target.value)} className={inputCls} />
      </Field>
      <div className="flex gap-4 mt-2 mb-3">
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" checked={ddnsUpdates} onChange={(e) => setDdnsUpdates(e.target.checked)} />
          DDNS Updates
        </label>
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" checked={doForwardUpdates} onChange={(e) => setDoForwardUpdates(e.target.checked)} />
          Forward Updates
        </label>
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" checked={doReverseUpdates} onChange={(e) => setDoReverseUpdates(e.target.checked)} />
          Reverse Updates
        </label>
      </div>
      <div className="flex justify-end gap-2 mt-4">
        <button onClick={onClose} className={btnSecondary}>Cancel</button>
        <button onClick={() => onSave({
          name, exportFormat, outputPath: outputPath || null, logFilePath: logFilePath || null,
          ddnsUpdates, doForwardUpdates, doReverseUpdates
        })} className={btnPrimary}>Save</button>
      </div>
    </>
  )
}
