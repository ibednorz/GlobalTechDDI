import { useEffect, useState, useCallback } from 'react'
import {
  dnsDomainsApi,
  dnsRecordsApi,
  dnsRecordTypesApi,
  dnsApi,
  ddnsZonesApi,
  ddnsKeysApi,
} from '../services/api'

type Tab = 'domains' | 'ddnsZones' | 'ddnsKeys'

interface RecordType {
  id: number
  name: string
  details: string
}

// ─── Placeholder hints per record type ─────────────────────────────
const RECORD_HINTS: Record<string, string> = {
  A: '192.168.1.10',
  AAAA: '2001:db8::1',
  CNAME: 'www.example.com',
  PTR: 'host.example.com',
  MX: '10 mail.example.com',
  TXT: 'v=spf1 include:example.com ~all',
  NS: 'ns1.example.com',
  SOA: 'ns1.example.com admin.example.com 2024010101 3600 900 604800 86400',
  SRV: '10 60 5060 sip.example.com',
}

export default function DnsPage() {
  const [tab, setTab] = useState<Tab>('domains')

  return (
    <div className="p-6">
      <h2 className="text-xl font-bold mb-4">DNS Management</h2>

      {/* Tab bar */}
      <div className="flex gap-1 mb-4 border-b">
        {(['domains', 'ddnsZones', 'ddnsKeys'] as Tab[]).map((t) => (
          <button
            key={t}
            onClick={() => setTab(t)}
            className={`px-4 py-2 text-sm font-medium border-b-2 -mb-px transition-colors ${
              tab === t
                ? 'border-blue-600 text-blue-600'
                : 'border-transparent text-gray-500 hover:text-gray-700'
            }`}
          >
            {t === 'domains' ? 'Domains & Records' : t === 'ddnsZones' ? 'DDNS Zones' : 'DDNS Keys'}
          </button>
        ))}
      </div>

      {tab === 'domains' && <DomainsTab />}
      {tab === 'ddnsZones' && <DdnsZonesTab />}
      {tab === 'ddnsKeys' && <DdnsKeysTab />}
    </div>
  )
}

// ════════════════════════════════════════════════════════════════════
// Domains & Records Tab
// ════════════════════════════════════════════════════════════════════

function DomainsTab() {
  const [domains, setDomains] = useState<any[]>([])
  const [selectedDomain, setSelectedDomain] = useState<any | null>(null)
  const [records, setRecords] = useState<any[]>([])
  const [recordTypes, setRecordTypes] = useState<RecordType[]>([])
  const [search, setSearch] = useState('')
  const [dnsSearch, setDnsSearch] = useState('')
  const [dnsSearchResults, setDnsSearchResults] = useState<any>(null)
  const [showDomainModal, setShowDomainModal] = useState(false)
  const [showRecordModal, setShowRecordModal] = useState(false)
  const [editingDomain, setEditingDomain] = useState<any | null>(null)
  const [editingRecord, setEditingRecord] = useState<any | null>(null)
  const [error, setError] = useState('')

  const loadDomains = useCallback(async () => {
    try {
      const { data } = await dnsDomainsApi.getAll({ search: search || undefined })
      setDomains(data)
    } catch {
      setError('Failed to load domains')
    }
  }, [search])

  const loadRecords = useCallback(async (domainId: number) => {
    try {
      const { data } = await dnsRecordsApi.getByDomain(domainId)
      setRecords(data)
    } catch {
      setError('Failed to load records')
    }
  }, [])

  useEffect(() => {
    loadDomains()
  }, [loadDomains])

  useEffect(() => {
    dnsRecordTypesApi.getAll().then((r) => setRecordTypes(r.data))
  }, [])

  useEffect(() => {
    if (selectedDomain) {
      loadRecords(selectedDomain.id)
    } else {
      setRecords([])
    }
  }, [selectedDomain, loadRecords])

  const handleDnsSearch = async () => {
    if (!dnsSearch.trim()) return
    try {
      const { data } = await dnsApi.search(dnsSearch)
      setDnsSearchResults(data)
    } catch {
      setError('Search failed')
    }
  }

  const handleExportZone = async () => {
    if (!selectedDomain) return
    try {
      const { data } = await dnsApi.exportZone(selectedDomain.id)
      const blob = new Blob([data], { type: 'text/plain' })
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `${selectedDomain.domain}.zone`
      a.click()
      URL.revokeObjectURL(url)
    } catch {
      setError('Export failed')
    }
  }

  const handleDeleteDomain = async (id: number) => {
    if (!confirm('Delete this domain?')) return
    await dnsDomainsApi.delete(id)
    if (selectedDomain?.id === id) {
      setSelectedDomain(null)
      setRecords([])
    }
    loadDomains()
  }

  const handleDeleteRecord = async (id: number) => {
    if (!confirm('Delete this record?')) return
    await dnsRecordsApi.delete(id)
    if (selectedDomain) loadRecords(selectedDomain.id)
  }

  return (
    <>
      {error && (
        <div className="bg-red-50 border border-red-200 text-red-700 px-3 py-2 rounded mb-3 text-sm">
          {error}
          <button onClick={() => setError('')} className="float-right font-bold">&times;</button>
        </div>
      )}

      {/* DNS Search bar */}
      <div className="flex gap-2 mb-4">
        <input
          type="text"
          placeholder="Search all DNS records..."
          value={dnsSearch}
          onChange={(e) => {
            setDnsSearch(e.target.value)
            if (!e.target.value) setDnsSearchResults(null)
          }}
          onKeyDown={(e) => e.key === 'Enter' && handleDnsSearch()}
          className="px-3 py-2 border rounded-md w-80 text-sm"
        />
        <button
          onClick={handleDnsSearch}
          className="px-4 py-2 bg-blue-600 text-white rounded-md text-sm hover:bg-blue-700"
        >
          Search DNS
        </button>
        {dnsSearchResults && (
          <button
            onClick={() => { setDnsSearchResults(null); setDnsSearch('') }}
            className="px-3 py-2 text-sm text-gray-500 hover:text-gray-700"
          >
            Clear results
          </button>
        )}
      </div>

      {/* DNS Search Results */}
      {dnsSearchResults && (
        <div className="mb-4 border rounded-lg p-4 bg-blue-50">
          <h3 className="font-semibold text-sm mb-2">Search Results for "{dnsSearch}"</h3>
          {dnsSearchResults.domains?.length > 0 && (
            <div className="mb-3">
              <div className="text-xs font-medium text-gray-500 mb-1">Domains ({dnsSearchResults.domains.length})</div>
              {dnsSearchResults.domains.map((d: any) => (
                <div
                  key={d.id}
                  className="text-sm font-mono cursor-pointer hover:text-blue-600"
                  onClick={() => {
                    setSelectedDomain(d)
                    setDnsSearchResults(null)
                    setDnsSearch('')
                  }}
                >
                  {d.domain} {d.customer?.name && <span className="text-gray-400">({d.customer.name})</span>}
                </div>
              ))}
            </div>
          )}
          {dnsSearchResults.records?.length > 0 && (
            <div>
              <div className="text-xs font-medium text-gray-500 mb-1">Records ({dnsSearchResults.records.length})</div>
              <table className="w-full text-sm">
                <thead><tr className="text-left text-xs text-gray-500">
                  <th className="pr-3">Domain</th><th className="pr-3">Type</th><th className="pr-3">Name</th><th>Value</th>
                </tr></thead>
                <tbody>
                  {dnsSearchResults.records.map((r: any) => (
                    <tr key={r.id} className="font-mono">
                      <td className="pr-3 text-blue-600 cursor-pointer hover:underline"
                        onClick={async () => {
                          const { data } = await dnsDomainsApi.get(r.dnsDomainId)
                          setSelectedDomain(data)
                          setDnsSearchResults(null)
                          setDnsSearch('')
                        }}
                      >{r.dnsDomain?.domain}</td>
                      <td className="pr-3"><TypeBadge name={r.recordType?.name} /></td>
                      <td className="pr-3">{r.name}</td>
                      <td className="text-gray-600">{r.value}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
          {(!dnsSearchResults.domains?.length && !dnsSearchResults.records?.length) && (
            <div className="text-sm text-gray-500">No results found</div>
          )}
        </div>
      )}

      <div className="grid grid-cols-3 gap-4">
        {/* ── Left: Domain List ───────────────────────────────── */}
        <div className="border rounded-lg">
          <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b flex justify-between items-center">
            <span>DNS Domains ({domains.length})</span>
            <button
              onClick={() => { setEditingDomain(null); setShowDomainModal(true) }}
              className="px-2 py-0.5 bg-blue-600 text-white rounded text-xs hover:bg-blue-700"
            >
              + Add
            </button>
          </div>
          <div className="p-2">
            <input
              type="text"
              placeholder="Filter domains..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="px-2 py-1 border rounded w-full text-sm mb-2"
            />
          </div>
          <div className="max-h-[500px] overflow-auto">
            {domains.map((domain) => (
              <div
                key={domain.id}
                onClick={() => setSelectedDomain(domain)}
                className={`px-3 py-2 text-sm cursor-pointer border-b hover:bg-blue-50 flex justify-between items-center ${
                  selectedDomain?.id === domain.id ? 'bg-blue-100' : ''
                }`}
              >
                <div>
                  <div className="font-mono font-medium">{domain.domain}</div>
                  <div className="text-xs text-gray-500">
                    {domain.customer?.name || ''}
                    {domain.details ? ` — ${domain.details}` : ''}
                  </div>
                </div>
                <div className="flex gap-1">
                  <button
                    onClick={(e) => { e.stopPropagation(); setEditingDomain(domain); setShowDomainModal(true) }}
                    className="text-gray-400 hover:text-blue-600 text-xs px-1"
                    title="Edit"
                  >
                    Edit
                  </button>
                  <button
                    onClick={(e) => { e.stopPropagation(); handleDeleteDomain(domain.id) }}
                    className="text-gray-400 hover:text-red-600 text-xs px-1"
                    title="Delete"
                  >
                    Del
                  </button>
                </div>
              </div>
            ))}
            {domains.length === 0 && (
              <div className="px-3 py-8 text-center text-gray-400 text-sm">No domains found</div>
            )}
          </div>
        </div>

        {/* ── Right: Records ──────────────────────────────────── */}
        <div className="col-span-2 border rounded-lg">
          <div className="bg-gray-100 px-3 py-2 font-semibold text-sm border-b flex justify-between items-center">
            <span>
              Records {selectedDomain ? `for ${selectedDomain.domain}` : ''} ({records.length})
            </span>
            <div className="flex gap-2">
              {selectedDomain && (
                <>
                  <button
                    onClick={handleExportZone}
                    className="px-2 py-0.5 bg-green-600 text-white rounded text-xs hover:bg-green-700"
                  >
                    Export Zone
                  </button>
                  <button
                    onClick={() => { setEditingRecord(null); setShowRecordModal(true) }}
                    className="px-2 py-0.5 bg-blue-600 text-white rounded text-xs hover:bg-blue-700"
                  >
                    + Add Record
                  </button>
                </>
              )}
            </div>
          </div>
          <div className="max-h-[550px] overflow-auto">
            {records.length > 0 && (
              <table className="w-full text-sm">
                <thead className="bg-gray-50 sticky top-0">
                  <tr>
                    <th className="px-3 py-1.5 text-left">Type</th>
                    <th className="px-3 py-1.5 text-left">Name</th>
                    <th className="px-3 py-1.5 text-left">Value</th>
                    <th className="px-3 py-1.5 text-left">TTL</th>
                    <th className="px-3 py-1.5 text-left">Comment</th>
                    <th className="px-3 py-1.5 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {records.map((rec) => (
                    <tr key={rec.id} className="border-t hover:bg-gray-50">
                      <td className="px-3 py-1.5">
                        <TypeBadge name={rec.recordType?.name} />
                      </td>
                      <td className="px-3 py-1.5 font-mono">{rec.name}</td>
                      <td className="px-3 py-1.5 font-mono text-gray-600 max-w-[300px] truncate" title={rec.value}>
                        {rec.value}
                      </td>
                      <td className="px-3 py-1.5 text-gray-500">{rec.ttl || '-'}</td>
                      <td className="px-3 py-1.5 text-gray-400 text-xs max-w-[150px] truncate">{rec.comment || ''}</td>
                      <td className="px-3 py-1.5 text-right">
                        <button
                          onClick={() => { setEditingRecord(rec); setShowRecordModal(true) }}
                          className="text-blue-600 hover:underline text-xs mr-2"
                        >
                          Edit
                        </button>
                        <button
                          onClick={() => handleDeleteRecord(rec.id)}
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
            {selectedDomain && records.length === 0 && (
              <div className="px-3 py-8 text-center text-gray-400 text-sm">
                No records — click "+ Add Record" to create one
              </div>
            )}
            {!selectedDomain && (
              <div className="px-3 py-8 text-center text-gray-400 text-sm">Select a domain</div>
            )}
          </div>
        </div>
      </div>

      {/* ── Domain Modal ──────────────────────────────────────── */}
      {showDomainModal && (
        <DomainModal
          domain={editingDomain}
          onClose={() => setShowDomainModal(false)}
          onSaved={() => {
            setShowDomainModal(false)
            loadDomains()
          }}
          onError={setError}
        />
      )}

      {/* ── Record Modal ──────────────────────────────────────── */}
      {showRecordModal && selectedDomain && (
        <RecordModal
          record={editingRecord}
          domainId={selectedDomain.id}
          recordTypes={recordTypes}
          onClose={() => setShowRecordModal(false)}
          onSaved={() => {
            setShowRecordModal(false)
            loadRecords(selectedDomain.id)
          }}
          onError={setError}
        />
      )}
    </>
  )
}

// ════════════════════════════════════════════════════════════════════
// DDNS Zones Tab
// ════════════════════════════════════════════════════════════════════

function DdnsZonesTab() {
  const [zones, setZones] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editing, setEditing] = useState<any | null>(null)
  const [domains, setDomains] = useState<any[]>([])
  const [keys, setKeys] = useState<any[]>([])
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    try {
      const [z, d, k] = await Promise.all([
        ddnsZonesApi.getAll(),
        dnsDomainsApi.getAll(),
        ddnsKeysApi.getAll(),
      ])
      setZones(z.data)
      setDomains(d.data)
      setKeys(k.data)
    } catch {
      setError('Failed to load DDNS zones')
    }
  }, [])

  useEffect(() => { load() }, [load])

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this DDNS zone?')) return
    await ddnsZonesApi.delete(id)
    load()
  }

  return (
    <>
      {error && (
        <div className="bg-red-50 border border-red-200 text-red-700 px-3 py-2 rounded mb-3 text-sm">
          {error}<button onClick={() => setError('')} className="float-right font-bold">&times;</button>
        </div>
      )}

      <div className="flex justify-between mb-3">
        <div className="text-sm text-gray-500">{zones.length} DDNS zone(s)</div>
        <button
          onClick={() => { setEditing(null); setShowModal(true) }}
          className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700"
        >
          + Add Zone
        </button>
      </div>

      <div className="border rounded-lg overflow-hidden">
        <table className="w-full text-sm">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-3 py-2 text-left">Type</th>
              <th className="px-3 py-2 text-left">Forward Domain</th>
              <th className="px-3 py-2 text-left">Reverse Octets</th>
              <th className="px-3 py-2 text-left">Key</th>
              <th className="px-3 py-2 text-left">TTL</th>
              <th className="px-3 py-2 text-center">Updates</th>
              <th className="px-3 py-2 text-center">Export</th>
              <th className="px-3 py-2 text-right">Actions</th>
            </tr>
          </thead>
          <tbody>
            {zones.map((z) => (
              <tr key={z.id} className="border-t hover:bg-gray-50">
                <td className="px-3 py-2">
                  <span className={`text-xs px-1.5 py-0.5 rounded ${z.isReverseZone ? 'bg-orange-100 text-orange-700' : 'bg-green-100 text-green-700'}`}>
                    {z.isReverseZone ? 'Reverse' : 'Forward'}
                  </span>
                </td>
                <td className="px-3 py-2 font-mono">{z.forwardDomain?.domain || '-'}</td>
                <td className="px-3 py-2 font-mono text-gray-600">
                  {z.isReverseZone ? [z.reverseOctetA, z.reverseOctetB, z.reverseOctetC].filter(Boolean).join('.') : '-'}
                </td>
                <td className="px-3 py-2">{z.key?.name || '-'}</td>
                <td className="px-3 py-2">{z.ttl || '-'}</td>
                <td className="px-3 py-2 text-center">{z.updatesEnabled ? 'Yes' : 'No'}</td>
                <td className="px-3 py-2 text-center">{z.exportEnabled ? 'Yes' : 'No'}</td>
                <td className="px-3 py-2 text-right">
                  <button onClick={() => { setEditing(z); setShowModal(true) }} className="text-blue-600 hover:underline text-xs mr-2">Edit</button>
                  <button onClick={() => handleDelete(z.id)} className="text-red-600 hover:underline text-xs">Delete</button>
                </td>
              </tr>
            ))}
            {zones.length === 0 && (
              <tr><td colSpan={8} className="px-3 py-8 text-center text-gray-400 text-sm">No DDNS zones</td></tr>
            )}
          </tbody>
        </table>
      </div>

      {showModal && (
        <DdnsZoneModal
          zone={editing}
          domains={domains}
          keys={keys}
          onClose={() => setShowModal(false)}
          onSaved={() => { setShowModal(false); load() }}
          onError={setError}
        />
      )}
    </>
  )
}

// ════════════════════════════════════════════════════════════════════
// DDNS Keys Tab
// ════════════════════════════════════════════════════════════════════

function DdnsKeysTab() {
  const [keys, setKeys] = useState<any[]>([])
  const [showModal, setShowModal] = useState(false)
  const [editing, setEditing] = useState<any | null>(null)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    try {
      const { data } = await ddnsKeysApi.getAll()
      setKeys(data)
    } catch {
      setError('Failed to load DDNS keys')
    }
  }, [])

  useEffect(() => { load() }, [load])

  const handleDelete = async (id: number) => {
    if (!confirm('Delete this DDNS key?')) return
    try {
      await ddnsKeysApi.delete(id)
      load()
    } catch (err: any) {
      setError(err.response?.data?.error || 'Cannot delete key — it may be in use')
    }
  }

  return (
    <>
      {error && (
        <div className="bg-red-50 border border-red-200 text-red-700 px-3 py-2 rounded mb-3 text-sm">
          {error}<button onClick={() => setError('')} className="float-right font-bold">&times;</button>
        </div>
      )}

      <div className="flex justify-between mb-3">
        <div className="text-sm text-gray-500">{keys.length} DDNS key(s)</div>
        <button
          onClick={() => { setEditing(null); setShowModal(true) }}
          className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700"
        >
          + Add Key
        </button>
      </div>

      <div className="border rounded-lg overflow-hidden">
        <table className="w-full text-sm">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-3 py-2 text-left">Name</th>
              <th className="px-3 py-2 text-left">Algorithm</th>
              <th className="px-3 py-2 text-left">Secret</th>
              <th className="px-3 py-2 text-left">Customer</th>
              <th className="px-3 py-2 text-right">Actions</th>
            </tr>
          </thead>
          <tbody>
            {keys.map((k) => (
              <tr key={k.id} className="border-t hover:bg-gray-50">
                <td className="px-3 py-2 font-mono font-medium">{k.name}</td>
                <td className="px-3 py-2">{k.algorithm}</td>
                <td className="px-3 py-2 font-mono text-gray-400 text-xs max-w-[200px] truncate" title={k.secret}>
                  {k.secret ? '***' + k.secret.slice(-8) : '-'}
                </td>
                <td className="px-3 py-2">{k.customer?.name || '-'}</td>
                <td className="px-3 py-2 text-right">
                  <button onClick={() => { setEditing(k); setShowModal(true) }} className="text-blue-600 hover:underline text-xs mr-2">Edit</button>
                  <button onClick={() => handleDelete(k.id)} className="text-red-600 hover:underline text-xs">Delete</button>
                </td>
              </tr>
            ))}
            {keys.length === 0 && (
              <tr><td colSpan={5} className="px-3 py-8 text-center text-gray-400 text-sm">No DDNS keys</td></tr>
            )}
          </tbody>
        </table>
      </div>

      {showModal && (
        <DdnsKeyModal
          keyData={editing}
          onClose={() => setShowModal(false)}
          onSaved={() => { setShowModal(false); load() }}
          onError={setError}
        />
      )}
    </>
  )
}

// ════════════════════════════════════════════════════════════════════
// Modals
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

// ── Domain Modal ────────────────────────────────────────────────

function DomainModal({ domain, onClose, onSaved, onError }: {
  domain: any | null
  onClose: () => void
  onSaved: () => void
  onError: (e: string) => void
}) {
  const [form, setForm] = useState({
    domain: domain?.domain || '',
    details: domain?.details || '',
    isDefault: domain?.isDefault || false,
    ipAddress: domain?.ipAddress || '',
    isIpv6: domain?.isIpv6 || false,
  })

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      if (domain) {
        await dnsDomainsApi.update(domain.id, { ...domain, ...form })
      } else {
        await dnsDomainsApi.create(form)
      }
      onSaved()
    } catch (err: any) {
      onError(err.response?.data?.error || 'Failed to save domain')
    }
  }

  return (
    <Overlay onClose={onClose}>
      <form onSubmit={handleSubmit} className="p-6">
        <h3 className="text-lg font-semibold mb-4">{domain ? 'Edit Domain' : 'New Domain'}</h3>
        <div className="space-y-3">
          <Field label="Domain" required>
            <input value={form.domain} onChange={(e) => setForm({ ...form, domain: e.target.value })}
              className="input" placeholder="example.com" required />
          </Field>
          <Field label="Details">
            <input value={form.details} onChange={(e) => setForm({ ...form, details: e.target.value })}
              className="input" placeholder="Description" />
          </Field>
          <Field label="IP Address">
            <input value={form.ipAddress} onChange={(e) => setForm({ ...form, ipAddress: e.target.value })}
              className="input" placeholder="Primary IP (optional)" />
          </Field>
          <div className="flex gap-4">
            <label className="flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.isDefault} onChange={(e) => setForm({ ...form, isDefault: e.target.checked })} />
              Default domain
            </label>
            <label className="flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.isIpv6} onChange={(e) => setForm({ ...form, isIpv6: e.target.checked })} />
              IPv6
            </label>
          </div>
        </div>
        <div className="flex justify-end gap-2 mt-6">
          <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
          <button type="submit" className="btn-primary">{domain ? 'Save' : 'Create'}</button>
        </div>
      </form>
    </Overlay>
  )
}

// ── Record Modal ────────────────────────────────────────────────

function RecordModal({ record, domainId, recordTypes, onClose, onSaved, onError }: {
  record: any | null
  domainId: number
  recordTypes: RecordType[]
  onClose: () => void
  onSaved: () => void
  onError: (e: string) => void
}) {
  const [form, setForm] = useState({
    name: record?.name || '',
    value: record?.value || '',
    recordTypeId: record?.recordTypeId || recordTypes[0]?.id || 1,
    ttl: record?.ttl || 3600,
    comment: record?.comment || '',
  })

  const selectedTypeName = recordTypes.find((t) => t.id === form.recordTypeId)?.name || 'A'

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      if (record) {
        await dnsRecordsApi.update(record.id, { ...record, ...form, dnsDomainId: domainId })
      } else {
        await dnsRecordsApi.create({ ...form, dnsDomainId: domainId })
      }
      onSaved()
    } catch (err: any) {
      onError(err.response?.data?.error || 'Failed to save record')
    }
  }

  return (
    <Overlay onClose={onClose}>
      <form onSubmit={handleSubmit} className="p-6">
        <h3 className="text-lg font-semibold mb-4">{record ? 'Edit Record' : 'New Record'}</h3>
        <div className="space-y-3">
          <Field label="Record Type">
            <select
              value={form.recordTypeId}
              onChange={(e) => setForm({ ...form, recordTypeId: Number(e.target.value) })}
              className="input"
            >
              {recordTypes.map((t) => (
                <option key={t.id} value={t.id}>{t.name} — {t.details}</option>
              ))}
            </select>
          </Field>
          <Field label="Name" required>
            <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })}
              className="input font-mono" placeholder="@ or subdomain" required />
            <div className="text-xs text-gray-400 mt-0.5">Use @ for zone apex, * for wildcard</div>
          </Field>
          <Field label="Value" required>
            <input value={form.value} onChange={(e) => setForm({ ...form, value: e.target.value })}
              className="input font-mono" placeholder={RECORD_HINTS[selectedTypeName] || ''} required />
            <div className="text-xs text-gray-400 mt-0.5">
              {selectedTypeName === 'MX' && 'Format: priority hostname (e.g. 10 mail.example.com)'}
              {selectedTypeName === 'SRV' && 'Format: priority weight port target'}
              {selectedTypeName === 'SOA' && 'Format: mname rname serial refresh retry expire minimum'}
            </div>
          </Field>
          <div className="grid grid-cols-2 gap-3">
            <Field label="TTL">
              <input type="number" value={form.ttl} onChange={(e) => setForm({ ...form, ttl: Number(e.target.value) })}
                className="input" min={0} />
            </Field>
            <Field label="Comment">
              <input value={form.comment} onChange={(e) => setForm({ ...form, comment: e.target.value })}
                className="input" placeholder="Optional note" />
            </Field>
          </div>
        </div>
        <div className="flex justify-end gap-2 mt-6">
          <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
          <button type="submit" className="btn-primary">{record ? 'Save' : 'Create'}</button>
        </div>
      </form>
    </Overlay>
  )
}

// ── DDNS Zone Modal ─────────────────────────────────────────────

function DdnsZoneModal({ zone, domains, keys, onClose, onSaved, onError }: {
  zone: any | null
  domains: any[]
  keys: any[]
  onClose: () => void
  onSaved: () => void
  onError: (e: string) => void
}) {
  const [form, setForm] = useState({
    isReverseZone: zone?.isReverseZone || false,
    forwardDomainId: zone?.forwardDomainId || null,
    reverseOctetA: zone?.reverseOctetA || '',
    reverseOctetB: zone?.reverseOctetB || '',
    reverseOctetC: zone?.reverseOctetC || '',
    updatesEnabled: zone?.updatesEnabled ?? true,
    keyId: zone?.keyId || null,
    ttl: zone?.ttl || 3600,
    domainType: zone?.domainType || '',
    exportEnabled: zone?.exportEnabled ?? true,
  })

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      const payload = {
        ...(zone || {}),
        ...form,
        forwardDomainId: form.forwardDomainId || null,
        keyId: form.keyId || null,
      }
      if (zone) {
        await ddnsZonesApi.update(zone.id, payload)
      } else {
        await ddnsZonesApi.create(payload)
      }
      onSaved()
    } catch (err: any) {
      onError(err.response?.data?.error || 'Failed to save DDNS zone')
    }
  }

  return (
    <Overlay onClose={onClose}>
      <form onSubmit={handleSubmit} className="p-6">
        <h3 className="text-lg font-semibold mb-4">{zone ? 'Edit DDNS Zone' : 'New DDNS Zone'}</h3>
        <div className="space-y-3">
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={form.isReverseZone}
              onChange={(e) => setForm({ ...form, isReverseZone: e.target.checked })} />
            Reverse zone
          </label>

          {!form.isReverseZone && (
            <Field label="Forward Domain">
              <select value={form.forwardDomainId || ''} onChange={(e) => setForm({ ...form, forwardDomainId: Number(e.target.value) || null })} className="input">
                <option value="">-- Select --</option>
                {domains.map((d) => <option key={d.id} value={d.id}>{d.domain}</option>)}
              </select>
            </Field>
          )}

          {form.isReverseZone && (
            <div className="grid grid-cols-3 gap-2">
              <Field label="Octet A">
                <input value={form.reverseOctetA} onChange={(e) => setForm({ ...form, reverseOctetA: e.target.value })} className="input" placeholder="192" />
              </Field>
              <Field label="Octet B">
                <input value={form.reverseOctetB} onChange={(e) => setForm({ ...form, reverseOctetB: e.target.value })} className="input" placeholder="168" />
              </Field>
              <Field label="Octet C">
                <input value={form.reverseOctetC} onChange={(e) => setForm({ ...form, reverseOctetC: e.target.value })} className="input" placeholder="1" />
              </Field>
            </div>
          )}

          <Field label="DDNS Key">
            <select value={form.keyId || ''} onChange={(e) => setForm({ ...form, keyId: Number(e.target.value) || null })} className="input">
              <option value="">-- None --</option>
              {keys.map((k) => <option key={k.id} value={k.id}>{k.name} ({k.algorithm})</option>)}
            </select>
          </Field>

          <div className="grid grid-cols-2 gap-3">
            <Field label="TTL">
              <input type="number" value={form.ttl} onChange={(e) => setForm({ ...form, ttl: Number(e.target.value) })} className="input" />
            </Field>
            <Field label="Domain Type">
              <input value={form.domainType} onChange={(e) => setForm({ ...form, domainType: e.target.value })} className="input" placeholder="e.g. primary" />
            </Field>
          </div>

          <div className="flex gap-4">
            <label className="flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.updatesEnabled}
                onChange={(e) => setForm({ ...form, updatesEnabled: e.target.checked })} />
              Updates enabled
            </label>
            <label className="flex items-center gap-2 text-sm">
              <input type="checkbox" checked={form.exportEnabled}
                onChange={(e) => setForm({ ...form, exportEnabled: e.target.checked })} />
              Export enabled
            </label>
          </div>
        </div>
        <div className="flex justify-end gap-2 mt-6">
          <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
          <button type="submit" className="btn-primary">{zone ? 'Save' : 'Create'}</button>
        </div>
      </form>
    </Overlay>
  )
}

// ── DDNS Key Modal ──────────────────────────────────────────────

function DdnsKeyModal({ keyData, onClose, onSaved, onError }: {
  keyData: any | null
  onClose: () => void
  onSaved: () => void
  onError: (e: string) => void
}) {
  const [form, setForm] = useState({
    name: keyData?.name || '',
    algorithm: keyData?.algorithm || 'HMAC-MD5',
    secret: keyData?.secret || '',
  })

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      if (keyData) {
        await ddnsKeysApi.update(keyData.id, { ...keyData, ...form })
      } else {
        await ddnsKeysApi.create(form)
      }
      onSaved()
    } catch (err: any) {
      onError(err.response?.data?.error || 'Failed to save key')
    }
  }

  return (
    <Overlay onClose={onClose}>
      <form onSubmit={handleSubmit} className="p-6">
        <h3 className="text-lg font-semibold mb-4">{keyData ? 'Edit DDNS Key' : 'New DDNS Key'}</h3>
        <div className="space-y-3">
          <Field label="Name" required>
            <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })}
              className="input" placeholder="Key name" required />
          </Field>
          <Field label="Algorithm">
            <select value={form.algorithm} onChange={(e) => setForm({ ...form, algorithm: e.target.value })} className="input">
              <option>HMAC-MD5</option>
              <option>HMAC-SHA1</option>
              <option>HMAC-SHA256</option>
              <option>HMAC-SHA512</option>
            </select>
          </Field>
          <Field label="Secret" required>
            <input value={form.secret} onChange={(e) => setForm({ ...form, secret: e.target.value })}
              className="input font-mono" placeholder="Base64-encoded secret" required />
          </Field>
        </div>
        <div className="flex justify-end gap-2 mt-6">
          <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
          <button type="submit" className="btn-primary">{keyData ? 'Save' : 'Create'}</button>
        </div>
      </form>
    </Overlay>
  )
}

// ════════════════════════════════════════════════════════════════════
// Shared Components
// ════════════════════════════════════════════════════════════════════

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

const TYPE_COLORS: Record<string, string> = {
  A: 'bg-blue-100 text-blue-800',
  AAAA: 'bg-indigo-100 text-indigo-800',
  CNAME: 'bg-green-100 text-green-800',
  PTR: 'bg-orange-100 text-orange-800',
  MX: 'bg-purple-100 text-purple-800',
  TXT: 'bg-yellow-100 text-yellow-800',
  NS: 'bg-teal-100 text-teal-800',
  SOA: 'bg-red-100 text-red-800',
  SRV: 'bg-pink-100 text-pink-800',
}

function TypeBadge({ name }: { name?: string }) {
  if (!name) return null
  const colors = TYPE_COLORS[name] || 'bg-gray-100 text-gray-800'
  return <span className={`text-xs px-1.5 py-0.5 rounded font-medium ${colors}`}>{name}</span>
}
