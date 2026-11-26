import React from 'react';

export default function ModulePage({ title, description }) {
  return (
    <div className="card">
      <h1 style={{ fontSize: '1.5rem', marginBottom: '0.5rem' }}>{title}</h1>
      <p style={{ color: 'var(--text-muted)' }}>
        {description || 'This module is ready for configuration.'}
      </p>
    </div>
  );
}
