import { useState, useEffect, useCallback } from 'react'
import { vlansApi, vlanTypesApi, vlanServicesApi, zonesApi, nodesApi, customersApi } from '../services/api'

export default function VlanPage() {
  const [vlans, setVlans] = useState<any[]>([])
  const [selected, setSelected] = useState<any>(null)
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [total, setTotal] = useState(0)
  const [showModal, setShowModal] = useState(false)
  const [editData, setEditData] = useState<any>(null)
  const [error, setError] = useState('')

  // Reference data
  const [vlanTypes, setVlanTypes] = useState<any[]>([])
  const [vlanServices, setVlanServices] = useState<any[]>([])
  const [zones, setZones] = useState<any[]>([])
  const [nodes, setNodes] = useState<any[]>([])
  const [customers, setCustomers] = useState<any[]>([])

  // Filters
  const [filterCustomerId, setFilterCustomerId] = useState<number | ''>('')
  const [filterNodeId, setFilterNodeId] = useState<number | ''>('')

  const loadVlans = useCallback(async () => {
    try {
      const params: any = { search, page }
      if (filterCustomerId) params.customerId = filterCustomerId
      if (filterNodeId) params.nodeId = filterNodeId
      const { data, headers } = await vlansApi.getAll(params)
      setVlans(data)
      setTotal(parseInt(headers['x-total-count'] || '0'))
    } catch { /* ignore */ }
  }, [search, page, filterCustomerId, filterNodeId])

  const loadRefData = useCallback(async () => {
    const [types, services, zs, ns, cs] = await Promise.all([
      vlanTypesApi.getAll(),
      vlanServicesApi.getAll(),
      zonesApi.getAll(),
      nodesApi.getAll(),
      customersApi.getAll(),
    ])
    setVlanTypes(types.data)
    setVlanServices(services.data)
    setZones(zs.data)
    setNodes(ns.data)
    setCustomers(cs.data)
  }, [])

  useEffect(() => { loadRefData() }, [loadRefData])
  useEffect(() => { loadVlans() }, [loadVlans])

  const openCreate = () => {
    setEditData({ name: '', number: '', description: '', zoneId: '', nodeId: '', customerId: '', typeId: '', serviceId: '' })
    setError('')
    setShowModal(true)
  }

  const openEdit = (vlan: any) => {
    setEditData({
      id: vlan.id,
      name: vlan.name,
      number: vlan.number ?? '',
      description: vlan.description ?? '',
      zoneId: vlan.zoneId ?? '',
      nodeId: vlan.nodeId ?? '',
      customerId: vlan.customerId ?? '',
      typeId: vlan.typeId ?? '',
      serviceId: vlan.serviceId ?? '',
    })
    setError('')
    setShowModal(true)
  }

  const handleSave = async () => {
    try {
      setError('')
      const payload = {
        ...editData,
        number: editData.number ? parseInt(editData.number) : null,
        zoneId: editData.zoneId || null,
        nodeId: editData.nodeId || null,
        customerId: editData.customerId || null,
        typeId: editData.typeId || null,
        serviceId: editData.serviceId || null,
      }
      if (editData.id) {
        await vlansApi.update(editData.id, payload)
      } else {
        await vlansApi.create(payload)
      }
      setShowModal(false)
      loadVlans()
    } catch (err: any) {
      setError(err.response?.data?.error || 'Save failed')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this VLAN?')) return
    try {
      await vlansApi.delete(id)
      if (selected?.id === id) setSelected(null)
      loadVlans()
    } catch (err: any) {
      alert(err.response?.data?.error || 'Delete failed')
    }
  }

  const loadDetail = async (id: number) => {
    try {
      const { data } = await vlansApi.get(id)
      setSelected(data)
    } catch { /* ignore */ }
  }

  const pageSize = 50
  const totalPages = Math.ceil(total / pageSize)

  return (
    <div className="flex h-full">
      {/* Left panel — list */}
      <div className="w-1/2 border-r flex flex-col">
        <div className="p-3 border-b bg-gray-50">
          <div className="flex items-center gap-2 mb-2">
            <h2 className="text-lg font-semibold flex-1">VLANs</h2>
            <button onClick={openCreate} className="px-3 py-1 bg-blue-600 text-white rounded text-sm hover:bg-blue-700">
              + New VLAN
            </button>
          </div>
          <input
            type="text"
            placeholder="Search VLANs..."
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1) }}
            className="w-full px-2 py-1 border rounded text-sm mb-2"
          />
          <div className="flex gap-2">
            <select value={filterCustomerId} onChange={(e) => { setFilterCustomerId(e.target.value ? Number(e.target.value) : ''); setPage(1) }}
              className="px-2 py-1 border rounded text-xs flex-1">
              <option value="">All Customers</option>
              {customers.map((c: any) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
            <select value={filterNodeId} onChange={(e) => { setFilterNodeId(e.target.value ? Number(e.target.value) : ''); setPage(1) }}
              className="px-2 py-1 border rounded text-xs flex-1">
              <option value="">All Nodes</option>
              {nodes.map((n: any) => <option key={n.id} value={n.id}>{n.name}</option>)}
            </select>
          </div>
        </div>

        <div className="flex-1 overflow-auto">
          <table className="w-full text-sm">
            <thead className="bg-gray-50 sticky top-0">
              <tr>
                <th className="text-left p-2">Name</th>
                <th className="text-left p-2">VLAN #</th>
                <th className="text-left p-2">Type</th>
                <th className="text-left p-2">Zone</th>
                <th className="text-left p-2">Customer</th>
                <th className="p-2 w-20"></th>
              </tr>
            </thead>
            <tbody>
              {vlans.map((v) => (
                <tr key={v.id}
                  className={`border-b hover:bg-blue-50 cursor-pointer ${selected?.id === v.id ? 'bg-blue-100' : ''}`}
                  onClick={() => loadDetail(v.id)}>
                  <td className="p-2 font-medium">{v.name}</td>
                  <td className="p-2 font-mono">{v.number ?? '-'}</td>
                  <td className="p-2 text-xs">{v.type?.name ?? '-'}</td>
                  <td className="p-2 text-xs">{v.zone?.name ?? '-'}</td>
                  <td className="p-2 text-xs">{v.customer?.name ?? '-'}</td>
                  <td className="p-2">
                    <button onClick={(e) => { e.stopPropagation(); openEdit(v) }}
                      className="text-blue-600 hover:underline text-xs mr-2">Edit</button>
                    <button onClick={(e) => { e.stopPropagation(); handleDelete(v.id) }}
                      className="text-red-600 hover:underline text-xs">Del</button>
                  </td>
                </tr>
              ))}
              {vlans.length === 0 && (
                <tr><td colSpan={6} className="p-4 text-center text-gray-400">No VLANs found</td></tr>
              )}
            </tbody>
          </table>
        </div>

        {totalPages > 1 && (
          <div className="p-2 border-t flex items-center justify-between text-xs">
            <span>{total} total</span>
            <div className="flex gap-1">
              <button disabled={page <= 1} onClick={() => setPage(page - 1)}
                className="px-2 py-1 border rounded disabled:opacity-30">Prev</button>
              <span className="px-2 py-1">{page}/{totalPages}</span>
              <button disabled={page >= totalPages} onClick={() => setPage(page + 1)}
                className="px-2 py-1 border rounded disabled:opacity-30">Next</button>
            </div>
          </div>
        )}
      </div>

      {/* Right panel — detail */}
      <div className="w-1/2 p-4 overflow-auto">
        {selected ? (
          <div>
            <h3 className="text-lg font-semibold mb-3">{selected.name}</h3>
            <div className="grid grid-cols-2 gap-3 text-sm">
              <Field label="VLAN Number" value={selected.number ?? '-'} />
              <Field label="Type" value={selected.type?.name ?? '-'} />
              <Field label="Service" value={selected.service?.name ?? '-'} />
              <Field label="Zone" value={selected.zone?.name ?? '-'} />
              <Field label="Node" value={selected.node?.name ?? '-'} />
              <Field label="Customer" value={selected.customer?.name ?? '-'} />
              <Field label="Description" value={selected.description ?? '-'} span2 />
            </div>

            {/* Associated subnets from zone */}
            {selected.zone?.ipBands?.length > 0 && (
              <div className="mt-4">
                <h4 className="font-medium text-sm mb-2">Associated Subnets (via Zone)</h4>
                <table className="w-full text-xs border">
                  <thead className="bg-gray-50">
                    <tr>
                      <th className="text-left p-2">Subnet</th>
                      <th className="text-left p-2">Begin</th>
                      <th className="text-left p-2">End</th>
                    </tr>
                  </thead>
                  <tbody>
                    {selected.zone.ipBands.map((band: any) => (
                      <tr key={band.id} className="border-t">
                        <td className="p-2 font-mono">{band.cidr || band.name}</td>
                        <td className="p-2 font-mono">{band.begin}</td>
                        <td className="p-2 font-mono">{band.end}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        ) : (
          <div className="text-gray-400 text-center mt-20">Select a VLAN to see details</div>
        )}
      </div>

      {/* Modal */}
      {showModal && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg shadow-xl w-[500px] max-h-[90vh] overflow-auto">
            <div className="p-4 border-b">
              <h3 className="font-semibold">{editData?.id ? 'Edit VLAN' : 'New VLAN'}</h3>
            </div>
            <div className="p-4 space-y-3">
              {error && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{error}</div>}

              <div>
                <label className="block text-xs font-medium mb-1">Name *</label>
                <input value={editData?.name || ''} onChange={(e) => setEditData({ ...editData, name: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm" />
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">VLAN Number</label>
                <input type="number" value={editData?.number || ''} onChange={(e) => setEditData({ ...editData, number: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm" placeholder="e.g. 100" />
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">Description</label>
                <textarea value={editData?.description || ''} onChange={(e) => setEditData({ ...editData, description: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm" rows={2} />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium mb-1">Type</label>
                  <select value={editData?.typeId || ''} onChange={(e) => setEditData({ ...editData, typeId: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm">
                    <option value="">-- none --</option>
                    {vlanTypes.map((t: any) => <option key={t.id} value={t.id}>{t.name}</option>)}
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-medium mb-1">Service</label>
                  <select value={editData?.serviceId || ''} onChange={(e) => setEditData({ ...editData, serviceId: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm">
                    <option value="">-- none --</option>
                    {vlanServices.map((s: any) => <option key={s.id} value={s.id}>{s.name}</option>)}
                  </select>
                </div>
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">Zone</label>
                <select value={editData?.zoneId || ''} onChange={(e) => setEditData({ ...editData, zoneId: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm">
                  <option value="">-- none --</option>
                  {zones.map((z: any) => <option key={z.id} value={z.id}>{z.name}</option>)}
                </select>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium mb-1">Node</label>
                  <select value={editData?.nodeId || ''} onChange={(e) => setEditData({ ...editData, nodeId: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm">
                    <option value="">-- none --</option>
                    {nodes.map((n: any) => <option key={n.id} value={n.id}>{n.name}</option>)}
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-medium mb-1">Customer</label>
                  <select value={editData?.customerId || ''} onChange={(e) => setEditData({ ...editData, customerId: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm">
                    <option value="">-- none --</option>
                    {customers.map((c: any) => <option key={c.id} value={c.id}>{c.name}</option>)}
                  </select>
                </div>
              </div>
            </div>
            <div className="p-4 border-t flex justify-end gap-2">
              <button onClick={() => setShowModal(false)} className="px-3 py-1.5 border rounded text-sm">Cancel</button>
              <button onClick={handleSave} className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700">
                {editData?.id ? 'Update' : 'Create'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}

function Field({ label, value, span2 }: { label: string; value: string | number; span2?: boolean }) {
  return (
    <div className={span2 ? 'col-span-2' : ''}>
      <div className="text-xs text-gray-500">{label}</div>
      <div className="font-medium">{value}</div>
    </div>
  )
}
