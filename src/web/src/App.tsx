import { Routes, Route, Navigate } from 'react-router-dom'
import { useAuth } from './hooks/useAuth'
import Layout from './components/Layout'
import LoginPage from './pages/LoginPage'
import IpamPage from './pages/IpamPage'
import DnsPage from './pages/DnsPage'
import DhcpPage from './pages/DhcpPage'
import DevicesPage from './pages/DevicesPage'
import AdminPage from './pages/AdminPage'
import VlanPage from './pages/VlanPage'
import ImportPage from './pages/ImportPage'
import SchedulingPage from './pages/SchedulingPage'
import AclPage from './pages/AclPage'
import ExportsPage from './pages/ExportsPage'
import SettingsPage from './pages/SettingsPage'

export default function App() {
  const { user, loading, login, register, logout } = useAuth()

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <p className="text-gray-500">Loading...</p>
      </div>
    )
  }

  if (!user) {
    return <LoginPage onLogin={login} onRegister={register} />
  }

  return (
    <Routes>
      <Route element={<Layout username={user.username} displayName={user.displayName} onLogout={logout} />}>
        <Route path="/ipam" element={<IpamPage />} />
        <Route path="/dns" element={<DnsPage />} />
        <Route path="/dhcp" element={<DhcpPage />} />
        <Route path="/devices" element={<DevicesPage />} />
        <Route path="/vlans" element={<VlanPage />} />
        <Route path="/acl" element={<AclPage />} />
        <Route path="/import" element={<ImportPage />} />
        <Route path="/exports" element={<ExportsPage />} />
        <Route path="/scheduling" element={<SchedulingPage />} />
        <Route path="/settings" element={<SettingsPage />} />
        <Route path="/admin" element={<AdminPage />} />
        <Route path="*" element={<Navigate to="/ipam" replace />} />
      </Route>
    </Routes>
  )
}
