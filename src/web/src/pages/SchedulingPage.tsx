import { useState, useEffect, useCallback } from 'react'
import { scheduledTasksApi } from '../services/api'

const TASK_TYPES = ['DhcpExport', 'DnsExport', 'RadiusExport', 'IpUtilization']

export default function SchedulingPage() {
  const [tasks, setTasks] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editData, setEditData] = useState<any>(null)
  const [error, setError] = useState('')

  const loadTasks = useCallback(async () => {
    try {
      const { data } = await scheduledTasksApi.getAll()
      setTasks(data)
    } catch { /* ignore */ }
  }, [])

  useEffect(() => { loadTasks() }, [loadTasks])

  const openCreate = () => {
    setEditData({ name: '', taskType: 'DhcpExport', cronExpression: '', enabled: true, config: '' })
    setError('')
    setShowModal(true)
  }

  const openEdit = (task: any) => {
    setEditData({ ...task })
    setError('')
    setShowModal(true)
  }

  const handleSave = async () => {
    try {
      setError('')
      if (editData.id) {
        await scheduledTasksApi.update(editData.id, editData)
      } else {
        await scheduledTasksApi.create(editData)
      }
      setShowModal(false)
      loadTasks()
    } catch (err: any) {
      setError(err.response?.data?.error || 'Save failed')
    }
  }

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this task?')) return
    try {
      await scheduledTasksApi.delete(id)
      loadTasks()
    } catch (err: any) {
      alert(err.response?.data?.error || 'Delete failed')
    }
  }

  const handleRunNow = async (id: number) => {
    try {
      await scheduledTasksApi.runNow(id)
      loadTasks()
    } catch (err: any) {
      alert(err.response?.data?.error || 'Run failed')
    }
  }

  return (
    <div className="p-4 max-w-5xl mx-auto">
      <div className="flex items-center gap-3 mb-4">
        <h2 className="text-xl font-semibold flex-1">Scheduled Tasks</h2>
        <button onClick={openCreate} className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700">
          + New Task
        </button>
      </div>

      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left p-2">Name</th>
            <th className="text-left p-2">Type</th>
            <th className="text-left p-2">Cron</th>
            <th className="text-left p-2">Enabled</th>
            <th className="text-left p-2">Status</th>
            <th className="text-left p-2">Last Run</th>
            <th className="text-left p-2">Last Result</th>
            <th className="p-2 w-32"></th>
          </tr>
        </thead>
        <tbody>
          {tasks.map((t) => (
            <tr key={t.id} className="border-t hover:bg-gray-50">
              <td className="p-2 font-medium">{t.name}</td>
              <td className="p-2 text-xs">{t.taskType}</td>
              <td className="p-2 font-mono text-xs">{t.cronExpression || '-'}</td>
              <td className="p-2">
                <span className={`text-xs px-1.5 py-0.5 rounded ${t.enabled ? 'bg-green-100 text-green-700' : 'bg-gray-100 text-gray-500'}`}>
                  {t.enabled ? 'Yes' : 'No'}
                </span>
              </td>
              <td className="p-2">
                <span className={`text-xs px-1.5 py-0.5 rounded ${
                  t.status === 'Success' ? 'bg-green-100 text-green-700' :
                  t.status === 'Failed' ? 'bg-red-100 text-red-700' :
                  t.status === 'Running' ? 'bg-yellow-100 text-yellow-700' :
                  'bg-gray-100 text-gray-500'
                }`}>{t.status}</span>
              </td>
              <td className="p-2 text-xs">{t.lastRun ? new Date(t.lastRun).toLocaleString() : '-'}</td>
              <td className="p-2 text-xs max-w-[200px] truncate">{t.lastResult || '-'}</td>
              <td className="p-2 text-xs">
                <button onClick={() => handleRunNow(t.id)} className="text-green-600 hover:underline mr-2">Run</button>
                <button onClick={() => openEdit(t)} className="text-blue-600 hover:underline mr-2">Edit</button>
                <button onClick={() => handleDelete(t.id)} className="text-red-600 hover:underline">Del</button>
              </td>
            </tr>
          ))}
          {tasks.length === 0 && (
            <tr><td colSpan={8} className="p-4 text-center text-gray-400">No scheduled tasks</td></tr>
          )}
        </tbody>
      </table>

      {/* Modal */}
      {showModal && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg shadow-xl w-[450px]">
            <div className="p-4 border-b"><h3 className="font-semibold">{editData?.id ? 'Edit Task' : 'New Task'}</h3></div>
            <div className="p-4 space-y-3">
              {error && <div className="text-red-600 text-sm bg-red-50 p-2 rounded">{error}</div>}
              <div>
                <label className="block text-xs font-medium mb-1">Name *</label>
                <input value={editData?.name || ''} onChange={(e) => setEditData({ ...editData, name: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm" />
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">Type</label>
                <select value={editData?.taskType || ''} onChange={(e) => setEditData({ ...editData, taskType: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm">
                  {TASK_TYPES.map(t => <option key={t} value={t}>{t}</option>)}
                </select>
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">Cron Expression</label>
                <input value={editData?.cronExpression || ''} onChange={(e) => setEditData({ ...editData, cronExpression: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm font-mono" placeholder="0 */6 * * *" />
              </div>
              <div>
                <label className="flex items-center gap-2">
                  <input type="checkbox" checked={editData?.enabled ?? true}
                    onChange={(e) => setEditData({ ...editData, enabled: e.target.checked })} />
                  <span className="text-sm">Enabled</span>
                </label>
              </div>
              <div>
                <label className="block text-xs font-medium mb-1">Config (JSON)</label>
                <textarea value={editData?.config || ''} onChange={(e) => setEditData({ ...editData, config: e.target.value })}
                  className="w-full px-2 py-1.5 border rounded text-sm font-mono" rows={3} />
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
