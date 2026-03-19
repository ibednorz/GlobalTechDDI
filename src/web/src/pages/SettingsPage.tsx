import { useState, useEffect, useCallback } from 'react'
import { radiusMappingsApi, profitCentersApi, connectivityTemplatesApi, zonesApi, customersApi } from '../services/api'

type Tab = 'radius' | 'profit' | 'templates'

export default function SettingsPage() {
  const [tab, setTab] = useState<Tab>('radius')

  return (
    <div className="p-4">
      <div className="flex gap-1 border-b mb-4">
        {[
          { key: 'radius' as Tab, label: 'RADIUS Mappings' },
          { key: 'profit' as Tab, label: 'Profit Centers' },
          { key: 'templates' as Tab, label: 'Connectivity Templates' },
        ].map(t => (
          <button key={t.key} onClick={() => setTab(t.key)}
            className={`px-4 py-2 text-sm font-medium border-b-2 -mb-px ${tab === t.key ? 'border-blue-600 text-blue-600' : 'border-transparent text-gray-500 hover:text-gray-700'}`}>
            {t.label}
          </button>
        ))}
      </div>
      {tab === 'radius' && <RadiusTab />}
      {tab === 'profit' && <ProfitCenterTab />}
      {tab === 'templates' && <TemplatesTab />}
    </div>
  )
}

// ═══════════════════════════════════════════════════════════════
// RADIUS Mappings Tab
// ═══════════════════════════════════════════════════════════════

function RadiusTab() {
  const [items, setItems] = useState<any[]>([])
  const [zones, setZones] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editData, setEditData] = useState<any>(null)

  const load = useCallback(async () => {
    const [r, z] = await Promise.all([radiusMappingsApi.getAll(), zonesApi.getAll()])
    setItems(r.data)
    setZones(z.data)
  }, [])

  useEffect(() => { load() }, [load])

  const openCreate = () => { setEditData({ zoneId: '', radiusZone: '', defaultVlanName: '', priority: '' }); setShowModal(true) }
  const openEdit = (item: any) => { setEditData({ id: item.id, zoneId: item.zoneId ?? '', radiusZone: item.radiusZone ?? '', defaultVlanName: item.defaultVlanName ?? '', priority: item.priority ?? '' }); setShowModal(true) }

  const handleSave = async () => {
    const payload = { ...editData, zoneId: editData.zoneId || null, priority: editData.priority ? Number(editData.priority) : null }
    if (editData.id) await radiusMappingsApi.update(editData.id, payload)
    else await radiusMappingsApi.create(payload)
    setShowModal(false); load()
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete?')) return
    await radiusMappingsApi.delete(id); load()
  }

  return (
    <>
      <div className="flex items-center mb-3">
        <h3 className="text-lg font-medium flex-1">RADIUS Mappings</h3>
        <button onClick={openCreate} className="px-3 py-1 bg-blue-600 text-white rounded text-sm">+ New</button>
      </div>
      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left p-2">Zone</th>
            <th className="text-left p-2">RADIUS Zone</th>
            <th className="text-left p-2">Default VLAN</th>
            <th className="text-left p-2">Priority</th>
            <th className="p-2 w-20"></th>
          </tr>
        </thead>
        <tbody>
          {items.map(r => (
            <tr key={r.id} className="border-t">
              <td className="p-2">{r.zone?.name ?? '-'}</td>
              <td className="p-2">{r.radiusZone}</td>
              <td className="p-2">{r.defaultVlanName ?? '-'}</td>
              <td className="p-2">{r.priority ?? '-'}</td>
              <td className="p-2 text-xs">
                <button onClick={() => openEdit(r)} className="text-blue-600 hover:underline mr-2">Edit</button>
                <button onClick={() => handleDelete(r.id)} className="text-red-600 hover:underline">Del</button>
              </td>
            </tr>
          ))}
          {items.length === 0 && <tr><td colSpan={5} className="p-4 text-center text-gray-400">No RADIUS mappings</td></tr>}
        </tbody>
      </table>

      {showModal && (
        <Modal title={editData?.id ? 'Edit RADIUS Mapping' : 'New RADIUS Mapping'} onClose={() => setShowModal(false)} onSave={handleSave}>
          <div>
            <label className="block text-xs font-medium mb-1">Zone</label>
            <select value={editData?.zoneId || ''} onChange={e => setEditData({ ...editData, zoneId: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm">
              <option value="">-- none --</option>
              {zones.map((z: any) => <option key={z.id} value={z.id}>{z.name}</option>)}
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">RADIUS Zone</label>
            <input value={editData?.radiusZone || ''} onChange={e => setEditData({ ...editData, radiusZone: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Default VLAN Name</label>
            <input value={editData?.defaultVlanName || ''} onChange={e => setEditData({ ...editData, defaultVlanName: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Priority</label>
            <input type="number" value={editData?.priority || ''} onChange={e => setEditData({ ...editData, priority: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
        </Modal>
      )}
    </>
  )
}

// ═══════════════════════════════════════════════════════════════
// Profit Centers Tab
// ═══════════════════════════════════════════════════════════════

function ProfitCenterTab() {
  const [items, setItems] = useState<any[]>([])
  const [customers, setCustomers] = useState<any[]>([])
  const [search, setSearch] = useState('')
  const [showModal, setShowModal] = useState(false)
  const [editData, setEditData] = useState<any>(null)

  const load = useCallback(async () => {
    const [p, c] = await Promise.all([profitCentersApi.getAll({ search: search || undefined }), customersApi.getAll()])
    setItems(p.data)
    setCustomers(c.data)
  }, [search])

  useEffect(() => { load() }, [load])

  const openCreate = () => { setEditData({ code: '', name: '', abbreviation: '', customerId: '' }); setShowModal(true) }
  const openEdit = (item: any) => { setEditData({ id: item.id, code: item.code, name: item.name ?? '', abbreviation: item.abbreviation ?? '', customerId: item.customerId ?? '' }); setShowModal(true) }

  const handleSave = async () => {
    const payload = { ...editData, customerId: editData.customerId || null }
    if (editData.id) await profitCentersApi.update(editData.id, payload)
    else await profitCentersApi.create(payload)
    setShowModal(false); load()
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete?')) return
    await profitCentersApi.delete(id); load()
  }

  return (
    <>
      <div className="flex items-center gap-3 mb-3">
        <h3 className="text-lg font-medium flex-1">Profit Centers</h3>
        <input type="text" placeholder="Search..." value={search} onChange={e => setSearch(e.target.value)} className="px-2 py-1 border rounded text-sm w-48" />
        <button onClick={openCreate} className="px-3 py-1 bg-blue-600 text-white rounded text-sm">+ New</button>
      </div>
      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left p-2">Code</th>
            <th className="text-left p-2">Name</th>
            <th className="text-left p-2">Abbreviation</th>
            <th className="text-left p-2">Customer</th>
            <th className="p-2 w-20"></th>
          </tr>
        </thead>
        <tbody>
          {items.map(p => (
            <tr key={p.id} className="border-t">
              <td className="p-2 font-mono">{p.code}</td>
              <td className="p-2">{p.name ?? '-'}</td>
              <td className="p-2">{p.abbreviation ?? '-'}</td>
              <td className="p-2 text-xs">{p.customer?.name ?? '-'}</td>
              <td className="p-2 text-xs">
                <button onClick={() => openEdit(p)} className="text-blue-600 hover:underline mr-2">Edit</button>
                <button onClick={() => handleDelete(p.id)} className="text-red-600 hover:underline">Del</button>
              </td>
            </tr>
          ))}
          {items.length === 0 && <tr><td colSpan={5} className="p-4 text-center text-gray-400">No profit centers</td></tr>}
        </tbody>
      </table>

      {showModal && (
        <Modal title={editData?.id ? 'Edit Profit Center' : 'New Profit Center'} onClose={() => setShowModal(false)} onSave={handleSave}>
          <div>
            <label className="block text-xs font-medium mb-1">Code *</label>
            <input value={editData?.code || ''} onChange={e => setEditData({ ...editData, code: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm font-mono" maxLength={8} />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Name</label>
            <input value={editData?.name || ''} onChange={e => setEditData({ ...editData, name: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Abbreviation</label>
            <input value={editData?.abbreviation || ''} onChange={e => setEditData({ ...editData, abbreviation: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Customer</label>
            <select value={editData?.customerId || ''} onChange={e => setEditData({ ...editData, customerId: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm">
              <option value="">-- none --</option>
              {customers.map((c: any) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </div>
        </Modal>
      )}
    </>
  )
}

// ═══════════════════════════════════════════════════════════════
// Connectivity Templates Tab
// ═══════════════════════════════════════════════════════════════

function TemplatesTab() {
  const [items, setItems] = useState<any[]>([])
  const [customers, setCustomers] = useState<any[]>([])
  const [search, setSearch] = useState('')
  const [showModal, setShowModal] = useState(false)
  const [editData, setEditData] = useState<any>(null)

  const load = useCallback(async () => {
    const [t, c] = await Promise.all([connectivityTemplatesApi.getAll({ search: search || undefined }), customersApi.getAll()])
    setItems(t.data)
    setCustomers(c.data)
  }, [search])

  useEffect(() => { load() }, [load])

  const openCreate = () => { setEditData({ name: '', description: '', templateConfig: '', customerId: '' }); setShowModal(true) }
  const openEdit = (item: any) => { setEditData({ id: item.id, name: item.name, description: item.description ?? '', templateConfig: item.templateConfig ?? '', customerId: item.customerId ?? '' }); setShowModal(true) }

  const handleSave = async () => {
    const payload = { ...editData, customerId: editData.customerId || null }
    if (editData.id) await connectivityTemplatesApi.update(editData.id, payload)
    else await connectivityTemplatesApi.create(payload)
    setShowModal(false); load()
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete?')) return
    await connectivityTemplatesApi.delete(id); load()
  }

  return (
    <>
      <div className="flex items-center gap-3 mb-3">
        <h3 className="text-lg font-medium flex-1">Connectivity Templates</h3>
        <input type="text" placeholder="Search..." value={search} onChange={e => setSearch(e.target.value)} className="px-2 py-1 border rounded text-sm w-48" />
        <button onClick={openCreate} className="px-3 py-1 bg-blue-600 text-white rounded text-sm">+ New</button>
      </div>
      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left p-2">Name</th>
            <th className="text-left p-2">Description</th>
            <th className="text-left p-2">Customer</th>
            <th className="p-2 w-20"></th>
          </tr>
        </thead>
        <tbody>
          {items.map(t => (
            <tr key={t.id} className="border-t">
              <td className="p-2 font-medium">{t.name}</td>
              <td className="p-2 text-xs">{t.description ?? '-'}</td>
              <td className="p-2 text-xs">{t.customer?.name ?? '-'}</td>
              <td className="p-2 text-xs">
                <button onClick={() => openEdit(t)} className="text-blue-600 hover:underline mr-2">Edit</button>
                <button onClick={() => handleDelete(t.id)} className="text-red-600 hover:underline">Del</button>
              </td>
            </tr>
          ))}
          {items.length === 0 && <tr><td colSpan={4} className="p-4 text-center text-gray-400">No templates</td></tr>}
        </tbody>
      </table>

      {showModal && (
        <Modal title={editData?.id ? 'Edit Template' : 'New Template'} onClose={() => setShowModal(false)} onSave={handleSave}>
          <div>
            <label className="block text-xs font-medium mb-1">Name *</label>
            <input value={editData?.name || ''} onChange={e => setEditData({ ...editData, name: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Description</label>
            <textarea value={editData?.description || ''} onChange={e => setEditData({ ...editData, description: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm" rows={2} />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Config (JSON)</label>
            <textarea value={editData?.templateConfig || ''} onChange={e => setEditData({ ...editData, templateConfig: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm font-mono" rows={4} />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">Customer</label>
            <select value={editData?.customerId || ''} onChange={e => setEditData({ ...editData, customerId: e.target.value })} className="w-full px-2 py-1.5 border rounded text-sm">
              <option value="">-- none --</option>
              {customers.map((c: any) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </div>
        </Modal>
      )}
    </>
  )
}

// ═══════════════════════════════════════════════════════════════
// Shared Modal component
// ═══════════════════════════════════════════════════════════════

function Modal({ title, onClose, onSave, children }: { title: string; onClose: () => void; onSave: () => void; children: React.ReactNode }) {
  return (
    <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
      <div className="bg-white rounded-lg shadow-xl w-[450px]">
        <div className="p-4 border-b"><h3 className="font-semibold">{title}</h3></div>
        <div className="p-4 space-y-3">{children}</div>
        <div className="p-4 border-t flex justify-end gap-2">
          <button onClick={onClose} className="px-3 py-1.5 border rounded text-sm">Cancel</button>
          <button onClick={onSave} className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700">Save</button>
        </div>
      </div>
    </div>
  )
}
