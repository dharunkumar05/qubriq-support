import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

const emptyCargo = () => ({
  description: '',
  weightKg: 10,
  lengthCm: 50,
  widthCm: 40,
  heightCm: 30,
  quantity: 1,
  isFragile: false,
  isStackable: true,
});

const statusBadge = (status) => {
  switch (status) {
    case 'Delivered': return 'badge-success';
    case 'InTransit':
    case 'Planned':
    case 'Loaded': return 'badge-info';
    case 'Exception':
    case 'Cancelled': return 'badge-danger';
    default: return 'badge-warning';
  }
};

export default function BookingsPage() {
  const [shipments, setShipments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const [form, setForm] = useState({
    senderName: '',
    recipientName: '',
    recipientEmail: '',
    pickupLocation: '',
    dropLocation: '',
    pickupLatitude: 12.9716,
    pickupLongitude: 77.5946,
    dropLatitude: 13.0827,
    dropLongitude: 80.2707,
    priority: 0,
    deliveryDeadlineUtc: new Date(Date.now() + 48 * 3600 * 1000).toISOString().slice(0, 16),
    cargoItems: [emptyCargo()],
  });

  const loadShipments = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await apiClient.get('/api/shipments');
      setShipments(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadShipments();
  }, []);

  const updateCargo = (idx, field, value) => {
    setForm((prev) => {
      const copy = [...prev.cargoItems];
      copy[idx] = { ...copy[idx], [field]: value };
      return { ...prev, cargoItems: copy };
    });
  };

  const handleCreate = async (e) => {
    e.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      const payload = {
        ...form,
        priority: Number(form.priority),
        pickupLatitude: Number(form.pickupLatitude),
        pickupLongitude: Number(form.pickupLongitude),
        dropLatitude: Number(form.dropLatitude),
        dropLongitude: Number(form.dropLongitude),
        deliveryDeadlineUtc: new Date(form.deliveryDeadlineUtc).toISOString(),
        cargoItems: form.cargoItems.map((c) => ({
          ...c,
          weightKg: Number(c.weightKg),
          lengthCm: Number(c.lengthCm),
          widthCm: Number(c.widthCm),
          heightCm: Number(c.heightCm),
          quantity: Number(c.quantity),
        })),
      };
      const created = await apiClient.post('/api/shipments', payload);
      setShipments((prev) => [created, ...prev]);
      setForm((prev) => ({
        ...prev,
        senderName: '',
        recipientName: '',
        recipientEmail: '',
        pickupLocation: '',
        dropLocation: '',
        cargoItems: [emptyCargo()],
      }));
    } catch (err) {
      const details = err.errors ? Object.values(err.errors).flat().join(' ') : '';
      setError(`${err.message}${details ? ` (${details})` : ''}`);
    } finally {
      setSubmitting(false);
    }
  };

  const handleCancel = async (id) => {
    setError('');
    try {
      const updated = await apiClient.post(`/api/shipments/${id}/cancel`);
      setShipments((prev) => prev.map((s) => (s.id === id ? updated : s)));
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="card">
        <h1 style={{ fontSize: '1.4rem', marginBottom: '0.25rem' }}>Shipment Booking</h1>
        <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem', marginBottom: '1rem' }}>
          Book cargo shipments with dimensions, weight, priority, and delivery deadline.
        </p>

        {error && <div className="error-banner" role="alert">{error}</div>}

        <form onSubmit={handleCreate} style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
          <div className="grid-2">
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Sender Name</label>
              <input className="input" value={form.senderName} onChange={(e) => setForm({ ...form, senderName: e.target.value })} required />
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Recipient Name</label>
              <input className="input" value={form.recipientName} onChange={(e) => setForm({ ...form, recipientName: e.target.value })} required />
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Recipient Email</label>
              <input type="email" className="input" value={form.recipientEmail} onChange={(e) => setForm({ ...form, recipientEmail: e.target.value })} required />
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Priority</label>
              <select className="select" value={form.priority} onChange={(e) => setForm({ ...form, priority: e.target.value })}>
                <option value={0}>Standard</option>
                <option value={1}>Express</option>
                <option value={2}>Critical</option>
              </select>
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Pickup Location</label>
              <input className="input" value={form.pickupLocation} onChange={(e) => setForm({ ...form, pickupLocation: e.target.value })} placeholder="Bengaluru Hub" required />
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Drop Location</label>
              <input className="input" value={form.dropLocation} onChange={(e) => setForm({ ...form, dropLocation: e.target.value })} placeholder="Chennai Port" required />
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Pickup Lat / Lng</label>
              <div style={{ display: 'flex', gap: '0.5rem' }}>
                <input type="number" step="any" className="input" value={form.pickupLatitude} onChange={(e) => setForm({ ...form, pickupLatitude: e.target.value })} />
                <input type="number" step="any" className="input" value={form.pickupLongitude} onChange={(e) => setForm({ ...form, pickupLongitude: e.target.value })} />
              </div>
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Drop Lat / Lng</label>
              <div style={{ display: 'flex', gap: '0.5rem' }}>
                <input type="number" step="any" className="input" value={form.dropLatitude} onChange={(e) => setForm({ ...form, dropLatitude: e.target.value })} />
                <input type="number" step="any" className="input" value={form.dropLongitude} onChange={(e) => setForm({ ...form, dropLongitude: e.target.value })} />
              </div>
            </div>
            <div>
              <label style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Delivery Deadline (UTC)</label>
              <input type="datetime-local" className="input" value={form.deliveryDeadlineUtc} onChange={(e) => setForm({ ...form, deliveryDeadlineUtc: e.target.value })} required />
            </div>
          </div>

          <div style={{ borderTop: '1px solid var(--border)', paddingTop: '0.75rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.5rem' }}>
              <strong style={{ fontSize: '0.92rem' }}>Cargo Items</strong>
              <button type="button" className="btn btn-secondary" onClick={() => setForm({ ...form, cargoItems: [...form.cargoItems, emptyCargo()] })}>
                + Add Item
              </button>
            </div>
            {form.cargoItems.map((item, idx) => (
              <div key={idx} className="grid-4" style={{ marginBottom: '0.5rem', alignItems: 'end' }}>
                <div>
                  <label style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>Description</label>
                  <input className="input" value={item.description} onChange={(e) => updateCargo(idx, 'description', e.target.value)} placeholder="Server Rack" required />
                </div>
                <div>
                  <label style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>Weight (kg) & Qty</label>
                  <div style={{ display: 'flex', gap: '0.35rem' }}>
                    <input type="number" step="any" className="input" value={item.weightKg} onChange={(e) => updateCargo(idx, 'weightKg', e.target.value)} />
                    <input type="number" className="input" value={item.quantity} onChange={(e) => updateCargo(idx, 'quantity', e.target.value)} />
                  </div>
                </div>
                <div>
                  <label style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>L × W × H (cm)</label>
                  <div style={{ display: 'flex', gap: '0.35rem' }}>
                    <input type="number" className="input" value={item.lengthCm} onChange={(e) => updateCargo(idx, 'lengthCm', e.target.value)} />
                    <input type="number" className="input" value={item.widthCm} onChange={(e) => updateCargo(idx, 'widthCm', e.target.value)} />
                    <input type="number" className="input" value={item.heightCm} onChange={(e) => updateCargo(idx, 'heightCm', e.target.value)} />
                  </div>
                </div>
                <div style={{ display: 'flex', gap: '0.75rem', alignItems: 'center', paddingBottom: '0.4rem' }}>
                  <label style={{ fontSize: '0.8rem', display: 'flex', gap: '0.3rem', alignItems: 'center' }}>
                    <input type="checkbox" checked={item.isFragile} onChange={(e) => updateCargo(idx, 'isFragile', e.target.checked)} /> Fragile
                  </label>
                  <label style={{ fontSize: '0.8rem', display: 'flex', gap: '0.3rem', alignItems: 'center' }}>
                    <input type="checkbox" checked={item.isStackable} onChange={(e) => updateCargo(idx, 'isStackable', e.target.checked)} /> Stackable
                  </label>
                </div>
              </div>
            ))}
          </div>

          <div>
            <button type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? 'Creating Booking...' : 'Create Booking'}
            </button>
          </div>
        </form>
      </div>

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
          <h2 style={{ fontSize: '1.15rem' }}>Bookings</h2>
          <button className="btn btn-secondary" onClick={loadShipments}>Refresh</button>
        </div>
        {loading ? (
          <div className="empty-state">Loading shipments...</div>
        ) : shipments.length === 0 ? (
          <div className="empty-state">No shipment bookings yet.</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Tracking Code</th>
                  <th>Route</th>
                  <th>Priority</th>
                  <th>Weight / Vol</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {shipments.map((s) => (
                  <tr key={s.id}>
                    <td><strong>{s.trackingCode}</strong></td>
                    <td>{s.pickupLocation} → {s.dropLocation}</td>
                    <td><span className="badge">{s.priority}</span></td>
                    <td>{s.totalWeightKg} kg · {(s.totalVolumeCm3 / 1000000).toFixed(2)} m³</td>
                    <td><span className={`badge ${statusBadge(s.status)}`}>{s.status}</span></td>
                    <td>
                      {s.status !== 'Cancelled' && s.status !== 'Delivered' && (
                        <button className="btn btn-danger" style={{ padding: '0.3rem 0.65rem', fontSize: '0.78rem' }} onClick={() => handleCancel(s.id)}>
                          Cancel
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
    </div>
  );
}
