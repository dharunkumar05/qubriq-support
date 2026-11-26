import React, { useEffect, useState } from 'react';
import { apiClient, setTokens } from '../services/apiClient';

export default function OAuthCallbackPage({ onAuthSuccess }) {
  const [error, setError] = useState('');

  useEffect(() => {
    const hash = new URLSearchParams(window.location.hash.replace(/^#/, ''));
    const idToken = hash.get('id_token');
    if (!idToken) {
      setError('No id_token received from OAuth provider.');
      return;
    }

    apiClient.post('/api/auth/oauth/google', { idToken })
      .then((res) => {
        setTokens(res.accessToken, res.refreshToken);
        onAuthSuccess(res.user);
      })
      .catch((err) => setError(err.message));
  }, [onAuthSuccess]);

  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: '2rem' }}>
      <div className="card" style={{ maxWidth: '420px', width: '100%', textAlign: 'center' }}>
        {error ? (
          <div className="error-banner">{error}</div>
        ) : (
          <p>Completing OAuth sign-in...</p>
        )}
      </div>
    </div>
  );
}
