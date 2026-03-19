import { useState, useEffect, useCallback } from 'react'
import { aclRulesApi, aclNamesApi, aclPoliciesApi, vlansApi } from '../services/api'

export default function AclPage() {
  const [rules, setRules] = useState<any[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [filterVlanId, setFilterVlanId] = useState<number | ''>('')
  const [showModal, setShowModal] = useState(false)
  const [editData, setEditData] = useState<any>(null)
  const [error, setError] = useState('')

  // Reference data
  const [aclNames, setAclNames] = useState<any[]>([])
  const [policies, setPolicies] = useState<any[]>([])
  const [vlans, setVlans] = useState<any[]>([])

  const loadRules = useCallback(async () => {
    try {
      const params: any = { page }
      if (filterVlanId) params.vlanId = filterVlanId
      const { data, headers } = await aclRulesApi.getAll(params)
      setRules(data)
      setTotal(parseInt(headers['x-total-count'] || '0'))
    } catch { /* ignore */ }
  }, [page, filterVlanId])

  const loadRefData = useCallback(async () => {
    const [n, p, v] = await Promise.all([
      aclNamesApi.getAll(),
      aclPoliciesApi.getAll(),
      vlansApi.getAll(),
    ])
    setAclNames(n.data)
    setPolicies(p.data)
    setVlans(v.data)
  }, [])

  useEffect(() => { loadRefData() }, [loadRefData])
  useEffect(() => { loadRules() }, [loadRules])

  const openCreate = () => {
    setEditData({ vlanId: filterVlanId || '', directionIn: true, aclNameId: '', sourceIp: '', sourcePort: '', destIp: '', destPort: '', policyId: '', tcpSessionFilter: false, comment: '' })
    setError('')
    setShowModal(true)
  }

  const openEdit = (rule: any) => {
    setEditData({
      id: rule.id,
      vlanId: rule.vlanId ?? '',
      directionIn: rule.directionIn,
      aclNameId: rule.aclNameId ?? '',
      sourceIp: rule.sourceIp ?? '',
      sourcePort: rule.sourcePort ?? '',
      destIp: rule.destIp ?? '',
      destPort: rule.destPort ?? '',
      policyId: rule.policyId ?? '',
      tcpSessionFilter: rule.tcpSessionFilter,
      comment: rule.comment ?? '',
    })
    setError('')
    setShowModal(true)
  }

  const handleSave = async () => {
    try {
      setError('')
      const payload = {
        ...editData,
        vlanId: editData.vlanId || null,
        aclNameId: editData.aclNameId || null,
        policyId: editData.policyId || null,
      }
      if (editData.id) {
        await aclRulesApi.update(editData.id, payload)
      } else {
        await aclRulesApi.create(payload)
      }
      setShowModal(false)
      loadRules()
    } catch (err: any) {
      setError(err.response?.data?.error || 'Save failed')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this ACL rule?')) return
    try {
      await aclRulesApi.delete(id)
      loadRules()
    } catch (err: any) {
      alert(err.response?.data?.error || 'Delete failed')
    }
  }

  const pageSize = 50
  const totalPages = Math.ceil(total / pageSize)

  return (
    <div className="p-4">
      <div className="flex items-center gap-3 mb-4">
        <h2 className="text-xl font-semibold flex-1">ACL Management</h2>
        <select value={filterVlanId} onChange={(e) => { setFilterVlanId(e.target.value ? Number(e.target.value) : ''); setPage(1) }}
          className="px-2 py-1.5 border rounded text-sm">
          <option value="">All VLANs</option>
          {vlans.map((v: any) => <option key={v.id} value={v.id}>{v.name} {v.number ? `(${v.number})` : ''}</option>)}
        </select>
        <button onClick={openCreate} className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700">
          + New Rule
        </button>
      </div>

      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left p-2">VLAN</th>
            <th className="text-left p-2">Dir</th>
            <th className="text-left p-2">ACL Name</th>
            <th className="text-left p-2">Source IP</th>
            <th className="text-left p-2">Src Port</th>
            <th className="text-left p-2">Dest IP</th>
            <th className="text-left p-2">Dst Port</th>
            <th className="text-left p-2">Policy</th>
            <th className="text-left p-2">Comment</th>
            <th className="p-2 w-20"></th>
          </tr>
        </thead>
        <tbody>
          {rules.map((r) => (
            <tr key={r.id} className="border-t hover:bg-gray-50">
              <td className="p-2 text-xs">{r.vlan?.name ?? '-'}</td>
              <td className="p-2">
                <span className={`text-xs px-1.5 py-0.5 rounded ${r.directionIn ? 'bg-blue-100 text-blue-700' : 'bg-orange-100 text-orange-700'}`}>
                  {r.directionIn ? 'IN' : 'OUT'}
                </span>
              </td>
              <td className="p-2 text-xs">{r.aclNameRef?.name ?? '-'}</td>
              <td className="p-2 font-mono text-xs">{r.sourceIp || '*'}</td>
              <td className="p-2 font-mono text-xs">{r.sourcePort || '*'}</td>
              <td className="p-2 font-mono text-xs">{r.destIp || '*'}</td>
              <td className="p-2 font-mono text-xs">{r.destPort || '*'}</td>
              <td className="p-2">
                <span className={`text-xs px-1.5 py-0.5 rounded ${r.policyRef?.policy === 'Permit' ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'}`}>
                  {r.policyRef?.policy ?? '-'}
                </span>
              </td>
              <td className="p-2 text-xs max-w-[150px] truncate">{r.comment || '-'}</td>
              <td className="p-2 text-xs">
                <button onClick={() => openEdit(r)} className="text-blue-600 hover:underline mr-2">Edit</button>
                <button onClick={() => handleDelete(r.id)} className="text-red-600 hover:underline">Del</button>
              </td>
            </tr>
          ))}
          {rules.length === 0 && (
            <tr><td colSpan={10} className="p-4 text-center text-gray-400">No ACL rules found</td></tr>
          )}
        </tbody>
      </table>

      {totalPages > 1 && (
        <div className="mt-2 flex justify-end gap-1 text-xs">
          <button disabled={page <= 1} onClick={() => setPage(page - 1)} className="px-2 py-1 border rounded disabled:opacity-30">Prev</button>
          <span className="px-2 py-1">{page}/{totalPages}</span>
          <button disabled={page >= totalPages} onClick={() => setPage(page + 1)} className="px-2 py-1 border rounded disabled:opacity-30">Next</button>
        </div>
      )}

      {/* Modal */}
      {showModal && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg shadow-xl w-[500px] max-h-[90vh] overflow-auto">
            <div className="p-4 border-b"><h3 className="font-semibold">{editData?.id ? 'Edit ACL Rule' : 'New ACL Rule'}</h3></div>
            <div className="p-4 space-y-3">
              {error && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{error}</div>}
              <div>
                <label className="block text-xs font-medium mb-1">VLAN</label>
                <select value={editData?.vlanId || ''} onChange={(e) => setEditData({ ...editData, vlanId: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm">
                  <option value="">-- none --</option>
                  {vlans.map((v: any) => <option key={v.id} value={v.id}>{v.name}</option>)}
                </select>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium mb-1">Direction</label>
                  <select value={editData?.directionIn ? 'in' : 'out'} onChange={(e) => setEditData({ ...editData, directionIn: e.target.value === 'in' })}
                    className="w-full px-2 py-1.5 border rounded text-sm">
                    <option value="in">IN</option>
                    <option value="out">OUT</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-medium mb-1">ACL Name</label>
                  <select value={editData?.aclNameId || ''} onChange={(e) => setEditData({ ...editData, aclNameId: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm">
                    <option value="">-- none --</option>
                    {aclNames.map((n: any) => <option key={n.id} value={n.id}>{n.name}</option>)}
                  </select>
                </div>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium mb-1">Source IP</label>
                  <input value={editData?.sourceIp || ''} onChange={(e) => setEditData({ ...editData, sourceIp: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm font-mono" placeholder="10.0.0.0/24" />
                </div>
                <div>
                  <label className="block text-xs font-medium mb-1">Source Port</label>
                  <input value={editData?.sourcePort || ''} onChange={(e) => setEditData({ ...editData, sourcePort: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm font-mono" placeholder="80" />
                </div>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium mb-1">Dest IP</label>
                  <input value={editData?.destIp || ''} onChange={(e) => setEditData({ ...editData, destIp: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm font-mono" placeholder="192.168.1.0/24" />
                </div>
                <div>
                  <label className="block text-xs font-medium mb-1">Dest Port</label>
                  <input value={editData?.destPort || ''} onChange={(e) => setEditData({ ...editData, destPort: e.target.value })}
                    className="w-full px-2 py-1.5 border rounded text-sm font-mono" placeholder="443" />
                </div>
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">Policy</label>
                <select value={editData?.policyId || ''} onChange={(e) => setEditData({ ...editData, policyId: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm">
                  <option value="">-- select --</option>
                  {policies.map((p: any) => <option key={p.id} value={p.id}>{p.policy}</option>)}
                </select>
              </div>
              <div>
                <label className="flex items-center gap-2">
                  <input type="checkbox" checked={editData?.tcpSessionFilter ?? false}
                    onChange={(e) => setEditData({ ...editData, tcpSessionFilter: e.target.checked })} />
                  <span className="text-sm">TCP Session Filter</span>
                </label>
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">Comment</label>
                <input value={editData?.comment || ''} onChange={(e) => setEditData({ ...editData, comment: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm" />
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
