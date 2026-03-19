import { useState, useEffect, useCallback } from 'react'
import { authApi } from '../services/api'

interface User {
  username: string
  displayName?: string
  token: string
}

export function useAuth() {
  const [user, setUser] = useState<User | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const token = localStorage.getItem('token')
    const username = localStorage.getItem('username')
    const displayName = localStorage.getItem('displayName')
    if (token && username) {
      setUser({ token, username, displayName: displayName || undefined })
    }
    setLoading(false)
  }, [])

  const login = useCallback(async (username: string, password: string) => {
    const res = await authApi.login(username, password)
    const { token, displayName } = res.data
    localStorage.setItem('token', token)
    localStorage.setItem('username', username)
    if (displayName) localStorage.setItem('displayName', displayName)
    setUser({ token, username, displayName })
  }, [])

  const register = useCallback(async (username: string, password: string, displayName?: string, email?: string) => {
    const res = await authApi.register({ username, password, displayName, email })
    const { token } = res.data
    localStorage.setItem('token', token)
    localStorage.setItem('username', username)
    if (displayName) localStorage.setItem('displayName', displayName)
    setUser({ token, username, displayName })
  }, [])

  const logout = useCallback(() => {
    localStorage.removeItem('token')
    localStorage.removeItem('username')
    localStorage.removeItem('displayName')
    setUser(null)
  }, [])

  return { user, loading, login, register, logout }
}
