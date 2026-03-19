import { useEffect, useState, useCallback } from 'react'
import {
  ipamApi,
  networksApi,
  ipBandsApi,
  ipRangesApi,
  ipAddressesApi,
  routingDomainsApi,
} from '../services/api'

interface TreeNode {
  id: number
  type: 'routingDomain' | 'network' | 'ipBand' | 'ipRange'
  label: string
  description?: string
  ipInfo?: {
    cidr?: number
    gateway?: string
    broadcast?: string
    vlan?: string
    ipCount?: number
    ipCountFree?: number
    dynamic?: boolean
  }
  children?: TreeNode[]
}

type SelectedItem = { type: string; id: number; data?: any } | null
type ModalType = 'createRoutingDomain' | 'createNetwork' | 'editNetwork' | 'createBand' | 'editBand' | 'createRange' | 'editRange' | 'split' | 'join' | 'allocate' | null

export default function IpamPage() {
  const [tree, setTree] = useState<TreeNode[]>([])
  const [expanded, setExpanded] = useState<Set<string>>(new Set())
  const [selected, setSelected] = useState<SelectedItem>(null)
  const [detailData, setDetailData] = useState<any>(null)
  const [ipAddresses, setIpAddresses] = useState<any[]>([])
  const [search, setSearch] = useState('')
  const [searchResults, setSearchResults] = useState<any>(null)
  const [modal, setModal] = useState<ModalType>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const loadTree = useCallback(async () => {
    try {
      const { data } = await ipamApi.getTree()
      setTree(data)
      setLoading(false)
    } catch {
      setError('Failed to load IPAM tree')
      setLoading(false)
    }
  }, [])

  useEffect(() => { loadTree() }, [loadTree])

  // Load detail when selection changes
  useEffect(() => {
    if (!selected) { setDetailData(null); setIpAddresses([]); return }
    const load = async () => {
      try {
        if (selected.type === 'routingDomain') {
          const { data } = await routingDomainsApi.get(selected.id)
          setDetailData(data)
        } else if (selected.type === 'network') {
          const { data } = await networksApi.get(selected.id)
          setDetailData(data)
        } else if (selected.type === 'ipBand') {
          const { data } = await ipBandsApi.get(selected.id)
          setDetailData(data)
        } else if (selected.type === 'ipRange') {
          const { data } = await ipRangesApi.get(selected.id)
          setDetailData(data)
          const ips = await ipAddressesApi.getAll({ ipRangeId: selected.id })
          setIpAddresses(ips.data)
        }
      } catch { /* ignore */ }
    }
    load()
  }, [selected])

  // Global search
  useEffect(() => {
    if (search.length < 2) { setSearchResults(null); return }
    const timer = setTimeout(async () => {
      const { data } = await ipamApi.search(search)
      setSearchResults(data)
    }, 300)
    return () => clearTimeout(timer)
  }, [search])

  const toggleExpand = (key: string) => {
    setExpanded(prev => {
      const next = new Set(prev)
      next.has(key) ? next.delete(key) : next.add(key)
      return next
    })
  }

  const nodeKey = (type: string, id: number) => `${type}-${id}`

  const refresh = async () => {
    await loadTree()
    if (selected?.type === 'ipRange') {
      const { data } = await ipRangesApi.get(selected.id)
      setDetailData(data)
      const ips = await ipAddressesApi.getAll({ ipRangeId: selected.id })
      setIpAddresses(ips.data)
    }
  }

  // Tree rendering
  const renderTreeNode = (node: TreeNode, depth: number = 0) => {
    const key = nodeKey(node.type, node.id)
    const hasChildren = node.children && node.children.length > 0
    const isExpanded = expanded.has(key)
    const isSelected = selected?.type === node.type && selected?.id === node.id

    const icons: Record<string, string> = {
      routingDomain: 'RD',
      network: 'NET',
      ipBand: 'SUB',
      ipRange: 'RNG',
    }

    const colors: Record<string, string> = {
      routingDomain: 'bg-purple-100 text-purple-700',
      network: 'bg-blue-100 text-blue-700',
      ipBand: 'bg-green-100 text-green-700',
      ipRange: 'bg-orange-100 text-orange-700',
    }

    return (
      <div key={key}>
        <div
          className={`flex items-center gap-1.5 py-1 px-2 cursor-pointer text-sm hover:bg-gray-100 rounded ${
            isSelected ? 'bg-blue-50 ring-1 ring-blue-300' : ''
          }`}
          style={{ paddingLeft: `${depth * 16 + 4}px` }}
          onClick={() => { setSelected({ type: node.type, id: node.id, data: node }); if (hasChildren) toggleExpand(key) }}
        >
          {hasChildren ? (
            <span className="w-4 text-center text-xs text-gray-400">{isExpanded ? '▼' : '▶'}</span>
          ) : (
            <span className="w-4" />
          )}
          <span className={`px-1.5 py-0.5 rounded text-[10px] font-bold ${colors[node.type] || ''}`}>
            {icons[node.type]}
          </span>
          <span className="font-mono text-xs">{node.label}</span>
          {node.description && (
            <span className="text-xs text-gray-400 truncate ml-1">({node.description})</span>
          )}
          {node.ipInfo?.ipCountFree !== undefined && node.ipInfo?.ipCountFree !== null && (
            <span className={`ml-auto text-[10px] px-1.5 py-0.5 rounded ${
              node.ipInfo.ipCountFree === 0 ? 'bg-red-100 text-red-600' : 'bg-green-100 text-green-600'
            }`}>
              {node.ipInfo.ipCountFree} free
            </span>
          )}
        </div>
        {isExpanded && hasChildren && (
          <div>{node.children!.map(child => renderTreeNode(child, depth + 1))}</div>
        )}
      </div>
    )
  }

  if (loading) return <div className="p-6 text-gray-500">Loading IPAM data...</div>

  return (
    <div className="flex h-full">
      {/* Left: Tree + Search */}
      <div className="w-96 border-r flex flex-col">
        {/* Global search */}
        <div className="p-3 border-b">
          <input
            type="text"
            placeholder="Search IP, hostname, MAC..."
            value={search}
            onChange={e => setSearch(e.target.value)}
            className="w-full px-3 py-1.5 border rounded text-sm"
          />
        </div>

        {/* Search results overlay */}
        {searchResults && (
          <div className="border-b bg-yellow-50 p-3 max-h-64 overflow-auto">
            <div className="flex justify-between items-center mb-2">
              <span className="text-xs font-bold text-gray-600">Search Results</span>
              <button onClick={() => { setSearch(''); setSearchResults(null) }} className="text-xs text-gray-400 hover:text-gray-600">Clear</button>
            </div>
            {searchResults.networks?.length > 0 && (
              <div className="mb-2">
                <div className="text-[10px] font-bold text-gray-500 mb-1">NETWORKS</div>
                {searchResults.networks.map((n: any) => (
                  <div key={n.id} className="text-xs font-mono py-0.5 cursor-pointer hover:text-blue-600"
                    onClick={() => { setSelected({ type: 'network', id: n.id }); setSearchResults(null); setSearch('') }}>
                    {n.ipAddress}/{n.cidr} - {n.name}
                  </div>
                ))}
              </div>
            )}
            {searchResults.ipRanges?.length > 0 && (
              <div className="mb-2">
                <div className="text-[10px] font-bold text-gray-500 mb-1">RANGES</div>
                {searchResults.ipRanges.map((r: any) => (
                  <div key={r.id} className="text-xs font-mono py-0.5 cursor-pointer hover:text-blue-600"
                    onClick={() => { setSelected({ type: 'ipRange', id: r.id }); setSearchResults(null); setSearch('') }}>
                    {r.begin} - {r.end}
                  </div>
                ))}
              </div>
            )}
            {searchResults.ipAddresses?.length > 0 && (
              <div className="mb-2">
                <div className="text-[10px] font-bold text-gray-500 mb-1">IP ADDRESSES</div>
                {searchResults.ipAddresses.map((a: any) => (
                  <div key={a.id} className="text-xs font-mono py-0.5">
                    {a.address} {a.registered ? '(registered)' : '(free)'} {a.remark && `- ${a.remark}`}
                  </div>
                ))}
              </div>
            )}
            {searchResults.hostnames?.length > 0 && (
              <div className="mb-2">
                <div className="text-[10px] font-bold text-gray-500 mb-1">HOSTNAMES</div>
                {searchResults.hostnames.map((h: any) => (
                  <div key={h.id} className="text-xs py-0.5">{h.name}</div>
                ))}
              </div>
            )}
            {searchResults.macAddresses?.length > 0 && (
              <div>
                <div className="text-[10px] font-bold text-gray-500 mb-1">MAC ADDRESSES</div>
                {searchResults.macAddresses.map((m: any) => (
                  <div key={m.id} className="text-xs font-mono py-0.5">{m.address}</div>
                ))}
              </div>
            )}
            {!searchResults.networks?.length && !searchResults.ipRanges?.length && !searchResults.ipAddresses?.length && (
              <div className="text-xs text-gray-400">No results found</div>
            )}
          </div>
        )}

        {/* Tree */}
        <div className="flex-1 overflow-auto p-2">
          <div className="flex justify-between items-center mb-2 px-1">
            <span className="text-xs font-bold text-gray-500 uppercase">IPAM Hierarchy</span>
            <div className="flex gap-2">
              <button onClick={() => setModal('createRoutingDomain')} className="text-[10px] text-purple-600 hover:text-purple-800 font-medium">+ Routing Domain</button>
              <button onClick={() => setExpanded(new Set())} className="text-[10px] text-gray-400 hover:text-gray-600">Collapse All</button>
            </div>
          </div>
          {tree.map(node => renderTreeNode(node))}
          {tree.length === 0 && !loading && (
            <div className="text-center text-gray-400 text-sm py-8">No data. Load seed data first.</div>
          )}
        </div>
      </div>

      {/* Right: Detail Panel */}
      <div className="flex-1 overflow-auto">
        {!selected ? (
          <div className="flex items-center justify-center h-full text-gray-400">
            <div className="text-center">
              <div className="text-4xl mb-2">🌐</div>
              <div>Select an item from the tree</div>
            </div>
          </div>
        ) : (
          <div className="p-6">
            {error && <div className="bg-red-50 text-red-600 p-3 rounded mb-4 text-sm">{error}</div>}

            {/* Header with actions */}
            <DetailHeader
              selected={selected}
              detailData={detailData}
              onAction={(action) => setModal(action)}
              onRefresh={refresh}
            />

            {/* Detail content by type */}
            {selected.type === 'routingDomain' && detailData && (
              <RoutingDomainDetail data={detailData} />
            )}
            {selected.type === 'network' && detailData && (
              <NetworkDetail data={detailData} />
            )}
            {selected.type === 'ipBand' && detailData && (
              <IpBandDetail data={detailData} />
            )}
            {selected.type === 'ipRange' && detailData && (
              <IpRangeDetail data={detailData} ipAddresses={ipAddresses} />
            )}
          </div>
        )}

        {/* Modals */}
        {modal === 'createRoutingDomain' && (
          <FormModal title="Create Routing Domain" onClose={() => setModal(null)}>
            <RoutingDomainForm
              onSave={async (data) => { await routingDomainsApi.create(data); setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'createNetwork' && selected?.type === 'routingDomain' && (
          <FormModal title="Create Network" onClose={() => setModal(null)}>
            <NetworkForm
              routingDomainId={selected.id}
              onSave={async (data) => { await networksApi.create(data); setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'editNetwork' && selected?.type === 'network' && detailData && (
          <FormModal title="Edit Network" onClose={() => setModal(null)}>
            <NetworkForm
              initial={detailData}
              routingDomainId={detailData.routingDomainId}
              onSave={async (data) => { await networksApi.update(detailData.id, { ...detailData, ...data }); setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'createBand' && selected?.type === 'network' && (
          <FormModal title="Create Subnet (IP Band)" onClose={() => setModal(null)}>
            <IpBandForm
              networkId={selected.id}
              onSave={async (data) => { await ipBandsApi.create(data); setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'editBand' && selected?.type === 'ipBand' && detailData && (
          <FormModal title="Edit Subnet" onClose={() => setModal(null)}>
            <IpBandForm
              initial={detailData}
              networkId={detailData.networkId}
              onSave={async (data) => { await ipBandsApi.update(detailData.id, { ...detailData, ...data }); setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'createRange' && selected?.type === 'ipBand' && (
          <FormModal title="Create IP Range" onClose={() => setModal(null)}>
            <IpRangeForm
              ipBandId={selected.id}
              onSave={async (data) => { await ipRangesApi.create(data); setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'editRange' && selected?.type === 'ipRange' && detailData && (
          <FormModal title="Edit IP Range" onClose={() => setModal(null)}>
            <IpRangeForm
              initial={detailData}
              ipBandId={detailData.ipBandId}
              onSave={async (data) => { await ipRangesApi.update(detailData.id, { ...detailData, ...data }); setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'allocate' && selected?.type === 'ipRange' && (
          <FormModal title="Allocate IP" onClose={() => setModal(null)}>
            <AllocateForm
              rangeId={selected.id}
              onDone={() => { setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'split' && selected?.type === 'ipRange' && detailData && (
          <FormModal title="Split Range" onClose={() => setModal(null)}>
            <SplitForm
              range={detailData}
              onDone={() => { setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
        {modal === 'join' && selected?.type === 'ipRange' && (
          <FormModal title="Join Ranges" onClose={() => setModal(null)}>
            <JoinForm
              currentRangeId={selected.id}
              ipBandId={detailData?.ipBandId}
              onDone={() => { setModal(null); refresh() }}
              onCancel={() => setModal(null)}
            />
          </FormModal>
        )}
      </div>
    </div>
  )
}

// --- Sub-components ---

function DetailHeader({ selected, detailData, onAction, onRefresh }: {
  selected: SelectedItem
  detailData: any
  onAction: (a: ModalType) => void
  onRefresh: () => void
}) {
  if (!selected) return null

  const titles: Record<string, string> = {
    routingDomain: 'Routing Domain',
    network: 'Network',
    ipBand: 'Subnet (IP Band)',
    ipRange: 'IP Range',
  }

  return (
    <div className="flex items-center justify-between mb-6">
      <div>
        <div className="text-xs text-gray-400 uppercase">{titles[selected.type]}</div>
        <h2 className="text-xl font-bold">{selected.data?.label || detailData?.name || detailData?.ipAddress || `#${selected.id}`}</h2>
        {selected.data?.description && <p className="text-sm text-gray-500">{selected.data.description}</p>}
      </div>
      <div className="flex gap-2">
        {selected.type === 'routingDomain' && (
          <ActionButton label="+ Network" onClick={() => onAction('createNetwork')} />
        )}
        {selected.type === 'network' && (
          <>
            <ActionButton label="Edit" onClick={() => onAction('editNetwork')} color="gray" />
            <ActionButton label="+ Subnet" onClick={() => onAction('createBand')} />
          </>
        )}
        {selected.type === 'ipBand' && (
          <>
            <ActionButton label="Edit" onClick={() => onAction('editBand')} color="gray" />
            <ActionButton label="+ Range" onClick={() => onAction('createRange')} />
          </>
        )}
        {selected.type === 'ipRange' && (
          <>
            <ActionButton label="Edit" onClick={() => onAction('editRange')} color="gray" />
            <ActionButton label="Allocate IP" onClick={() => onAction('allocate')} color="green" />
            <ActionButton label="Split" onClick={() => onAction('split')} color="orange" />
            <ActionButton label="Join" onClick={() => onAction('join')} color="purple" />
          </>
        )}
        <button onClick={onRefresh} className="px-2 py-1 text-xs text-gray-400 hover:text-gray-600" title="Refresh">↻</button>
      </div>
    </div>
  )
}

function ActionButton({ label, onClick, color = 'blue' }: { label: string; onClick: () => void; color?: string }) {
  const colors: Record<string, string> = {
    blue: 'bg-blue-600 hover:bg-blue-700 text-white',
    green: 'bg-green-600 hover:bg-green-700 text-white',
    orange: 'bg-orange-500 hover:bg-orange-600 text-white',
    purple: 'bg-purple-600 hover:bg-purple-700 text-white',
    gray: 'bg-gray-200 hover:bg-gray-300 text-gray-700',
  }
  return (
    <button onClick={onClick} className={`px-3 py-1.5 rounded text-xs font-medium ${colors[color]}`}>
      {label}
    </button>
  )
}

function InfoRow({ label, value }: { label: string; value: any }) {
  if (value === undefined || value === null || value === '') return null
  return (
    <div className="flex py-1.5 border-b border-gray-100">
      <span className="w-40 text-xs text-gray-500 font-medium">{label}</span>
      <span className="text-sm font-mono">{String(value)}</span>
    </div>
  )
}

function RoutingDomainDetail({ data }: { data: any }) {
  return (
    <div>
      <InfoRow label="Name" value={data.name} />
      <InfoRow label="Description" value={data.description} />
      <InfoRow label="Node ID" value={data.nodeId} />
      <InfoRow label="Customer ID" value={data.customerId} />
      {data.networks?.length > 0 && (
        <div className="mt-4">
          <h3 className="text-sm font-bold mb-2">Networks ({data.networks.length})</h3>
          <table className="w-full text-sm">
            <thead><tr className="text-left text-xs text-gray-500 border-b">
              <th className="py-1">Address</th><th>Name</th><th>CIDR</th>
            </tr></thead>
            <tbody>
              {data.networks.map((n: any) => (
                <tr key={n.id} className="border-b border-gray-50">
                  <td className="py-1 font-mono">{n.ipAddress}</td>
                  <td>{n.name}</td>
                  <td>/{n.cidr}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}

function NetworkDetail({ data }: { data: any }) {
  return (
    <div>
      <InfoRow label="IP Address" value={data.ipAddress} />
      <InfoRow label="CIDR" value={`/${data.cidr}`} />
      <InfoRow label="IPv6" value={data.ipv6Address} />
      <InfoRow label="Name" value={data.name} />
      <InfoRow label="Description" value={data.description} />
      <InfoRow label="Routing Domain" value={data.routingDomain?.name} />
      {data.ipBands?.length > 0 && (
        <div className="mt-4">
          <h3 className="text-sm font-bold mb-2">Subnets ({data.ipBands.length})</h3>
          <table className="w-full text-sm">
            <thead><tr className="text-left text-xs text-gray-500 border-b">
              <th className="py-1">Subnet</th><th>Gateway</th><th>VLAN</th><th>IPs</th>
            </tr></thead>
            <tbody>
              {data.ipBands.map((b: any) => (
                <tr key={b.id} className="border-b border-gray-50">
                  <td className="py-1 font-mono">{b.ipAddress}/{b.cidr}</td>
                  <td className="font-mono">{b.gateway || '-'}</td>
                  <td>{b.vlan || '-'}</td>
                  <td>{b.ipCount}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}

function IpBandDetail({ data }: { data: any }) {
  return (
    <div>
      <InfoRow label="Subnet" value={`${data.ipAddress}/${data.cidr}`} />
      <InfoRow label="Gateway" value={data.gateway} />
      <InfoRow label="Broadcast" value={data.broadcast} />
      <InfoRow label="IP Count" value={data.ipCount} />
      <InfoRow label="VLAN" value={data.vlan} />
      <InfoRow label="Network" value={data.network?.name || data.network?.ipAddress} />
      <InfoRow label="Zone" value={data.zone?.name} />
      <h4 className="text-xs text-gray-500 font-bold mt-4 mb-1">DHCP</h4>
      <InfoRow label="Main Server" value={data.dhcpMainServerId} />
      <InfoRow label="Backup Server" value={data.dhcpBackupServerId} />
      <InfoRow label="Lease Time" value={data.dhcpLeaseTime} />
      <InfoRow label="DNS Suffix" value={data.dhcpDnsSuffix} />
      {data.ipRanges?.length > 0 && (
        <div className="mt-4">
          <h3 className="text-sm font-bold mb-2">IP Ranges ({data.ipRanges.length})</h3>
          <table className="w-full text-sm">
            <thead><tr className="text-left text-xs text-gray-500 border-b">
              <th className="py-1">Range</th><th>Type</th><th>Total</th><th>Free</th>
            </tr></thead>
            <tbody>
              {data.ipRanges.map((r: any) => (
                <tr key={r.id} className="border-b border-gray-50">
                  <td className="py-1 font-mono">{r.begin} - {r.end}</td>
                  <td>{r.type?.name || '-'}</td>
                  <td>{r.ipCount}</td>
                  <td className={r.ipCountFree === 0 ? 'text-red-600 font-bold' : 'text-green-600'}>{r.ipCountFree}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}

function IpRangeDetail({ data, ipAddresses }: { data: any; ipAddresses: any[] }) {
  const utilization = data.ipCount > 0 ? Math.round(((data.ipCount - data.ipCountFree) / data.ipCount) * 100) : 0

  return (
    <div>
      <InfoRow label="Begin" value={data.begin} />
      <InfoRow label="End" value={data.end} />
      <InfoRow label="Total IPs" value={data.ipCount} />
      <InfoRow label="Free IPs" value={data.ipCountFree} />
      <InfoRow label="Type" value={data.type?.name} />
      <InfoRow label="Dynamic" value={data.dynamic ? 'Yes' : 'No'} />
      <InfoRow label="DHCP Lease Time" value={data.dhcpLeaseTime} />
      <InfoRow label="Remark" value={data.remark} />

      {/* Utilization bar */}
      <div className="mt-4 mb-2">
        <div className="flex justify-between text-xs text-gray-500 mb-1">
          <span>Utilization</span>
          <span>{utilization}% ({data.ipCount - data.ipCountFree} / {data.ipCount})</span>
        </div>
        <div className="w-full bg-gray-200 rounded-full h-3">
          <div
            className={`h-3 rounded-full ${utilization > 90 ? 'bg-red-500' : utilization > 70 ? 'bg-yellow-500' : 'bg-green-500'}`}
            style={{ width: `${utilization}%` }}
          />
        </div>
      </div>

      {/* IP Addresses table */}
      <div className="mt-6">
        <h3 className="text-sm font-bold mb-2">IP Addresses ({ipAddresses.length})</h3>
        {ipAddresses.length > 0 ? (
          <div className="max-h-80 overflow-auto border rounded">
            <table className="w-full text-sm">
              <thead className="sticky top-0 bg-gray-50">
                <tr className="text-left text-xs text-gray-500 border-b">
                  <th className="py-1.5 px-2">Address</th>
                  <th>Status</th>
                  <th>Remark</th>
                </tr>
              </thead>
              <tbody>
                {ipAddresses.map((ip: any) => (
                  <tr key={ip.id} className="border-b border-gray-50 hover:bg-gray-50">
                    <td className="py-1 px-2 font-mono text-xs">{ip.address}</td>
                    <td>
                      <span className={`text-[10px] px-1.5 py-0.5 rounded ${
                        ip.registered ? 'bg-blue-100 text-blue-700' : 'bg-gray-100 text-gray-500'
                      }`}>
                        {ip.registered ? 'Registered' : 'Free'}
                      </span>
                    </td>
                    <td className="text-xs text-gray-500">{ip.remark || ''}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="text-sm text-gray-400 py-4 text-center border rounded">
            No IP addresses registered in this range yet. Use "Allocate IP" to assign one.
          </div>
        )}
      </div>
    </div>
  )
}

// --- Modal wrapper ---
function FormModal({ title, children, onClose }: { title: string; children: React.ReactNode; onClose: () => void }) {
  return (
    <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50" onClick={onClose}>
      <div className="bg-white rounded-lg shadow-xl w-full max-w-lg mx-4" onClick={e => e.stopPropagation()}>
        <div className="flex justify-between items-center px-5 py-3 border-b">
          <h3 className="font-bold">{title}</h3>
          <button onClick={onClose} className="text-gray-400 hover:text-gray-600 text-lg">&times;</button>
        </div>
        <div className="p-5">{children}</div>
      </div>
    </div>
  )
}

// --- Forms ---

function RoutingDomainForm({ initial, onSave, onCancel }: {
  initial?: any; onSave: (data: any) => Promise<void>; onCancel: () => void
}) {
  const [form, setForm] = useState({
    name: initial?.name || '',
    description: initial?.description || '',
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const handleSave = async () => {
    setSaving(true); setErr('')
    try {
      await onSave(form)
    } catch (e: any) {
      setErr(e.response?.data?.error || e.message || 'Save failed')
    }
    setSaving(false)
  }

  return (
    <div className="space-y-3">
      {err && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{err}</div>}
      <Field label="Name" value={form.name} onChange={v => setForm(f => ({ ...f, name: v }))} placeholder="e.g. EMEA-RD" />
      <Field label="Description" value={form.description} onChange={v => setForm(f => ({ ...f, description: v }))} placeholder="e.g. EMEA Routing Domain" />
      <div className="flex justify-end gap-2 pt-2">
        <button onClick={onCancel} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded">Cancel</button>
        <button onClick={handleSave} disabled={saving || !form.name} className="px-4 py-2 text-sm bg-purple-600 text-white rounded hover:bg-purple-700 disabled:opacity-50">
          {saving ? 'Saving...' : 'Save'}
        </button>
      </div>
    </div>
  )
}

function NetworkForm({ initial, routingDomainId, onSave, onCancel }: {
  initial?: any; routingDomainId: number; onSave: (data: any) => Promise<void>; onCancel: () => void
}) {
  const [form, setForm] = useState({
    ipAddress: initial?.ipAddress || '',
    cidr: initial?.cidr || 24,
    name: initial?.name || '',
    description: initial?.description || '',
    ipv6Address: initial?.ipv6Address || '',
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const handleSave = async () => {
    setSaving(true); setErr('')
    try {
      await onSave({ ...form, routingDomainId })
    } catch (e: any) {
      setErr(e.response?.data?.error || e.message || 'Save failed')
    }
    setSaving(false)
  }

  return (
    <div className="space-y-3">
      {err && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{err}</div>}
      <Field label="IP Address" value={form.ipAddress} onChange={v => setForm(f => ({ ...f, ipAddress: v }))} placeholder="e.g. 10.0.0.0" />
      <Field label="CIDR" value={form.cidr} onChange={v => setForm(f => ({ ...f, cidr: parseInt(v) || 0 }))} type="number" />
      <Field label="Name" value={form.name} onChange={v => setForm(f => ({ ...f, name: v }))} />
      <Field label="Description" value={form.description} onChange={v => setForm(f => ({ ...f, description: v }))} />
      <Field label="IPv6 Address (optional)" value={form.ipv6Address} onChange={v => setForm(f => ({ ...f, ipv6Address: v }))} />
      <div className="flex justify-end gap-2 pt-2">
        <button onClick={onCancel} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded">Cancel</button>
        <button onClick={handleSave} disabled={saving} className="px-4 py-2 text-sm bg-blue-600 text-white rounded hover:bg-blue-700 disabled:opacity-50">
          {saving ? 'Saving...' : 'Save'}
        </button>
      </div>
    </div>
  )
}

function IpBandForm({ initial, networkId, onSave, onCancel }: {
  initial?: any; networkId: number; onSave: (data: any) => Promise<void>; onCancel: () => void
}) {
  const [form, setForm] = useState({
    ipAddress: initial?.ipAddress || '',
    cidr: initial?.cidr || 24,
    gateway: initial?.gateway || '',
    broadcast: initial?.broadcast || '',
    vlan: initial?.vlan || '',
    ipCount: initial?.ipCount || 0,
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  // Auto-calc gateway, broadcast, ipCount when IP/CIDR change
  const autoCalc = (ip: string, cidr: number) => {
    try {
      if (!ip || cidr < 0 || cidr > 32) return
      const parts = ip.split('.').map(Number)
      if (parts.length !== 4 || parts.some(p => isNaN(p) || p < 0 || p > 255)) return

      const ipNum = (parts[0] << 24 | parts[1] << 16 | parts[2] << 8 | parts[3]) >>> 0
      const mask = cidr === 0 ? 0 : (0xFFFFFFFF << (32 - cidr)) >>> 0
      const net = (ipNum & mask) >>> 0
      const bcast = (net | (~mask >>> 0)) >>> 0
      const gw = (net + 1) >>> 0

      const toIp = (n: number) => `${(n >>> 24) & 255}.${(n >>> 16) & 255}.${(n >>> 8) & 255}.${n & 255}`
      const hostCount = cidr >= 31 ? (cidr === 31 ? 2 : 1) : (1 << (32 - cidr)) - 2

      setForm(f => ({ ...f, gateway: toIp(gw), broadcast: toIp(bcast), ipCount: hostCount }))
    } catch { /* ignore calc errors */ }
  }

  const handleSave = async () => {
    setSaving(true); setErr('')
    try {
      await onSave({ ...form, networkId })
    } catch (e: any) {
      setErr(e.response?.data?.error || e.message || 'Save failed')
    }
    setSaving(false)
  }

  return (
    <div className="space-y-3">
      {err && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{err}</div>}
      <Field label="Subnet IP" value={form.ipAddress} onChange={v => { setForm(f => ({ ...f, ipAddress: v })); autoCalc(v, form.cidr) }} placeholder="e.g. 10.10.10.0" />
      <Field label="CIDR" value={form.cidr} onChange={v => { const c = parseInt(v) || 0; setForm(f => ({ ...f, cidr: c })); autoCalc(form.ipAddress, c) }} type="number" />
      <Field label="Gateway (auto)" value={form.gateway} onChange={v => setForm(f => ({ ...f, gateway: v }))} />
      <Field label="Broadcast (auto)" value={form.broadcast} onChange={v => setForm(f => ({ ...f, broadcast: v }))} />
      <Field label="Host Count (auto)" value={form.ipCount} onChange={v => setForm(f => ({ ...f, ipCount: parseInt(v) || 0 }))} type="number" />
      <Field label="VLAN" value={form.vlan} onChange={v => setForm(f => ({ ...f, vlan: v }))} />
      <div className="flex justify-end gap-2 pt-2">
        <button onClick={onCancel} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded">Cancel</button>
        <button onClick={handleSave} disabled={saving} className="px-4 py-2 text-sm bg-blue-600 text-white rounded hover:bg-blue-700 disabled:opacity-50">
          {saving ? 'Saving...' : 'Save'}
        </button>
      </div>
    </div>
  )
}

function IpRangeForm({ initial, ipBandId, onSave, onCancel }: {
  initial?: any; ipBandId: number; onSave: (data: any) => Promise<void>; onCancel: () => void
}) {
  const [form, setForm] = useState({
    begin: initial?.begin || '',
    end: initial?.end || '',
    dynamic: initial?.dynamic || false,
    typeId: initial?.typeId || 1,
    remark: initial?.remark || '',
    dhcpLeaseTime: initial?.dhcpLeaseTime || '',
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const handleSave = async () => {
    setSaving(true); setErr('')
    try {
      await onSave({ ...form, ipBandId, dhcpLeaseTime: form.dhcpLeaseTime ? parseInt(String(form.dhcpLeaseTime)) : null })
    } catch (e: any) {
      setErr(e.response?.data?.error || e.message || 'Save failed')
    }
    setSaving(false)
  }

  return (
    <div className="space-y-3">
      {err && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{err}</div>}
      <Field label="Begin IP" value={form.begin} onChange={v => setForm(f => ({ ...f, begin: v }))} placeholder="e.g. 10.10.10.10" />
      <Field label="End IP" value={form.end} onChange={v => setForm(f => ({ ...f, end: v }))} placeholder="e.g. 10.10.10.50" />
      <div>
        <label className="text-xs text-gray-600 font-medium">Type</label>
        <select value={form.typeId} onChange={e => setForm(f => ({ ...f, typeId: parseInt(e.target.value) }))}
          className="w-full mt-1 px-3 py-1.5 border rounded text-sm">
          <option value={1}>Static</option>
          <option value={2}>Dynamic</option>
          <option value={3}>Reserved</option>
          <option value={4}>Restricted</option>
        </select>
      </div>
      <label className="flex items-center gap-2 text-sm">
        <input type="checkbox" checked={form.dynamic} onChange={e => setForm(f => ({ ...f, dynamic: e.target.checked }))} />
        Dynamic (DHCP pool)
      </label>
      <Field label="DHCP Lease Time (seconds)" value={form.dhcpLeaseTime} onChange={v => setForm(f => ({ ...f, dhcpLeaseTime: v }))} />
      <Field label="Remark" value={form.remark} onChange={v => setForm(f => ({ ...f, remark: v }))} />
      <div className="flex justify-end gap-2 pt-2">
        <button onClick={onCancel} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded">Cancel</button>
        <button onClick={handleSave} disabled={saving} className="px-4 py-2 text-sm bg-blue-600 text-white rounded hover:bg-blue-700 disabled:opacity-50">
          {saving ? 'Saving...' : 'Save'}
        </button>
      </div>
    </div>
  )
}

function AllocateForm({ rangeId, onDone, onCancel }: { rangeId: number; onDone: () => void; onCancel: () => void }) {
  const [remark, setRemark] = useState('')
  const [result, setResult] = useState<any>(null)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const handleAllocate = async () => {
    setSaving(true); setErr('')
    try {
      const { data } = await ipamApi.allocateIp(rangeId, remark || undefined)
      setResult(data)
    } catch (e: any) {
      setErr(e.response?.data?.error || 'Allocation failed')
    }
    setSaving(false)
  }

  return (
    <div className="space-y-3">
      {err && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{err}</div>}
      {result ? (
        <div className="bg-green-50 p-4 rounded text-center">
          <div className="text-green-700 font-bold text-lg mb-1">Allocated!</div>
          <div className="font-mono text-xl">{result.address}</div>
          <button onClick={onDone} className="mt-3 px-4 py-2 text-sm bg-green-600 text-white rounded hover:bg-green-700">Done</button>
        </div>
      ) : (
        <>
          <Field label="Remark (optional)" value={remark} onChange={setRemark} placeholder="e.g. Assigned to server-01" />
          <div className="flex justify-end gap-2 pt-2">
            <button onClick={onCancel} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded">Cancel</button>
            <button onClick={handleAllocate} disabled={saving} className="px-4 py-2 text-sm bg-green-600 text-white rounded hover:bg-green-700 disabled:opacity-50">
              {saving ? 'Allocating...' : 'Allocate Next Free IP'}
            </button>
          </div>
        </>
      )}
    </div>
  )
}

function SplitForm({ range, onDone, onCancel }: { range: any; onDone: () => void; onCancel: () => void }) {
  const [splitIp, setSplitIp] = useState('')
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const handleSplit = async () => {
    setSaving(true); setErr('')
    try {
      await ipamApi.splitRange(range.id, splitIp)
      onDone()
    } catch (e: any) {
      setErr(e.response?.data?.error || 'Split failed')
    }
    setSaving(false)
  }

  return (
    <div className="space-y-3">
      {err && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{err}</div>}
      <div className="bg-gray-50 p-3 rounded text-sm">
        <div>Current range: <span className="font-mono font-bold">{range.begin} - {range.end}</span></div>
        <div className="text-xs text-gray-500 mt-1">The range will be split into two: [begin ... splitIP-1] and [splitIP ... end]</div>
      </div>
      <Field label="Split at IP" value={splitIp} onChange={setSplitIp} placeholder={`e.g. IP between ${range.begin} and ${range.end}`} />
      <div className="flex justify-end gap-2 pt-2">
        <button onClick={onCancel} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded">Cancel</button>
        <button onClick={handleSplit} disabled={saving || !splitIp} className="px-4 py-2 text-sm bg-orange-500 text-white rounded hover:bg-orange-600 disabled:opacity-50">
          {saving ? 'Splitting...' : 'Split Range'}
        </button>
      </div>
    </div>
  )
}

function JoinForm({ currentRangeId, ipBandId, onDone, onCancel }: { currentRangeId: number; ipBandId: number; onDone: () => void; onCancel: () => void }) {
  const [ranges, setRanges] = useState<any[]>([])
  const [selectedRange, setSelectedRange] = useState<number | null>(null)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    ipRangesApi.getAll({ ipBandId }).then(({ data }) => {
      setRanges(data.filter((r: any) => r.id !== currentRangeId))
    })
  }, [ipBandId, currentRangeId])

  const handleJoin = async () => {
    if (!selectedRange) return
    setSaving(true); setErr('')
    try {
      await ipamApi.joinRanges(currentRangeId, selectedRange)
      onDone()
    } catch (e: any) {
      setErr(e.response?.data?.error || 'Join failed')
    }
    setSaving(false)
  }

  return (
    <div className="space-y-3">
      {err && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{err}</div>}
      <div className="text-sm text-gray-600">Select an adjacent range to join with:</div>
      <div className="max-h-40 overflow-auto border rounded">
        {ranges.map(r => (
          <div key={r.id}
            onClick={() => setSelectedRange(r.id)}
            className={`px-3 py-2 text-sm cursor-pointer border-b hover:bg-blue-50 ${selectedRange === r.id ? 'bg-blue-100' : ''}`}>
            <span className="font-mono">{r.begin} - {r.end}</span>
            <span className="text-xs text-gray-400 ml-2">({r.ipCount} IPs, {r.type?.name})</span>
          </div>
        ))}
        {ranges.length === 0 && <div className="px-3 py-4 text-center text-gray-400 text-sm">No other ranges in this subnet</div>}
      </div>
      <div className="flex justify-end gap-2 pt-2">
        <button onClick={onCancel} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded">Cancel</button>
        <button onClick={handleJoin} disabled={saving || !selectedRange} className="px-4 py-2 text-sm bg-purple-600 text-white rounded hover:bg-purple-700 disabled:opacity-50">
          {saving ? 'Joining...' : 'Join Ranges'}
        </button>
      </div>
    </div>
  )
}

function Field({ label, value, onChange, placeholder, type = 'text' }: {
  label: string; value: any; onChange: (v: string) => void; placeholder?: string; type?: string
}) {
  return (
    <div>
      <label className="text-xs text-gray-600 font-medium">{label}</label>
      <input
        type={type}
        value={value}
        onChange={e => onChange(e.target.value)}
        placeholder={placeholder}
        className="w-full mt-1 px-3 py-1.5 border rounded text-sm"
      />
    </div>
  )
}
