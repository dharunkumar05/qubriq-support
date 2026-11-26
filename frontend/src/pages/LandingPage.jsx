import React, { useState } from 'react';

export default function LandingPage({ onAuthSuccess }) {
  const [role, setRole] = useState('Dispatcher');

  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', padding: '2rem' }}>
      <div className="card" style={{ maxWidth: '460px', width: '100%' }}>
        <div className="brand" style={{ borderBottom: 'none', paddingBottom: '0.5rem' }}>
          <div className="brand-mark">Q</div>
          <div>
            <h1 style={{ fontSize: '1.35rem', fontWeight: 700 }}>Qubriq</h1>
            <p style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>
              AI-Powered Unified Logistics Platform
            </p>
          </div>
        </div>
        <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem', marginBottom: '1rem' }}>
          Sign-in card initializes in Phase 1. Selected role: <strong>{role}</strong>
        </p>
        <select className="select" value={role} onChange={(e) => setRole(e.target.value)}>
          <option value="Admin">Admin</option>
          <option value="Dispatcher">Operations / Dispatcher</option>
          <option value="BookingCustomer">Booking Customer</option>
          <option value="ShipmentRecipient">Shipment Recipient</option>
        </select>
      </div>
    </div>
  );
}
