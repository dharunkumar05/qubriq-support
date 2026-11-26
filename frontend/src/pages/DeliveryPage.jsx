import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

export default function DeliveryPage({ user }) {
  const [notifications, setNotifications] = useState([]);
  const [shipments, setShipments] = useState([]);
  const [selectedShipmentId, setSelectedShipmentId] = useState('');
  const [method, setMethod] = useState('OTP');
  const [referenceValue, setReferenceValue] = useState('');
  const [notes, setNotes] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [successMsg, setSuccessMsg] = useState('');

  const loadAll = async () => {
    setLoading(true);
    setError('');
    try {
      const [n, s] = await Promise.all([
        apiClient.get('/api/notifications'),
        apiClient.get('/api/shipments'),
      ]);
      setNotifications(n);
      const pending = s.filter((item) => item.status !== 'Delivered' && item.status !== 'Cancelled');
      setShipments(pending);
      if (pending.length > 0) setSelectedShipmentId(pending[0].id);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadAll();
  }, []);

  const markRead = async (id) => {
    try {
      const updated = await apiClient.put(`/api/notifications/${id}/read`);
      setNotifications((prev) => prev.map((n) => (n.id === id ? updated : n)));
    } catch (err) {
      setError(err.message);
    }
  };

  const confirmDelivery = async (e) => {
    e.preventDefault();
    if (!selectedShipmentId) return;
    setError('');
    setSuccessMsg('');
    try {
      await apiClient.post(`/api/shipments/${selectedShipmentId}/confirm-delivery`, {
        method,
        referenceValue,
        notes,
      });
      setReferenceValue('');
      setNotes('');
      setSuccessMsg('Delivery confirmed and shipment closed.');
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  };

  const canConfirm = ['Admin', 'Dispatcher', 'ShipmentRecipient'].includes(user?.role);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      {error && <div className="error-banner">{error}</div>}
      {successMsg && <div className="card" style={{ borderColor: 'var(--success)', color: '#6ee7b7' }}>{successMsg}</div>}

      {canConfirm && (
        <div className="card">
          <h1 style={{ fontSize: '1.4rem', marginBottom: '0.25rem' }}>Delivery Confirmation</h1>
          <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem', marginBottom: '1rem' }}>
            Confirm receipt via OTP, signature reference, or photo reference to close the shipment.
          </p>
          {shipments.length === 0 ? (
            <div className="empty-state">No active shipments awaiting delivery confirmation.</div>
          ) : (
            <form onSubmit={confirmDelivery} className="grid-4" style={{ alignItems: 'end' }}>
              <div>
                <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Shipment</label>
                <select className="select" value={selectedShipmentId} onChange={(e) => setSelectedShipmentId(e.target.value)}>
                  {shipments.map((s) => (
                    <option key={s.id} value={s.id}>{s.trackingCode} ({s.status})</option>
                  ))}
                </select>
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Method</label>
                <select className="select" value={method} onChange={(e) => setMethod(e.target.value)}>
                  <option value="OTP">OTP</option>
                  <option value="Signature">Signature</option>
                  <option value="PhotoRef">Photo Reference</option>
                </select>
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Reference / Code</label>
                <input className="input" value={referenceValue} onChange={(e) => setReferenceValue(e.target.value)} placeholder="e.g. 482910" required />
              </div>
              <button type="submit" className="btn btn-primary">Confirm Delivery</button>
            </form>
          )}
        </div>
      )}

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
          <h2 style={{ fontSize: '1.15rem' }}>Notifications</h2>
          <button className="btn btn-secondary" onClick={loadAll}>Refresh</button>
        </div>
        {loading ? (
          <div className="empty-state">Loading notifications...</div>
        ) : notifications.length === 0 ? (
          <div className="empty-state">No notifications yet.</div>
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
            {notifications.map((n) => (
              <div key={n.id} style={{ padding: '0.75rem', background: 'var(--bg)', borderRadius: '6px', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <div>
                  <strong>{n.title}</strong>
                  <div style={{ fontSize: '0.85rem', color: 'var(--text-muted)' }}>{n.message}</div>
                </div>
                {!n.isRead && (
                  <button className="btn btn-secondary" style={{ padding: '0.3rem 0.6rem', fontSize: '0.78rem' }} onClick={() => markRead(n.id)}>
                    Mark Read
                  </button>
                )}
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
