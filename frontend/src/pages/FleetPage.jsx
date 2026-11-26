import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

export default function FleetPage() {
  const [vehicles, setVehicles] = useState([]);
  const [drivers, setDrivers] = useState([]);
  const [bookedShipments, setBookedShipments] = useState([]);
  const [selectedShipments, setSelectedShipments] = useState([]);
  const [allocationResult, setAllocationResult] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [vForm, setVForm] = useState({
    registrationNumber: '',
    vehicleType: '20ft Container Truck',
    capacityKg: 5000,
    cargoLengthCm: 600,
    cargoWidthCm: 240,
    cargoHeightCm: 240,
  });

  const [dForm, setDForm] = useState({
    fullName: '',
    licenseNumber: '',
    phone: '',
  });

  const loadAll = async () => {
    setLoading(true);
    setError('');
    try {
      const [v, d, s] = await Promise.all([
        apiClient.get('/api/fleet/vehicles'),
        apiClient.get('/api/fleet/drivers'),
        apiClient.get('/api/shipments'),
      ]);
      setVehicles(v);
      setDrivers(d);
      setBookedShipments(s.filter((item) => item.status === 'Booked'));
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadAll();
  }, []);

  const createVehicle = async (e) => {
    e.preventDefault();
    setError('');
    try {
      const created = await apiClient.post('/api/fleet/vehicles', {
        ...vForm,
        capacityKg: Number(vForm.capacityKg),
        cargoLengthCm: Number(vForm.cargoLengthCm),
        cargoWidthCm: Number(vForm.cargoWidthCm),
        cargoHeightCm: Number(vForm.cargoHeightCm),
      });
      setVehicles((prev) => [...prev, created]);
      setVForm({ ...vForm, registrationNumber: '' });
    } catch (err) {
      setError(err.message);
    }
  };

  const createDriver = async (e) => {
    e.preventDefault();
    setError('');
    try {
      const created = await apiClient.post('/api/fleet/drivers', dForm);
      setDrivers((prev) => [...prev, created]);
      setDForm({ fullName: '', licenseNumber: '', phone: '' });
    } catch (err) {
      setError(err.message);
    }
  };

  const assignDriver = async (vehicleId, driverId) => {
    if (!driverId) return;
    setError('');
    try {
      const updated = await apiClient.post(`/api/fleet/vehicles/${vehicleId}/assign-driver`, { driverId });
      setVehicles((prev) => prev.map((v) => (v.id === vehicleId ? updated : v)));
    } catch (err) {
      setError(err.message);
    }
  };

  const toggleShipment = (id) => {
    setSelectedShipments((prev) =>
      prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]
    );
  };

  const allocate = async () => {
    if (selectedShipments.length === 0) return;
    setError('');
    try {
      const res = await apiClient.post('/api/fleet/allocate', { shipmentIds: selectedShipments });
      setAllocationResult(res);
      setSelectedShipments([]);
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      {error && <div className="error-banner" role="alert">{error}</div>}

      <div className="grid-2">
        <div className="card">
          <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Add Vehicle</h2>
          <form onSubmit={createVehicle} style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
            <input className="input" placeholder="Registration No (e.g. KA01AB1234)" value={vForm.registrationNumber} onChange={(e) => setVForm({ ...vForm, registrationNumber: e.target.value })} required />
            <input className="input" placeholder="Vehicle Type" value={vForm.vehicleType} onChange={(e) => setVForm({ ...vForm, vehicleType: e.target.value })} required />
            <div className="grid-2">
              <input type="number" className="input" placeholder="Capacity (kg)" value={vForm.capacityKg} onChange={(e) => setVForm({ ...vForm, capacityKg: e.target.value })} required />
              <input type="number" className="input" placeholder="Length (cm)" value={vForm.cargoLengthCm} onChange={(e) => setVForm({ ...vForm, cargoLengthCm: e.target.value })} required />
              <input type="number" className="input" placeholder="Width (cm)" value={vForm.cargoWidthCm} onChange={(e) => setVForm({ ...vForm, cargoWidthCm: e.target.value })} required />
              <input type="number" className="input" placeholder="Height (cm)" value={vForm.cargoHeightCm} onChange={(e) => setVForm({ ...vForm, cargoHeightCm: e.target.value })} required />
            </div>
            <button type="submit" className="btn btn-primary">Register Vehicle</button>
          </form>
        </div>

        <div className="card">
          <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Add Driver</h2>
          <form onSubmit={createDriver} style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
            <input className="input" placeholder="Driver Full Name" value={dForm.fullName} onChange={(e) => setDForm({ ...dForm, fullName: e.target.value })} required />
            <input className="input" placeholder="License Number" value={dForm.licenseNumber} onChange={(e) => setDForm({ ...dForm, licenseNumber: e.target.value })} required />
            <input className="input" placeholder="Phone" value={dForm.phone} onChange={(e) => setDForm({ ...dForm, phone: e.target.value })} required />
            <button type="submit" className="btn btn-primary">Register Driver</button>
          </form>
        </div>
      </div>

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
          <h2 style={{ fontSize: '1.15rem' }}>Fleet Vehicles & Utilization</h2>
          <button className="btn btn-secondary" onClick={loadAll}>Refresh</button>
        </div>

        {loading ? (
          <div className="empty-state">Loading fleet...</div>
        ) : vehicles.length === 0 ? (
          <div className="empty-state">No vehicles yet.</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Reg No</th>
                  <th>Type</th>
                  <th>Capacity</th>
                  <th>Weight / Vol Util</th>
                  <th>Driver</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                {vehicles.map((v) => (
                  <tr key={v.id}>
                    <td><strong>{v.registrationNumber}</strong></td>
                    <td>{v.vehicleType}</td>
                    <td>{v.capacityKg} kg · {(v.cargoVolumeCm3 / 1000000).toFixed(2)} m³</td>
                    <td>{v.weightUtilizationPct}% wt · {v.volumeUtilizationPct}% vol</td>
                    <td>
                      {v.driverName ? (
                        v.driverName
                      ) : (
                        <select className="select" style={{ maxWidth: '170px' }} defaultValue="" onChange={(e) => assignDriver(v.id, e.target.value)}>
                          <option value="">Assign driver...</option>
                          {drivers.map((d) => (
                            <option key={d.id} value={d.id}>{d.fullName}</option>
                          ))}
                        </select>
                      )}
                    </td>
                    <td><span className="badge badge-info">{v.status}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
          <h2 style={{ fontSize: '1.15rem' }}>Capacity Consolidation Engine</h2>
          <button className="btn btn-primary" disabled={selectedShipments.length === 0} onClick={allocate}>
            Allocate Selected ({selectedShipments.length})
          </button>
        </div>

        {bookedShipments.length === 0 ? (
          <div className="empty-state">No booked shipments waiting for allocation.</div>
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.45rem' }}>
            {bookedShipments.map((s) => (
              <label key={s.id} style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', padding: '0.5rem', background: 'var(--bg)', borderRadius: '6px' }}>
                <input type="checkbox" checked={selectedShipments.includes(s.id)} onChange={() => toggleShipment(s.id)} />
                <span><strong>{s.trackingCode}</strong> ({s.pickupLocation} → {s.dropLocation})</span>
                <span className="badge">{s.priority}</span>
                <span style={{ marginLeft: 'auto', color: 'var(--text-muted)', fontSize: '0.85rem' }}>{s.totalWeightKg} kg</span>
              </label>
            ))}
          </div>
        )}

        {allocationResult && (
          <div style={{ marginTop: '0.85rem', padding: '0.75rem', background: 'var(--surface-elevated)', borderRadius: '8px' }}>
            <div>Allocated: {allocationResult.allocated.length} | Unallocated: {allocationResult.unallocated.length}</div>
            {allocationResult.unallocated.map((u) => (
              <div key={u.shipmentId} style={{ color: '#fca5a5', fontSize: '0.85rem' }}>
                {u.trackingCode}: {u.reason}
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
