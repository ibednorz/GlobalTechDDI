import { useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { globalSearchApi } from '../services/api'

const navItems = [
  { to: '/ipam', label: 'IPAM', icon: '🌐' },
  { to: '/dns', label: 'DNS', icon: '📋' },
  { to: '/dhcp', label: 'DHCP', icon: '🔄' },
  { to: '/devices', label: 'Devices', icon: '🖥️' },
  { to: '/vlans', label: 'VLANs', icon: '🏷️' },
  { to: '/acl', label: 'ACL', icon: '🛡️' },
  { to: '/import', label: 'Import', icon: '📥' },
  { to: '/exports', label: 'Exports', icon: '📤' },
  { to: '/scheduling', label: 'Scheduling', icon: '⏱️' },
  { to: '/settings', label: 'Settings', icon: '🔧' },
  { to: '/admin', label: 'Admin', icon: '⚙️' },
]

interface LayoutProps {
  username: string
  displayName?: string
  onLogout: () => void
}

export default function Layout({ username, displayName, onLogout }: LayoutProps) {
  const [searchQuery, setSearchQuery] = useState('')
  const [searchResults, setSearchResults] = useState<any>(null)
  const [showResults, setShowResults] = useState(false)
  const navigate = useNavigate()

  const handleSearch = async () => {
    if (!searchQuery.trim() || searchQuery.length < 2) return
    try {
      const { data } = await globalSearchApi.search(searchQuery)
      setSearchResults(data)
      setShowResults(true)
    } catch {
      // ignore
    }
  }

  const closeSearch = () => {
    setShowResults(false)
    setSearchResults(null)
    setSearchQuery('')
  }

  const totalResults = searchResults
    ? (searchResults.devices?.length || 0) +
      (searchResults.ipAddresses?.length || 0) +
      (searchResults.macAddresses?.length || 0) +
      (searchResults.hostnames?.length || 0) +
      (searchResults.dnsRecords?.length || 0)
    : 0

  return (
    <div className="flex h-screen">
      {/* Sidebar */}
      <aside className="w-56 bg-gray-900 text-white flex flex-col">
        <div className="p-4 border-b border-gray-700">
          <h1 className="text-lg font-bold">GlobalTech DDI</h1>
          <p className="text-xs text-gray-400 mt-1">Network Management</p>
        </div>
        <nav className="flex-1 p-2">
          {navItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              className={({ isActive }) =>
                `flex items-center gap-2 px-3 py-2 rounded text-sm ${
                  isActive ? 'bg-blue-600 text-white' : 'text-gray-300 hover:bg-gray-800'
                }`
              }
            >
              <span>{item.icon}</span>
              {item.label}
            </NavLink>
          ))}
        </nav>
        <div className="p-3 border-t border-gray-700">
          <p className="text-xs text-gray-400 truncate">{displayName || username}</p>
          <button
            onClick={onLogout}
            className="text-xs text-red-400 hover:text-red-300 mt-1"
          >
            Logout
          </button>
        </div>
      </aside>

      {/* Main content */}
      <div className="flex-1 flex flex-col overflow-hidden">
        {/* Global Search Bar */}
        <div className="bg-white border-b px-4 py-2 flex items-center gap-2 relative">
          <input
            type="text"
            placeholder="Global search: IP, MAC, hostname, device..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            onKeyDown={(e) => e.key === 'Enter' && handleSearch()}
            className="px-3 py-1.5 border rounded-md w-96 text-sm"
          />
          <button
            onClick={handleSearch}
            className="px-3 py-1.5 bg-gray-800 text-white rounded-md text-sm hover:bg-gray-700"
          >
            Search
          </button>
          {showResults && (
            <button
              onClick={closeSearch}
              className="px-2 py-1.5 text-sm text-gray-500 hover:text-gray-700"
            >
              Clear
            </button>
          )}

          {/* Search Results Dropdown */}
          {showResults && searchResults && (
            <div className="absolute top-full left-4 mt-1 w-[700px] bg-white border rounded-lg shadow-xl z-50 max-h-[500px] overflow-auto">
              <div className="p-3 border-b bg-gray-50">
                <div className="text-sm font-medium">
                  Search results for "{searchQuery}" ({totalResults} found)
                </div>
              </div>

              {searchResults.devices?.length > 0 && (
                <SearchSection title="Devices" count={searchResults.devices.length}>
                  {searchResults.devices.map((d: any) => (
                    <div
                      key={`d-${d.id}`}
                      className="px-3 py-1.5 text-sm hover:bg-blue-50 cursor-pointer"
                      onClick={() => { navigate('/devices'); closeSearch() }}
                    >
                      <span className="font-mono font-medium">{d.label}</span>
                      <span className="text-gray-400 ml-2">{d.type?.name} | {d.node?.name}</span>
                    </div>
                  ))}
                </SearchSection>
              )}

              {searchResults.ipAddresses?.length > 0 && (
                <SearchSection title="IP Addresses" count={searchResults.ipAddresses.length}>
                  {searchResults.ipAddresses.map((ip: any) => (
                    <div
                      key={`ip-${ip.id}`}
                      className="px-3 py-1.5 text-sm hover:bg-blue-50 cursor-pointer"
                      onClick={() => { navigate('/ipam'); closeSearch() }}
                    >
                      <span className="font-mono font-medium">{ip.address}</span>
                      <span className={`ml-2 text-xs px-1 py-0.5 rounded ${ip.registered ? 'bg-green-100 text-green-700' : 'bg-gray-100 text-gray-600'}`}>
                        {ip.registered ? 'Registered' : 'Free'}
                      </span>
                    </div>
                  ))}
                </SearchSection>
              )}

              {searchResults.macAddresses?.length > 0 && (
                <SearchSection title="MAC Addresses" count={searchResults.macAddresses.length}>
                  {searchResults.macAddresses.map((m: any) => (
                    <div
                      key={`mac-${m.id}`}
                      className="px-3 py-1.5 text-sm hover:bg-blue-50 cursor-pointer font-mono"
                      onClick={() => { navigate('/devices'); closeSearch() }}
                    >
                      {m.address}
                    </div>
                  ))}
                </SearchSection>
              )}

              {searchResults.hostnames?.length > 0 && (
                <SearchSection title="Hostnames" count={searchResults.hostnames.length}>
                  {searchResults.hostnames.map((h: any) => (
                    <div
                      key={`h-${h.id}`}
                      className="px-3 py-1.5 text-sm hover:bg-blue-50 cursor-pointer"
                      onClick={() => { navigate('/dns'); closeSearch() }}
                    >
                      <span className="font-mono font-medium">{h.name}</span>
                      <span className="text-gray-400 ml-1">.{h.dnsDomain?.domain}</span>
                    </div>
                  ))}
                </SearchSection>
              )}

              {searchResults.dnsRecords?.length > 0 && (
                <SearchSection title="DNS Records" count={searchResults.dnsRecords.length}>
                  {searchResults.dnsRecords.map((r: any) => (
                    <div
                      key={`dns-${r.id}`}
                      className="px-3 py-1.5 text-sm hover:bg-blue-50 cursor-pointer"
                      onClick={() => { navigate('/dns'); closeSearch() }}
                    >
                      <span className="text-xs bg-blue-100 text-blue-700 px-1 rounded mr-1">{r.recordType?.name}</span>
                      <span className="font-mono">{r.name}</span>
                      <span className="text-gray-400 ml-1">{r.dnsDomain?.domain}</span>
                      <span className="text-gray-500 ml-2">→ {r.value}</span>
                    </div>
                  ))}
                </SearchSection>
              )}

              {totalResults === 0 && (
                <div className="p-4 text-center text-gray-400 text-sm">No results found</div>
              )}
            </div>
          )}
        </div>

        <main className="flex-1 overflow-auto">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

function SearchSection({ title, count, children }: { title: string; count: number; children: React.ReactNode }) {
  return (
    <div className="border-b last:border-b-0">
      <div className="px-3 py-1 bg-gray-50 text-xs font-medium text-gray-500">
        {title} ({count})
      </div>
      {children}
    </div>
  )
}
