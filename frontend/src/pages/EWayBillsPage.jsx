import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

export default function EWayBillsPage({ user }) {
  const [bills, setBills] = useState([]);
  const [alerts, setAlerts] = useState([]);
  const [shipments, setShipments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [form, setForm] = useState({
    billNumber: '',
    shipmentId: '',
    validFromUtc: new Date().toISOString().slice(0, 16),
    validUntilUtc: new Date(Date.now() + 24 * 3600 * 1000).toISOString().slice(0, 16),
  });

  const loadAll = async () => {
    setLoading(true);
    setError('');
    try {
      const [b, a, s] = await Promise.all([
        apiClient.get('/api/ewaybills'),
        apiClient.get('/api/ewaybills/alerts'),
        apiClient.get('/api/shipments'),
      ]);
      setBills(b);
      setAlerts(a);
      setShipments(s);
      if (s.length > 0 && !form.shipmentId) {
        setForm((prev) => ({ ...prev, shipmentId: s[0].id }));
      }
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadAll();
  }, []);

  const handleCreate = async (e) => {
    e.preventDefault();
    setError('');
    try {
      await apiClient.post('/api/ewaybills', {
        billNumber: form.billNumber,
        shipmentId: form.shipmentId,
        validFromUtc: new Date(form.validFromUtc).toISOString(),
        validUntilUtc: new Date(form.validUntilUtc).toISOString(),
      });
      setForm({ ...form, billNumber: '' });
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleExtend = async (id) => {
    setError('');
    const newValid = new Date(Date.now() + 48 * 3600 * 1000).toISOString();
    try {
      await apiClient.post(`/api/ewaybills/${id}/extend`, {
        newValidUntilUtc: newValid,
        reason: 'Route transit extension requested by dispatcher',
      });
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      {error && <div className="error-banner">{error}</div>}

      <div className="card">
        <h1 style={{ fontSize: '1.4rem', marginBottom: '0.25rem' }}>E-Way Bill Compliance</h1>
        <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem', marginBottom: '1rem' }}>
          Register E-Way Bills, monitor validity against predicted delivery, and request extensions.
        </p>

        <form onSubmit={handleCreate} className="grid-4" style={{ alignItems: 'end' }}>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Bill Number</label>
            <input className="input" value={form.billNumber} onChange={(e) => setForm({ ...form, billNumber: e.target.value })} placeholder="EWB-2026-0001" required />
          </div>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Shipment</label>
            <select className="select" value={form.shipmentId} onChange={(e) => setForm({ ...form, shipmentId: e.target.value })} required>
              {shipments.length === 0 && <option value="">No shipments</option>}
              {shipments.map((s) => (
                <option key={s.id} value={s.id}>{s.trackingCode}</option>
              ))}
            </select>
          </div>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Valid Until (UTC)</label>
            <input type="datetime-local" className="input" value={form.validUntilUtc} onChange={(e) => setForm({ ...form, validUntilUtc: e.target.value })} required />
          </div>
          <button type="submit" className="btn btn-primary" disabled={!form.shipmentId}>Register E-Way Bill</button>
        </form>
      </div>

      <div className="card">
        <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Active E-Way Bills</h2>
        {loading ? (
          <div className="empty-state">Loading E-Way Bills...</div>
        ) : bills.length === 0 ? (
          <div className="empty-state">No E-Way Bills registered yet.</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Bill Number</th>
                  <th>Valid Until</th>
                  <th>Status</th>
                  <th>Extensions</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {bills.map((b) => (
                  <tr key={b.id}>
                    <td><strong>{b.billNumber}</strong></td>
                    <td>{new Date(b.validUntilUtc).toLocaleString()}</td>
                    <td>
                      <span className={`badge ${b.status === 'Valid' ? 'badge-success' : b.status === 'AtRisk' ? 'badge-warning' : 'badge-danger'}`}>
                        {b.status}
                      </span>
                    </td>
                    <td>{b.extensionCount}</td>
                    <td>
                      {(user?.role === 'Admin' || user?.role === 'Dispatcher') && (
                        <button className="btn btn-secondary" style={{ padding: '0.3rem 0.6rem', fontSize: '0.78rem' }} onClick={() => handleExtend(b.id)}>
                          Extend +48h
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <div className="card">
        <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Compliance Alerts ({alerts.length})</h2>
        {alerts.length === 0 ? (
          <div className="empty-state">No compliance alerts raised.</div>
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
            {alerts.map((a) => (
              <div key={a.id} style={{ padding: '0.65rem', background: 'var(--bg)', borderRadius: '6px', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <div>
                  <span className={`badge ${a.severity === 'Expired' ? 'badge-danger' : 'badge-warning'}`} style={{ marginRight: '0.5rem' }}>{a.severity}</span>
                  <span>{a.message}</span>
                </div>
                <span className={`badge ${a.isResolved ? 'badge-success' : 'badge-danger'}`}>
                  {a.isResolved ? 'Resolved' : 'Open'}
                </span>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
