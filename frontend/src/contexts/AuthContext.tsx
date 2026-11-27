import React, { createContext, useContext, useEffect, useState } from 'react';
import { api, REFRESH_STORAGE_KEY, TOKEN_STORAGE_KEY, USER_STORAGE_KEY } from '../lib/api';
import type { AuthResponse, UserSummary } from '../types';

interface AuthContextValue {
  user: UserSummary | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (email: string, password: string) => Promise<UserSummary>;
  register: (fullName: string, email: string, password: string, confirmPassword: string) => Promise<UserSummary>;
  logout: () => Promise<void>;
  refreshProfile: () => Promise<void>;
  setUserDirect: (user: UserSummary) => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<UserSummary | null>(() => {
    try {
      const saved = localStorage.getItem(USER_STORAGE_KEY);
      return saved ? JSON.parse(saved) : null;
    } catch {
      return null;
    }
  });
  const [isLoading, setIsLoading] = useState(true);

  const persistAuth = (data: AuthResponse) => {
    localStorage.setItem(TOKEN_STORAGE_KEY, data.accessToken);
    localStorage.setItem(REFRESH_STORAGE_KEY, data.refreshToken);
    localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(data.user));
    setUser(data.user);
  };

  const refreshProfile = async () => {
    const token = localStorage.getItem(TOKEN_STORAGE_KEY);
    if (!token) {
      setUser(null);
      setIsLoading(false);
      return;
    }
    try {
      const res = await api.get<UserSummary>('/auth/me');
      setUser(res.data);
      localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(res.data));
    } catch {
      localStorage.removeItem(TOKEN_STORAGE_KEY);
      localStorage.removeItem(REFRESH_STORAGE_KEY);
      localStorage.removeItem(USER_STORAGE_KEY);
      setUser(null);
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    void refreshProfile();
  }, []);

  const login = async (email: string, password: string) => {
    const res = await api.post<AuthResponse>('/auth/login', { email, password });
    persistAuth(res.data);
    return res.data.user;
  };

  const register = async (fullName: string, email: string, password: string, confirmPassword: string) => {
    const res = await api.post<AuthResponse>('/auth/register', {
      fullName,
      email,
      password,
      confirmPassword,
    });
    persistAuth(res.data);
    return res.data.user;
  };

  const logout = async () => {
    const refreshToken = localStorage.getItem(REFRESH_STORAGE_KEY);
    try {
      if (localStorage.getItem(TOKEN_STORAGE_KEY)) {
        await api.post('/auth/logout', { refreshToken });
      }
    } catch {
      // ignore logout error
    } finally {
      localStorage.removeItem(TOKEN_STORAGE_KEY);
      localStorage.removeItem(REFRESH_STORAGE_KEY);
      localStorage.removeItem(USER_STORAGE_KEY);
      setUser(null);
    }
  };

  const setUserDirect = (u: UserSummary) => {
    setUser(u);
    localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(u));
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: !!user,
        isLoading,
        login,
        register,
        logout,
        refreshProfile,
        setUserDirect,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
