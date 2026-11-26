import React, { useEffect, useState } from 'react';
import { apiClient, setTokens } from '../services/apiClient';

const ROLES = [
  { value: 'Dispatcher', label: 'Operations / Dispatcher' },
  { value: 'BookingCustomer', label: 'Booking Customer' },
  { value: 'ShipmentRecipient', label: 'Shipment Recipient' },
];

export default function LandingPage({ onAuthSuccess }) {
  const [mode, setMode] = useState('login'); // 'login' | 'register'
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState('BookingCustomer');
  const [oauthInfo, setOauthInfo] = useState({ googleEnabled: false, googleClientId: null });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    apiClient.get('/api/auth/oauth/providers')
      .then((res) => setOauthInfo(res))
      .catch(() => {});
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      const endpoint = mode === 'login' ? '/api/auth/login' : '/api/auth/register';
      const payload =
        mode === 'login'
          ? { email, password }
          : { fullName, email, password, role };
      const res = await apiClient.post(endpoint, payload);
      setTokens(res.accessToken, res.refreshToken);
      onAuthSuccess(res.user);
    } catch (err) {
      const details = err.errors
        ? Object.values(err.errors).flat().join(' ')
        : '';
      setError(`${err.message}${details ? ` (${details})` : ''}`);
    } finally {
      setLoading(false);
    }
  };

  const handleGoogleOAuth = () => {
    if (!oauthInfo.googleEnabled || !oauthInfo.googleClientId) {
      setError('Google OAuth is not configured on this server (missing OAUTH_GOOGLE_CLIENT_ID).');
      return;
    }
    const redirectUri = encodeURIComponent(window.location.origin + '/oauth/callback');
    const clientId = encodeURIComponent(oauthInfo.googleClientId);
    const scope = encodeURIComponent('openid email profile');
    const nonce = crypto.randomUUID ? crypto.randomUUID() : String(Date.now());
    window.location.href = `https://accounts.google.com/o/oauth2/v2/auth?client_id=${clientId}&redirect_uri=${redirectUri}&response_type=id_token&scope=${scope}&nonce=${nonce}`;
  };

  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: '2rem' }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(320px, 1fr))', gap: '2rem', maxWidth: '960px', width: '100%', alignItems: 'center' }}>
        <div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', marginBottom: '1rem' }}>
            <div className="brand-mark">Q</div>
            <span style={{ fontSize: '1.5rem', fontWeight: 700 }}>Qubriq</span>
          </div>
          <h1 style={{ fontSize: '2.1rem', lineHeight: 1.2, marginBottom: '1rem' }}>
            AI-Powered Unified Logistics Platform
          </h1>
          <p style={{ color: 'var(--text-muted)', marginBottom: '1.25rem' }}>
            End-to-end transportation orchestration: shipment booking, capacity planning,
            3D cargo load optimization, route sequencing, E-Way Bill compliance, live GPS tracking,
            ML.NET predictive risk, and graph-based disruption recovery.
          </p>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem' }}>
            <span className="badge badge-info">3D Bin-Packing</span>
            <span className="badge badge-success">E-Way Bill Monitor</span>
            <span className="badge badge-warning">ML.NET Predictions</span>
            <span className="badge">Graph Recovery</span>
          </div>
        </div>

        <div className="card">
          <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '1.25rem' }}>
            <button
              type="button"
              className={`btn ${mode === 'login' ? 'btn-primary' : 'btn-secondary'}`}
              style={{ flex: 1 }}
              onClick={() => { setMode('login'); setError(''); }}
            >
              Sign In
            </button>
            <button
              type="button"
              className={`btn ${mode === 'register' ? 'btn-primary' : 'btn-secondary'}`}
              style={{ flex: 1 }}
              onClick={() => { setMode('register'); setError(''); }}
            >
              Register
            </button>
          </div>

          {error && <div className="error-banner" role="alert">{error}</div>}

          <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
            {mode === 'register' && (
              <>
                <div>
                  <label htmlFor="fullName" style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>Full Name</label>
                  <input
                    id="fullName"
                    className="input"
                    value={fullName}
                    onChange={(e) => setFullName(e.target.value)}
                    placeholder="Alex Morgan"
                    required
                  />
                </div>
                <div>
                  <label htmlFor="role" style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>Role</label>
                  <select
                    id="role"
                    className="select"
                    value={role}
                    onChange={(e) => setRole(e.target.value)}
                  >
                    {ROLES.map((r) => (
                      <option key={r.value} value={r.value}>{r.label}</option>
                    ))}
                  </select>
                </div>
              </>
            )}

            <div>
              <label htmlFor="email" style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>Email</label>
              <input
                id="email"
                type="email"
                className="input"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="you@company.com"
                required
              />
            </div>

            <div>
              <label htmlFor="password" style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>Password</label>
              <input
                id="password"
                type="password"
                className="input"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="••••••••"
                required
              />
            </div>

            <button type="submit" className="btn btn-primary" disabled={loading}>
              {loading ? 'Please wait...' : mode === 'login' ? 'Sign In' : 'Create Account'}
            </button>
          </form>

          <div style={{ margin: '1rem 0', textAlign: 'center', fontSize: '0.8rem', color: 'var(--text-muted)' }}>
            OR
          </div>

          <button
            type="button"
            className="btn btn-secondary"
            style={{ width: '100%' }}
            onClick={handleGoogleOAuth}
          >
            Continue with Google OAuth {oauthInfo.googleEnabled ? '' : '(Unconfigured)'}
          </button>
        </div>
      </div>
    </div>
  );
}
