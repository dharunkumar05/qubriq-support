import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

export default function DashboardPage({ user }) {
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    apiClient.get('/api/analytics/dashboard')
      .then(setStats)
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <div className="card empty-state">Loading dashboard analytics...</div>;
  if (error) return <div className="error-banner">{error}</div>;
  if (!stats) return <div className="card empty-state">No analytics available.</div>;

  const isOps = user?.role === 'Admin' || user?.role === 'Dispatcher';

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="card">
        <h1 style={{ fontSize: '1.5rem' }}>Welcome, {user?.fullName}</h1>
        <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
          Role: <strong>{stats.role}</strong> · Live operational overview from MySQL.
        </p>
      </div>

      <div className="grid-4">
        <div className="card">
          <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Total Shipments</div>
          <div style={{ fontSize: '1.75rem', fontWeight: 700 }}>{stats.totalShipments}</div>
        </div>
        <div className="card">
          <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Active Shipments</div>
          <div style={{ fontSize: '1.75rem', fontWeight: 700 }}>{stats.activeShipments}</div>
        </div>
        <div className="card">
          <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Delivered</div>
          <div style={{ fontSize: '1.75rem', fontWeight: 700 }}>{stats.deliveredShipments}</div>
        </div>
        <div className="card">
          <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>On-Time Rate</div>
          <div style={{ fontSize: '1.75rem', fontWeight: 700 }}>{stats.onTimeRatePct}%</div>
        </div>
      </div>

      {isOps && (
        <div className="grid-4">
          <div className="card">
            <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Fleet Vehicles</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700 }}>{stats.availableVehicles} / {stats.totalVehicles} available</div>
          </div>
          <div className="card">
            <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Avg Load Utilization</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700 }}>{stats.avgWeightUtilizationPct}%</div>
          </div>
          <div className="card">
            <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Open Compliance Alerts</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700 }}>{stats.openComplianceAlerts}</div>
          </div>
          <div className="card">
            <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Disruptions / ML Models</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700 }}>{stats.disruptionCount} / {stats.mlModelCount}</div>
          </div>
        </div>
      )}
    </div>
  );
}
