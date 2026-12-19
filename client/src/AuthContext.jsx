import { createContext, useContext, useEffect, useState } from 'react';
import { api, logOut, restoreSession, setSessionLostHandler, signInWithTokens } from './api.js';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [authenticated, setAuthenticated] = useState(false);
  const [ready, setReady] = useState(false);

  useEffect(() => {
    setSessionLostHandler(() => setAuthenticated(false));
    let active = true;

    restoreSession().then(
      (restored) => {
        if (active) {
          setAuthenticated(restored);
          setReady(true);
        }
      },
      () => {
        if (active) {
          setReady(true);
        }
      },
    );

    return () => {
      active = false;
      setSessionLostHandler(() => {});
    };
  }, []);

  async function login(email, password) {
    const tokens = await api.post('/api/auth/login', { email, password }, { authenticated: false });
    await signInWithTokens(tokens);
    setAuthenticated(true);
  }

  async function register(email, password) {
    const tokens = await api.post('/api/auth/register', { email, password }, { authenticated: false });
    await signInWithTokens(tokens);
    setAuthenticated(true);
  }

  async function logout() {
    await logOut();
    setAuthenticated(false);
  }

  return (
    <AuthContext.Provider value={{ authenticated, ready, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error('useAuth must be used inside AuthProvider.');
  }

  return context;
}
