import { useState, useEffect, useCallback } from 'react'
import { exportApi, dhcpServersApi, dhcpExportsApi } from '../services/api'

function downloadBlob(blob: Blob, filename: string) {
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = filename
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  URL.revokeObjectURL(url)
}

export default function ExportsPage() {
  const [dnsCustomers, setDnsCustomers] = useState<any[]>([])
  const [dhcpServers, setDhcpServers] = useState<any[]>([])
  const [loading, setLoading] = useState<string | null>(null)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  const load = useCallback(async () => {
    // Load independently so one failure doesn't block the other
    exportApi.dnsCustomers()
      .then(r => setDnsCustomers(r.data || []))
      .catch(() => {})
    dhcpServersApi.getAll()
      .then(r => {
        const d = r.data
        setDhcpServers(Array.isArray(d) ? d : d.items || d.data || [])
      })
      .catch(() => {})
  }, [])

  useEffect(() => { load() }, [load])

  const doDownload = async (label: string, fn: () => Promise<any>, filename: string) => {
    setLoading(label)
    setError('')
    setSuccess('')
    try {
      const { data } = await fn()
      downloadBlob(data, filename)
      setSuccess(`Downloaded: ${filename}`)
    } catch (err: any) {
      // When responseType is 'blob', error body is also a Blob - read it as text
      let msg = `Failed to download ${filename}`
      try {
        const blob = err.response?.data
        if (blob instanceof Blob) {
          const text = await blob.text()
          try { msg = JSON.parse(text).error || JSON.parse(text).title || text } catch { msg = text }
        } else if (typeof blob === 'string') {
          msg = blob
        }
      } catch { /* keep default */ }
      setError(`${msg} (HTTP ${err.response?.status || '?'})`)
    } finally {
      setLoading(null)
    }
  }

  return (
    <div className="p-4 max-w-5xl mx-auto">
      <h2 className="text-xl font-semibold mb-4">Exports</h2>

      {error && <div className="mb-3 text-red-600 text-sm bg-red-50 p-2 rounded">{error}</div>}
      {success && <div className="mb-3 text-green-600 text-sm bg-green-50 p-2 rounded">{success}</div>}

      {/* DNS Exports */}
      <Section title="DNS Exports">
        <div className="space-y-2">
          <div className="flex items-center gap-2 flex-wrap">
            <DownloadBtn
              label="DNS ALL Customers (CSV)"
              loading={loading === 'dns-all'}
              onClick={() => doDownload('dns-all', exportApi.dnsCsvAll, 'DNS_ALL_Customer.csv')}
            />
            <DownloadBtn
              label="DNS NAT (CSV)"
              loading={loading === 'dns-nat'}
              onClick={() => doDownload('dns-nat', exportApi.dnsNat, 'DNS_NAT_NEW.csv')}
            />
            <DownloadBtn
              label="DNS IPv6 ALL (CSV)"
              loading={loading === 'dns-ipv6-all'}
              onClick={() => doDownload('dns-ipv6-all', exportApi.dnsIpv6All, 'DNSIPV6_ALL.csv')}
            />
          </div>

          {dnsCustomers.length > 0 && (
            <div className="mt-3">
              <h4 className="text-xs font-medium text-gray-500 mb-2">Per Customer</h4>
              <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-1">
                {dnsCustomers.map((c: any) => (
                  <div key={c.id} className="flex items-center gap-1">
                    <button
                      disabled={loading !== null}
                      onClick={() => doDownload(`dns-${c.id}`, () => exportApi.dnsCsvCustomer(c.id), `DNS_${c.name}.csv`)}
                      className="text-xs text-blue-600 hover:underline disabled:opacity-50"
                    >
                      {c.name}
                    </button>
                    <button
                      disabled={loading !== null}
                      onClick={() => doDownload(`ipv6-${c.id}`, () => exportApi.dnsIpv6Customer(c.id), `DNSIPV6_${c.name}.csv`)}
                      className="text-xs text-purple-600 hover:underline disabled:opacity-50"
                      title="IPv6"
                    >
                      (v6)
                    </button>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      </Section>

      {/* RADIUS Exports */}
      <Section title="RADIUS Exports">
        <div className="flex items-center gap-2">
          <DownloadBtn
            label="RADIUS FQDN"
            loading={loading === 'radius-fqdn'}
            onClick={() => doDownload('radius-fqdn', exportApi.radiusFqdn, 'RadiusExport_FQDN.txt')}
          />
          <DownloadBtn
            label="RADIUS MAC"
            loading={loading === 'radius-mac'}
            onClick={() => doDownload('radius-mac', exportApi.radiusMac, 'RadiusExport_MAC.txt')}
          />
        </div>
      </Section>

      {/* DHCP Exports */}
      <Section title="DHCP Exports">
        {dhcpServers.length === 0 ? (
          <p className="text-sm text-gray-400">No DHCP servers found</p>
        ) : (
          <table className="w-full text-sm border">
            <thead className="bg-gray-50">
              <tr>
                <th className="text-left p-2">Server</th>
                <th className="p-2 w-64">Downloads</th>
              </tr>
            </thead>
            <tbody>
              {dhcpServers.map((s: any) => (
                <tr key={s.id} className="border-t hover:bg-gray-50">
                  <td className="p-2 font-medium font-mono text-sm">{s.name || s.hostname || `Server #${s.id}`}</td>
                  <td className="p-2 text-xs space-x-2">
                    <button
                      disabled={loading !== null}
                      onClick={() => doDownload(`dhcp-conf-${s.id}`, () => exportApi.dhcpConfig(s.id), `dhcpd.${s.name || s.id}.conf`)}
                      className="text-blue-600 hover:underline disabled:opacity-50"
                    >
                      .conf
                    </button>
                    <button
                      disabled={loading !== null}
                      onClick={() => doDownload(`dhcp-gz-${s.id}`, () => exportApi.dhcpConfigGz(s.id), `dhcpd.${s.name || s.id}.conf.gz`)}
                      className="text-blue-600 hover:underline disabled:opacity-50"
                    >
                      .conf.gz
                    </button>
                    <button
                      disabled={loading !== null}
                      onClick={() => doDownload(`dhcp-nwl-${s.id}`, () => exportApi.dhcpNwl(s.id), `${s.name || s.id}.nwl`)}
                      className="text-green-600 hover:underline disabled:opacity-50"
                    >
                      .nwl
                    </button>
                    <button
                      disabled={loading !== null}
                      onClick={() => doDownload(`dhcp-flag-${s.id}`, () => exportApi.dhcpFlag(s.id), `dhcpd.${s.name || s.id}.conf.flag`)}
                      className="text-gray-600 hover:underline disabled:opacity-50"
                    >
                      .flag
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Section>
    </div>
  )
}

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="mb-6">
      <h3 className="text-sm font-semibold text-gray-700 border-b pb-1 mb-3">{title}</h3>
      {children}
    </div>
  )
}

function DownloadBtn({ label, loading, onClick }: { label: string; loading: boolean; onClick: () => void }) {
  return (
    <button
      disabled={loading}
      onClick={onClick}
      className="px-3 py-1.5 bg-blue-600 text-white rounded text-sm hover:bg-blue-700 disabled:opacity-50 disabled:cursor-wait"
    >
      {loading ? 'Downloading...' : label}
    </button>
  )
}
