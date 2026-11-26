import React, { useEffect, useState } from 'react';
import { BrowserRouter, NavLink } from 'react-router-dom';
import AppRoutes, { MODULE_DEFINITIONS } from './routes/AppRoutes';
import { apiClient, clearTokens, getAccessToken } from './services/apiClient';

export default function App() {
  const [user, setUser] = useState(null);
  const [initializing, setInitializing] = useState(Boolean(getAccessToken()));

  useEffect(() => {
    if (!getAccessToken()) return;
    apiClient.get('/api/auth/me')
      .then((u) => setUser(u))
      .catch(() => clearTokens())
      .finally(() => setInitializing(false));
  }, []);

  const visibleModules = user
    ? MODULE_DEFINITIONS.filter((m) => m.roles.includes(user.role))
    : [];

  const handleLogout = () => {
    clearTokens();
    setUser(null);
  };

  if (initializing) {
    return <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center' }}>Restoring session...</div>;
  }

  return (
    <BrowserRouter>
      {user ? (
        <div className="app-shell">
          <aside className="sidebar">
            <div className="brand">
              <div className="brand-mark">Q</div>
              <div>
                <div style={{ fontWeight: 700 }}>Qubriq</div>
                <div style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>
                  {user.fullName} · {user.role}
                </div>
              </div>
            </div>
            <nav className="nav-list">
              {visibleModules.map((mod) => (
                <NavLink
                  key={mod.key}
                  to={mod.path}
                  className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}
                >
                  {mod.title}
                </NavLink>
              ))}
            </nav>
            <button className="btn btn-secondary" onClick={handleLogout} style={{ marginTop: '1rem' }}>
              Sign Out
            </button>
          </aside>
          <main className="main-content">
            <AppRoutes user={user} onAuthSuccess={setUser} onLogout={handleLogout} />
          </main>
        </div>
      ) : (
        <AppRoutes user={null} onAuthSuccess={setUser} onLogout={handleLogout} />
      )}
    </BrowserRouter>
  );
}
