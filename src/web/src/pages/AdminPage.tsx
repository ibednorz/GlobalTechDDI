import { useState, useEffect, useCallback } from 'react'
import {
  adminNodesApi, adminCustomersApi, adminUsersApi, adminRolesApi, auditApi,
  customersApi, zonesApi
} from '../services/api'

type Tab = 'nodes' | 'customers' | 'users' | 'audit'

export default function AdminPage() {
  const [tab, setTab] = useState<Tab>('nodes')

  const tabs: { key: Tab; label: string }[] = [
    { key: 'nodes', label: 'Nodes' },
    { key: 'customers', label: 'Customers' },
    { key: 'users', label: 'Users & Roles' },
    { key: 'audit', label: 'Audit Log' },
  ]

  return (
    <div className="p-4">
      <h1 className="text-xl font-bold mb-4">Administration</h1>
      <div className="flex gap-1 border-b mb-4">
        {tabs.map((t) => (
          <button
            key={t.key}
            onClick={() => setTab(t.key)}
            className={`px-4 py-2 text-sm font-medium border-b-2 -mb-px ${
              tab === t.key
                ? 'border-blue-600 text-blue-600'
                : 'border-transparent text-gray-500 hover:text-gray-700'
            }`}
          >
            {t.label}
          </button>
        ))}
      </div>

      {tab === 'nodes' && <NodesTab />}
      {tab === 'customers' && <CustomersTab />}
      {tab === 'users' && <UsersTab />}
      {tab === 'audit' && <AuditTab />}
    </div>
  )
}

// ═══════════════════════════════════════════════════════════════
// Nodes Tab — tree view with CRUD
// ═══════════════════════════════════════════════════════════════

function NodesTab() {
  const [tree, setTree] = useState<any[]>([])
  const [customers, setCustomers] = useState<any[]>([])
  const [selected, setSelected] = useState<any>(null)
  const [showForm, setShowForm] = useState(false)
  const [editNode, setEditNode] = useState<any>(null)
  const [expanded, setExpanded] = useState<Set<number>>(new Set())
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    try {
      const [treeRes, custRes] = await Promise.all([
        adminNodesApi.getTree(),
        customersApi.getAll(),
      ])
      setTree(treeRes.data)
      setCustomers(custRes.data)
    } catch { setError('Failed to load nodes') }
  }, [])

  useEffect(() => { load() }, [load])

  const toggle = (id: number) => {
    setExpanded(prev => {
      const next = new Set(prev)
      next.has(id) ? next.delete(id) : next.add(id)
      return next
    })
  }

  const handleSave = async (data: any) => {
    try {
      if (editNode) {
        await adminNodesApi.update(editNode.id, data)
      } else {
        await adminNodesApi.create(data)
      }
      setShowForm(false)
      setEditNode(null)
      await load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Save failed')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this node?')) return
    try {
      await adminNodesApi.delete(id)
      setSelected(null)
      await load()
    } catch (e: any) {
      setError(e.response?.data || 'Delete failed')
    }
  }

  const renderNode = (node: any, depth = 0): JSX.Element => {
    const hasChildren = node.children && node.children.length > 0
    const isExpanded = expanded.has(node.id)
    const isSelected = selected?.id === node.id

    return (
      <div key={node.id}>
        <div
          className={`flex items-center gap-1 px-2 py-1 cursor-pointer text-sm hover:bg-gray-100 ${
            isSelected ? 'bg-blue-50 text-blue-700' : ''
          }`}
          style={{ paddingLeft: `${depth * 20 + 8}px` }}
          onClick={() => setSelected(node)}
        >
          <button
            className="w-4 text-xs text-gray-400"
            onClick={(e) => { e.stopPropagation(); toggle(node.id) }}
          >
            {hasChildren ? (isExpanded ? '[-]' : '[+]') : ' '}
          </button>
          <span className="font-medium">{node.name}</span>
          {node.customerName && (
            <span className="text-xs text-gray-400 ml-1">({node.customerName})</span>
          )}
          {node.external && <span className="text-xs bg-yellow-100 text-yellow-700 px-1 rounded ml-1">ext</span>}
          {node.branch && <span className="text-xs bg-green-100 text-green-700 px-1 rounded ml-1">branch</span>}
        </div>
        {hasChildren && isExpanded && node.children.map((c: any) => renderNode(c, depth + 1))}
      </div>
    )
  }

  return (
    <div className="flex gap-4">
      {/* Tree */}
      <div className="w-1/2 border rounded">
        <div className="flex items-center justify-between p-2 border-b bg-gray-50">
          <span className="text-sm font-medium">Node Tree</span>
          <button
            onClick={() => { setEditNode(null); setShowForm(true) }}
            className="px-2 py-1 text-xs bg-blue-600 text-white rounded hover:bg-blue-700"
          >
            + New Node
          </button>
        </div>
        <div className="max-h-[600px] overflow-auto">
          {tree.length === 0 ? (
            <div className="p-4 text-center text-gray-400 text-sm">No nodes yet</div>
          ) : (
            tree.map((n) => renderNode(n))
          )}
        </div>
      </div>

      {/* Detail / Form */}
      <div className="w-1/2">
        {error && <div className="mb-2 p-2 bg-red-50 text-red-700 text-sm rounded">{error}</div>}

        {showForm ? (
          <NodeForm
            node={editNode}
            customers={customers}
            tree={tree}
            onSave={handleSave}
            onCancel={() => { setShowForm(false); setEditNode(null) }}
          />
        ) : selected ? (
          <div className="border rounded p-4">
            <div className="flex justify-between items-start mb-3">
              <h3 className="font-bold text-lg">{selected.name}</h3>
              <div className="flex gap-1">
                <button
                  onClick={() => { setEditNode(selected); setShowForm(true) }}
                  className="px-2 py-1 text-xs bg-gray-200 rounded hover:bg-gray-300"
                >
                  Edit
                </button>
                <button
                  onClick={() => { setEditNode(null); setShowForm(true) }}
                  className="px-2 py-1 text-xs bg-blue-100 text-blue-700 rounded hover:bg-blue-200"
                >
                  + Child
                </button>
                <button
                  onClick={() => handleDelete(selected.id)}
                  className="px-2 py-1 text-xs bg-red-100 text-red-700 rounded hover:bg-red-200"
                >
                  Delete
                </button>
              </div>
            </div>
            <dl className="grid grid-cols-2 gap-2 text-sm">
              <dt className="text-gray-500">ID</dt><dd>{selected.id}</dd>
              <dt className="text-gray-500">Customer</dt><dd>{selected.customerName || '—'}</dd>
              <dt className="text-gray-500">CN</dt><dd>{selected.cn || '—'}</dd>
              <dt className="text-gray-500">Mail</dt><dd>{selected.mail || '—'}</dd>
              <dt className="text-gray-500">External</dt><dd>{selected.external ? 'Yes' : 'No'}</dd>
              <dt className="text-gray-500">Branch</dt><dd>{selected.branch ? 'Yes' : 'No'}</dd>
              <dt className="text-gray-500">Children</dt><dd>{selected.children?.length || 0}</dd>
            </dl>
          </div>
        ) : (
          <div className="text-gray-400 text-sm p-4">Select a node to view details</div>
        )}
      </div>
    </div>
  )
}

function NodeForm({ node, customers, tree, onSave, onCancel }: {
  node: any; customers: any[]; tree: any[]; onSave: (data: any) => void; onCancel: () => void
}) {
  const [name, setName] = useState(node?.name || '')
  const [parentId, setParentId] = useState<number | ''>(node?.parentId || '')
  const [customerId, setCustomerId] = useState<number | ''>(node?.customerId || '')
  const [cn, setCn] = useState(node?.cn || '')
  const [mail, setMail] = useState(node?.mail || '')
  const [external, setExternal] = useState(node?.external || false)
  const [branch, setBranch] = useState(node?.branch || false)

  // Flatten tree for parent dropdown
  const flatNodes: { id: number; name: string; depth: number }[] = []
  const flatten = (nodes: any[], depth = 0) => {
    for (const n of nodes) {
      flatNodes.push({ id: n.id, name: n.name, depth })
      if (n.children) flatten(n.children, depth + 1)
    }
  }
  flatten(tree)

  return (
    <div className="border rounded p-4">
      <h3 className="font-bold mb-3">{node ? 'Edit Node' : 'New Node'}</h3>
      <div className="space-y-3">
        <div>
          <label className="block text-xs text-gray-500 mb-1">Name *</label>
          <input value={name} onChange={e => setName(e.target.value)}
            className="w-full px-2 py-1.5 border rounded text-sm" />
        </div>
        <div>
          <label className="block text-xs text-gray-500 mb-1">Parent Node</label>
          <select value={parentId} onChange={e => setParentId(e.target.value ? Number(e.target.value) : '')}
            className="w-full px-2 py-1.5 border rounded text-sm">
            <option value="">— Root —</option>
            {flatNodes.filter(n => n.id !== node?.id).map(n => (
              <option key={n.id} value={n.id}>{'  '.repeat(n.depth) + n.name}</option>
            ))}
          </select>
        </div>
        <div>
          <label className="block text-xs text-gray-500 mb-1">Customer</label>
          <select value={customerId} onChange={e => setCustomerId(e.target.value ? Number(e.target.value) : '')}
            className="w-full px-2 py-1.5 border rounded text-sm">
            <option value="">— None —</option>
            {customers.map((c: any) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </div>
        <div className="grid grid-cols-2 gap-3">
          <div>
            <label className="block text-xs text-gray-500 mb-1">CN</label>
            <input value={cn} onChange={e => setCn(e.target.value)}
              className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
          <div>
            <label className="block text-xs text-gray-500 mb-1">Mail</label>
            <input value={mail} onChange={e => setMail(e.target.value)}
              className="w-full px-2 py-1.5 border rounded text-sm" />
          </div>
        </div>
        <div className="flex gap-4">
          <label className="flex items-center gap-1 text-sm">
            <input type="checkbox" checked={external} onChange={e => setExternal(e.target.checked)} /> External
          </label>
          <label className="flex items-center gap-1 text-sm">
            <input type="checkbox" checked={branch} onChange={e => setBranch(e.target.checked)} /> Branch
          </label>
        </div>
        <div className="flex gap-2 pt-2">
          <button
            onClick={() => onSave({
              name, parentId: parentId || null, customerId: customerId || null,
              cn: cn || null, mail: mail || null, external, branch
            })}
            disabled={!name.trim()}
            className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700 disabled:opacity-50"
          >
            Save
          </button>
          <button onClick={onCancel} className="px-3 py-1.5 bg-gray-200 rounded text-sm hover:bg-gray-300">Cancel</button>
        </div>
      </div>
    </div>
  )
}

// ═══════════════════════════════════════════════════════════════
// Customers Tab
// ═══════════════════════════════════════════════════════════════

function CustomersTab() {
  const [items, setItems] = useState<any[]>([])
  const [zones, setZones] = useState<any[]>([])
  const [search, setSearch] = useState('')
  const [showForm, setShowForm] = useState(false)
  const [editItem, setEditItem] = useState<any>(null)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    try {
      const [custRes, zoneRes] = await Promise.all([
        adminCustomersApi.getAll(search || undefined),
        zonesApi.getAll(),
      ])
      setItems(custRes.data)
      setZones(zoneRes.data)
    } catch { setError('Failed to load') }
  }, [search])

  useEffect(() => { load() }, [load])

  const handleSave = async (data: any) => {
    try {
      if (editItem) {
        await adminCustomersApi.update(editItem.id, data)
      } else {
        await adminCustomersApi.create(data)
      }
      setShowForm(false)
      setEditItem(null)
      await load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Save failed')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this customer?')) return
    try {
      await adminCustomersApi.delete(id)
      await load()
    } catch (e: any) {
      setError(e.response?.data || 'Delete failed')
    }
  }

  return (
    <div>
      {error && <div className="mb-2 p-2 bg-red-50 text-red-700 text-sm rounded">{error}</div>}
      <div className="flex gap-2 mb-3">
        <input
          placeholder="Search customers..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          className="px-3 py-1.5 border rounded text-sm w-64"
        />
        <button
          onClick={() => { setEditItem(null); setShowForm(true) }}
          className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700"
        >
          + New Customer
        </button>
      </div>

      {showForm && (
        <div className="mb-4 border rounded p-4 bg-gray-50">
          <CustomerForm
            item={editItem}
            zones={zones}
            onSave={handleSave}
            onCancel={() => { setShowForm(false); setEditItem(null) }}
          />
        </div>
      )}

      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left px-3 py-2 border-b">ID</th>
            <th className="text-left px-3 py-2 border-b">Name</th>
            <th className="text-left px-3 py-2 border-b">KD Ident</th>
            <th className="text-left px-3 py-2 border-b">DNS</th>
            <th className="text-left px-3 py-2 border-b">DHCP</th>
            <th className="text-left px-3 py-2 border-b">RADIUS</th>
            <th className="text-left px-3 py-2 border-b">Actions</th>
          </tr>
        </thead>
        <tbody>
          {items.map((c) => (
            <tr key={c.id} className="hover:bg-gray-50">
              <td className="px-3 py-1.5 border-b">{c.id}</td>
              <td className="px-3 py-1.5 border-b font-medium">{c.name}</td>
              <td className="px-3 py-1.5 border-b font-mono text-xs">{c.kdIdent || '—'}</td>
              <td className="px-3 py-1.5 border-b">{c.dnsExport ? <Badge color="green">Yes</Badge> : '—'}</td>
              <td className="px-3 py-1.5 border-b">{c.dhcpExport ? <Badge color="green">Yes</Badge> : '—'}</td>
              <td className="px-3 py-1.5 border-b">{c.radiusExport ? <Badge color="green">Yes</Badge> : '—'}</td>
              <td className="px-3 py-1.5 border-b">
                <button onClick={() => { setEditItem(c); setShowForm(true) }}
                  className="text-blue-600 hover:underline mr-2 text-xs">Edit</button>
                <button onClick={() => handleDelete(c.id)}
                  className="text-red-600 hover:underline text-xs">Delete</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function CustomerForm({ item, zones, onSave, onCancel }: {
  item: any; zones: any[]; onSave: (data: any) => void; onCancel: () => void
}) {
  const [name, setName] = useState(item?.name || '')
  const [kdIdent, setKdIdent] = useState(item?.kdIdent || '')
  const [radiusExport, setRadiusExport] = useState(item?.radiusExport || false)
  const [dnsExport, setDnsExport] = useState(item?.dnsExport || false)
  const [dhcpExport, setDhcpExport] = useState(item?.dhcpExport || false)
  const [defaultZoneId, setDefaultZoneId] = useState<number | ''>(item?.defaultZoneId || '')

  return (
    <div>
      <h3 className="font-bold mb-3">{item ? 'Edit Customer' : 'New Customer'}</h3>
      <div className="grid grid-cols-2 gap-3">
        <div>
          <label className="block text-xs text-gray-500 mb-1">Name *</label>
          <input value={name} onChange={e => setName(e.target.value)}
            className="w-full px-2 py-1.5 border rounded text-sm" />
        </div>
        <div>
          <label className="block text-xs text-gray-500 mb-1">KD Ident</label>
          <input value={kdIdent} onChange={e => setKdIdent(e.target.value)}
            className="w-full px-2 py-1.5 border rounded text-sm" />
        </div>
        <div>
          <label className="block text-xs text-gray-500 mb-1">Default Zone</label>
          <select value={defaultZoneId} onChange={e => setDefaultZoneId(e.target.value ? Number(e.target.value) : '')}
            className="w-full px-2 py-1.5 border rounded text-sm">
            <option value="">— None —</option>
            {zones.map((z: any) => <option key={z.id} value={z.id}>{z.name}</option>)}
          </select>
        </div>
        <div className="flex items-end gap-4">
          <label className="flex items-center gap-1 text-sm">
            <input type="checkbox" checked={dnsExport} onChange={e => setDnsExport(e.target.checked)} /> DNS
          </label>
          <label className="flex items-center gap-1 text-sm">
            <input type="checkbox" checked={dhcpExport} onChange={e => setDhcpExport(e.target.checked)} /> DHCP
          </label>
          <label className="flex items-center gap-1 text-sm">
            <input type="checkbox" checked={radiusExport} onChange={e => setRadiusExport(e.target.checked)} /> RADIUS
          </label>
        </div>
      </div>
      <div className="flex gap-2 mt-3">
        <button
          onClick={() => onSave({
            name, kdIdent: kdIdent || null, radiusExport, dnsExport, dhcpExport,
            defaultZoneId: defaultZoneId || null
          })}
          disabled={!name.trim()}
          className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700 disabled:opacity-50"
        >Save</button>
        <button onClick={onCancel} className="px-3 py-1.5 bg-gray-200 rounded text-sm hover:bg-gray-300">Cancel</button>
      </div>
    </div>
  )
}

// ═══════════════════════════════════════════════════════════════
// Users & Roles Tab
// ═══════════════════════════════════════════════════════════════

function UsersTab() {
  const [users, setUsers] = useState<any[]>([])
  const [roles, setRoles] = useState<any[]>([])
  const [nodes, setNodes] = useState<any[]>([])
  const [selectedUser, setSelectedUser] = useState<any>(null)
  const [nodeRoles, setNodeRoles] = useState<any[]>([])
  const [showAssign, setShowAssign] = useState(false)
  const [assignNodeId, setAssignNodeId] = useState<number | ''>('')
  const [assignRoleId, setAssignRoleId] = useState<number | ''>('')
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    try {
      const [uRes, rRes, nRes] = await Promise.all([
        adminUsersApi.getAll(),
        adminRolesApi.getAll(),
        adminNodesApi.getAll(),
      ])
      setUsers(uRes.data)
      setRoles(rRes.data)
      setNodes(nRes.data)
    } catch { setError('Failed to load') }
  }, [])

  useEffect(() => { load() }, [load])

  const selectUser = async (user: any) => {
    setSelectedUser(user)
    try {
      const res = await adminUsersApi.getNodeRoles(user.id)
      setNodeRoles(res.data)
    } catch { setNodeRoles([]) }
  }

  const handleToggleActive = async (user: any) => {
    try {
      await adminUsersApi.update(user.id, {
        displayName: user.displayName,
        email: user.email,
        isActive: !user.isActive
      })
      await load()
      if (selectedUser?.id === user.id) {
        setSelectedUser({ ...user, isActive: !user.isActive })
      }
    } catch (e: any) {
      setError(e.response?.data || 'Update failed')
    }
  }

  const handleAssign = async () => {
    if (!selectedUser || !assignNodeId || !assignRoleId) return
    try {
      await adminUsersApi.assignNodeRole(selectedUser.id, {
        nodeId: Number(assignNodeId),
        roleId: Number(assignRoleId)
      })
      setShowAssign(false)
      setAssignNodeId('')
      setAssignRoleId('')
      const res = await adminUsersApi.getNodeRoles(selectedUser.id)
      setNodeRoles(res.data)
      await load()
      setError('')
    } catch (e: any) {
      setError(e.response?.data || 'Assignment failed')
    }
  }

  const handleRemoveAssignment = async (assignmentId: number) => {
    if (!selectedUser) return
    try {
      await adminUsersApi.removeNodeRole(selectedUser.id, assignmentId)
      const res = await adminUsersApi.getNodeRoles(selectedUser.id)
      setNodeRoles(res.data)
      await load()
    } catch (e: any) {
      setError(e.response?.data || 'Remove failed')
    }
  }

  const handleResetPassword = async () => {
    if (!selectedUser) return
    const newPw = prompt('Enter new password:')
    if (!newPw) return
    try {
      await adminUsersApi.resetPassword(selectedUser.id, newPw)
      alert('Password reset successfully')
    } catch (e: any) {
      setError(e.response?.data || 'Reset failed')
    }
  }

  return (
    <div className="flex gap-4">
      {error && <div className="mb-2 p-2 bg-red-50 text-red-700 text-sm rounded absolute top-0 right-0 m-4 z-10">{error}</div>}

      {/* Users list */}
      <div className="w-1/2 border rounded">
        <div className="p-2 border-b bg-gray-50 text-sm font-medium">Users ({users.length})</div>
        <div className="max-h-[600px] overflow-auto">
          {users.map((u) => (
            <div
              key={u.id}
              onClick={() => selectUser(u)}
              className={`px-3 py-2 border-b cursor-pointer text-sm hover:bg-gray-50 ${
                selectedUser?.id === u.id ? 'bg-blue-50' : ''
              }`}
            >
              <div className="flex justify-between items-center">
                <span className="font-medium">{u.username}</span>
                <span className={`text-xs px-1.5 py-0.5 rounded ${u.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'}`}>
                  {u.isActive ? 'Active' : 'Inactive'}
                </span>
              </div>
              <div className="text-xs text-gray-400">
                {u.displayName || '—'} | {u.email || '—'}
              </div>
              {u.nodeRoles?.length > 0 && (
                <div className="flex gap-1 mt-1 flex-wrap">
                  {u.nodeRoles.map((nr: any) => (
                    <span key={nr.id} className="text-xs bg-purple-100 text-purple-700 px-1 rounded">
                      {nr.roleName}@{nr.nodeName}
                    </span>
                  ))}
                </div>
              )}
            </div>
          ))}
        </div>
      </div>

      {/* User detail */}
      <div className="w-1/2">
        {selectedUser ? (
          <div className="border rounded p-4">
            <div className="flex justify-between items-start mb-3">
              <div>
                <h3 className="font-bold text-lg">{selectedUser.username}</h3>
                <p className="text-sm text-gray-500">{selectedUser.displayName} | {selectedUser.email}</p>
              </div>
              <div className="flex gap-1">
                <button
                  onClick={() => handleToggleActive(selectedUser)}
                  className={`px-2 py-1 text-xs rounded ${
                    selectedUser.isActive
                      ? 'bg-red-100 text-red-700 hover:bg-red-200'
                      : 'bg-green-100 text-green-700 hover:bg-green-200'
                  }`}
                >
                  {selectedUser.isActive ? 'Deactivate' : 'Activate'}
                </button>
                <button
                  onClick={handleResetPassword}
                  className="px-2 py-1 text-xs bg-gray-200 rounded hover:bg-gray-300"
                >
                  Reset Password
                </button>
              </div>
            </div>

            <dl className="grid grid-cols-2 gap-1 text-sm mb-4">
              <dt className="text-gray-500">Created</dt>
              <dd>{new Date(selectedUser.createdAt).toLocaleDateString()}</dd>
              <dt className="text-gray-500">Last Login</dt>
              <dd>{selectedUser.lastLogin ? new Date(selectedUser.lastLogin).toLocaleString() : 'Never'}</dd>
            </dl>

            {/* Node-Role Assignments */}
            <div className="border-t pt-3">
              <div className="flex justify-between items-center mb-2">
                <h4 className="font-medium text-sm">Node-Role Assignments</h4>
                <button
                  onClick={() => setShowAssign(!showAssign)}
                  className="px-2 py-1 text-xs bg-blue-600 text-white rounded hover:bg-blue-700"
                >
                  + Assign
                </button>
              </div>

              {showAssign && (
                <div className="flex gap-2 mb-3 items-end bg-blue-50 p-2 rounded">
                  <div className="flex-1">
                    <label className="block text-xs text-gray-500 mb-1">Node</label>
                    <select value={assignNodeId} onChange={e => setAssignNodeId(e.target.value ? Number(e.target.value) : '')}
                      className="w-full px-2 py-1 border rounded text-sm">
                      <option value="">Select...</option>
                      {nodes.map((n: any) => <option key={n.id} value={n.id}>{n.name}</option>)}
                    </select>
                  </div>
                  <div className="flex-1">
                    <label className="block text-xs text-gray-500 mb-1">Role</label>
                    <select value={assignRoleId} onChange={e => setAssignRoleId(e.target.value ? Number(e.target.value) : '')}
                      className="w-full px-2 py-1 border rounded text-sm">
                      <option value="">Select...</option>
                      {roles.map((r: any) => <option key={r.id} value={r.id}>{r.name}</option>)}
                    </select>
                  </div>
                  <button
                    onClick={handleAssign}
                    disabled={!assignNodeId || !assignRoleId}
                    className="px-3 py-1 bg-blue-600 text-white rounded text-sm hover:bg-blue-700 disabled:opacity-50"
                  >
                    Add
                  </button>
                </div>
              )}

              {nodeRoles.length === 0 ? (
                <div className="text-xs text-gray-400">No assignments yet</div>
              ) : (
                <table className="w-full text-sm">
                  <thead>
                    <tr className="text-left text-xs text-gray-500">
                      <th className="py-1">Node</th>
                      <th className="py-1">Role</th>
                      <th className="py-1">Since</th>
                      <th className="py-1"></th>
                    </tr>
                  </thead>
                  <tbody>
                    {nodeRoles.map((nr: any) => (
                      <tr key={nr.id} className="border-t">
                        <td className="py-1">{nr.nodeName}</td>
                        <td className="py-1">
                          <span className="bg-purple-100 text-purple-700 px-1.5 py-0.5 rounded text-xs">
                            {nr.roleName}
                          </span>
                        </td>
                        <td className="py-1 text-xs text-gray-400">
                          {new Date(nr.createdAt).toLocaleDateString()}
                        </td>
                        <td className="py-1">
                          <button
                            onClick={() => handleRemoveAssignment(nr.id)}
                            className="text-red-500 hover:text-red-700 text-xs"
                          >
                            Remove
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>
          </div>
        ) : (
          <div className="text-gray-400 text-sm p-4">Select a user to manage roles and permissions</div>
        )}
      </div>
    </div>
  )
}

// ═══════════════════════════════════════════════════════════════
// Audit Log Tab
// ═══════════════════════════════════════════════════════════════

function AuditTab() {
  const [logs, setLogs] = useState<any[]>([])
  const [entityTypes, setEntityTypes] = useState<string[]>([])
  const [filters, setFilters] = useState({
    entity: '', entityId: '', userId: '', operation: '', from: '', to: ''
  })
  const [page, setPage] = useState(1)
  const [total, setTotal] = useState(0)
  const [expandedRow, setExpandedRow] = useState<number | null>(null)
  const pageSize = 30

  const load = useCallback(async () => {
    try {
      const params: any = { page, pageSize }
      if (filters.entity) params.entity = filters.entity
      if (filters.entityId) params.entityId = Number(filters.entityId)
      if (filters.userId) params.userId = Number(filters.userId)
      if (filters.operation) params.operation = filters.operation
      if (filters.from) params.from = filters.from
      if (filters.to) params.to = filters.to

      const [logRes, typesRes] = await Promise.all([
        auditApi.getAll(params),
        entityTypes.length === 0 ? auditApi.getEntityTypes() : Promise.resolve({ data: entityTypes }),
      ])
      setLogs(logRes.data)
      setTotal(Number(logRes.headers['x-total-count'] || 0))
      if (entityTypes.length === 0) setEntityTypes(typesRes.data)
    } catch { /* ignore */ }
  }, [page, filters, entityTypes.length])

  useEffect(() => { load() }, [load])

  const totalPages = Math.ceil(total / pageSize)

  const parseJson = (str: string | null) => {
    if (!str) return null
    try { return JSON.parse(str) } catch { return null }
  }

  return (
    <div>
      {/* Filters */}
      <div className="flex gap-2 mb-3 flex-wrap">
        <select
          value={filters.entity}
          onChange={e => { setFilters(f => ({ ...f, entity: e.target.value })); setPage(1) }}
          className="px-2 py-1.5 border rounded text-sm"
        >
          <option value="">All entities</option>
          {entityTypes.map(t => <option key={t} value={t}>{t}</option>)}
        </select>
        <input
          placeholder="Entity ID"
          value={filters.entityId}
          onChange={e => { setFilters(f => ({ ...f, entityId: e.target.value })); setPage(1) }}
          className="px-2 py-1.5 border rounded text-sm w-24"
        />
        <select
          value={filters.operation}
          onChange={e => { setFilters(f => ({ ...f, operation: e.target.value })); setPage(1) }}
          className="px-2 py-1.5 border rounded text-sm"
        >
          <option value="">All operations</option>
          <option value="Create">Create</option>
          <option value="Update">Update</option>
          <option value="Delete">Delete</option>
        </select>
        <input
          type="date"
          value={filters.from}
          onChange={e => { setFilters(f => ({ ...f, from: e.target.value })); setPage(1) }}
          className="px-2 py-1.5 border rounded text-sm"
        />
        <input
          type="date"
          value={filters.to}
          onChange={e => { setFilters(f => ({ ...f, to: e.target.value })); setPage(1) }}
          className="px-2 py-1.5 border rounded text-sm"
        />
        <button
          onClick={() => { setFilters({ entity: '', entityId: '', userId: '', operation: '', from: '', to: '' }); setPage(1) }}
          className="px-2 py-1.5 text-sm text-gray-500 hover:text-gray-700"
        >
          Clear
        </button>
        <span className="text-xs text-gray-400 self-center ml-auto">{total} entries</span>
      </div>

      {/* Table */}
      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left px-3 py-2 border-b">Timestamp</th>
            <th className="text-left px-3 py-2 border-b">User</th>
            <th className="text-left px-3 py-2 border-b">Operation</th>
            <th className="text-left px-3 py-2 border-b">Entity</th>
            <th className="text-left px-3 py-2 border-b">ID</th>
            <th className="text-left px-3 py-2 border-b">Changes</th>
          </tr>
        </thead>
        <tbody>
          {logs.map((log) => (
            <>
              <tr
                key={log.id}
                className="hover:bg-gray-50 cursor-pointer"
                onClick={() => setExpandedRow(expandedRow === log.id ? null : log.id)}
              >
                <td className="px-3 py-1.5 border-b text-xs text-gray-500">
                  {new Date(log.timestamp).toLocaleString()}
                </td>
                <td className="px-3 py-1.5 border-b">{log.username || '—'}</td>
                <td className="px-3 py-1.5 border-b">
                  <span className={`text-xs px-1.5 py-0.5 rounded ${
                    log.operation === 'Create' ? 'bg-green-100 text-green-700' :
                    log.operation === 'Delete' ? 'bg-red-100 text-red-700' :
                    'bg-yellow-100 text-yellow-700'
                  }`}>
                    {log.operation}
                  </span>
                </td>
                <td className="px-3 py-1.5 border-b font-medium">{log.entityType}</td>
                <td className="px-3 py-1.5 border-b font-mono">{log.entityId}</td>
                <td className="px-3 py-1.5 border-b text-xs text-gray-400">
                  {log.changedProperties || (log.operation === 'Create' ? 'new' : '—')}
                </td>
              </tr>
              {expandedRow === log.id && (
                <tr key={`${log.id}-detail`}>
                  <td colSpan={6} className="px-3 py-2 border-b bg-gray-50">
                    <div className="grid grid-cols-2 gap-4 text-xs">
                      {log.oldValues && (
                        <div>
                          <div className="font-medium text-gray-500 mb-1">Old Values</div>
                          <pre className="bg-white p-2 rounded border overflow-auto max-h-48">
                            {JSON.stringify(parseJson(log.oldValues), null, 2)}
                          </pre>
                        </div>
                      )}
                      {log.newValues && (
                        <div>
                          <div className="font-medium text-gray-500 mb-1">New Values</div>
                          <pre className="bg-white p-2 rounded border overflow-auto max-h-48">
                            {JSON.stringify(parseJson(log.newValues), null, 2)}
                          </pre>
                        </div>
                      )}
                    </div>
                  </td>
                </tr>
              )}
            </>
          ))}
        </tbody>
      </table>

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex justify-center gap-2 mt-3">
          <button
            onClick={() => setPage(p => Math.max(1, p - 1))}
            disabled={page === 1}
            className="px-2 py-1 border rounded text-sm disabled:opacity-50"
          >
            Prev
          </button>
          <span className="text-sm self-center">
            Page {page} of {totalPages}
          </span>
          <button
            onClick={() => setPage(p => Math.min(totalPages, p + 1))}
            disabled={page >= totalPages}
            className="px-2 py-1 border rounded text-sm disabled:opacity-50"
          >
            Next
          </button>
        </div>
      )}
    </div>
  )
}

// ═══════════════════════════════════════════════════════════════
// Helper components
// ═══════════════════════════════════════════════════════════════

function Badge({ color, children }: { color: string; children: React.ReactNode }) {
  const colors: Record<string, string> = {
    green: 'bg-green-100 text-green-700',
    red: 'bg-red-100 text-red-700',
    blue: 'bg-blue-100 text-blue-700',
    yellow: 'bg-yellow-100 text-yellow-700',
  }
  return (
    <span className={`text-xs px-1.5 py-0.5 rounded ${colors[color] || colors.blue}`}>
      {children}
    </span>
  )
}
