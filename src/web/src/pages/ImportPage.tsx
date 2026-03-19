import { useState, useEffect, useCallback, useRef } from 'react'
import { importApi } from '../services/api'

export default function ImportPage() {
  const [jobs, setJobs] = useState<any[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [importType, setImportType] = useState<'devices' | 'networks'>('devices')
  const [file, setFile] = useState<File | null>(null)
  const [uploading, setUploading] = useState(false)
  const [result, setResult] = useState<any>(null)
  const [dragOver, setDragOver] = useState(false)
  const fileRef = useRef<HTMLInputElement>(null)

  const loadJobs = useCallback(async () => {
    try {
      const { data, headers } = await importApi.getAll({ page })
      setJobs(data)
      setTotal(parseInt(headers['x-total-count'] || '0'))
    } catch { /* ignore */ }
  }, [page])

  useEffect(() => { loadJobs() }, [loadJobs])

  const handleUpload = async () => {
    if (!file) return
    setUploading(true)
    setResult(null)
    try {
      const { data } = importType === 'devices'
        ? await importApi.importDevices(file)
        : await importApi.importNetworks(file)
      setResult(data)
      setFile(null)
      if (fileRef.current) fileRef.current.value = ''
      loadJobs()
    } catch (err: any) {
      setResult({ status: 'Failed', errorDetails: err.response?.data?.error || 'Upload failed' })
    } finally {
      setUploading(false)
    }
  }

  const handleDrop = (e: React.DragEvent) => {
    e.preventDefault()
    setDragOver(false)
    const droppedFile = e.dataTransfer.files[0]
    if (droppedFile) setFile(droppedFile)
  }

  const pageSize = 50
  const totalPages = Math.ceil(total / pageSize)

  return (
    <div className="p-4 max-w-5xl mx-auto">
      <h2 className="text-xl font-semibold mb-4">Data Import</h2>

      {/* Upload section */}
      <div className="bg-white border rounded-lg p-4 mb-6">
        <div className="flex gap-4 mb-3">
          <label className="flex items-center gap-2">
            <input type="radio" checked={importType === 'devices'} onChange={() => setImportType('devices')} />
            <span className="text-sm font-medium">Devices</span>
          </label>
          <label className="flex items-center gap-2">
            <input type="radio" checked={importType === 'networks'} onChange={() => setImportType('networks')} />
            <span className="text-sm font-medium">Networks</span>
          </label>
        </div>

        <div className="text-xs text-gray-500 mb-3">
          CSV format (semicolon-delimited). Required columns:
          {importType === 'devices' ? ' label' : ' cidr'}.
          Optional: {importType === 'devices' ? 'type, serialno, node, mac, ip, hostname' : 'name, routingdomain, description'}.
        </div>

        <div
          className={`border-2 border-dashed rounded-lg p-6 text-center ${dragOver ? 'border-blue-500 bg-blue-50' : 'border-gray-300'}`}
          onDragOver={(e) => { e.preventDefault(); setDragOver(true) }}
          onDragLeave={() => setDragOver(false)}
          onDrop={handleDrop}
        >
          {file ? (
            <div className="text-sm">
              <span className="font-medium">{file.name}</span>
              <span className="text-gray-400 ml-2">({(file.size / 1024).toFixed(1)} KB)</span>
              <button onClick={() => { setFile(null); if (fileRef.current) fileRef.current.value = '' }}
                className="ml-2 text-red-500 hover:underline">Remove</button>
            </div>
          ) : (
            <div className="text-sm text-gray-400">
              Drag & drop a CSV file here, or{' '}
              <button onClick={() => fileRef.current?.click()} className="text-blue-600 hover:underline">browse</button>
            </div>
          )}
          <input ref={fileRef} type="file" accept=".csv,.txt" className="hidden"
            onChange={(e) => { if (e.target.files?.[0]) setFile(e.target.files[0]) }} />
        </div>

        <div className="flex items-center gap-3 mt-3">
          <button onClick={handleUpload} disabled={!file || uploading}
            className="px-4 py-2 bg-blue-600 text-white rounded text-sm hover:bg-blue-700 disabled:opacity-40">
            {uploading ? 'Importing...' : 'Import'}
          </button>
        </div>

        {/* Result */}
        {result && (
          <div className={`mt-3 p-3 rounded text-sm ${result.status === 'Failed' ? 'bg-red-50 border border-red-200' : 'bg-green-50 border border-green-200'}`}>
            <div className="font-medium">
              Status: {result.status}
              {result.successCount !== undefined && <span className="ml-3 text-green-700">Success: {result.successCount}</span>}
              {result.errorCount > 0 && <span className="ml-3 text-red-700">Errors: {result.errorCount}</span>}
            </div>
            {result.errorDetails && (
              <pre className="mt-2 text-xs text-red-600 whitespace-pre-wrap max-h-40 overflow-auto">{result.errorDetails}</pre>
            )}
          </div>
        )}
      </div>

      {/* Job history */}
      <h3 className="text-lg font-medium mb-2">Import History</h3>
      <table className="w-full text-sm border">
        <thead className="bg-gray-50">
          <tr>
            <th className="text-left p-2">ID</th>
            <th className="text-left p-2">Type</th>
            <th className="text-left p-2">File</th>
            <th className="text-left p-2">Status</th>
            <th className="text-left p-2">Success</th>
            <th className="text-left p-2">Errors</th>
            <th className="text-left p-2">Date</th>
          </tr>
        </thead>
        <tbody>
          {jobs.map((j) => (
            <tr key={j.id} className="border-t">
              <td className="p-2">{j.id}</td>
              <td className="p-2">{j.importType}</td>
              <td className="p-2 text-xs">{j.filename}</td>
              <td className="p-2">
                <span className={`text-xs px-1.5 py-0.5 rounded ${
                  j.status === 'Completed' ? 'bg-green-100 text-green-700' :
                  j.status === 'Failed' ? 'bg-red-100 text-red-700' :
                  'bg-yellow-100 text-yellow-700'
                }`}>{j.status}</span>
              </td>
              <td className="p-2 text-green-700">{j.successCount}</td>
              <td className="p-2 text-red-700">{j.errorCount || '-'}</td>
              <td className="p-2 text-xs">{new Date(j.createdAt).toLocaleString()}</td>
            </tr>
          ))}
          {jobs.length === 0 && (
            <tr><td colSpan={7} className="p-4 text-center text-gray-400">No import jobs yet</td></tr>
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
    </div>
  )
}
