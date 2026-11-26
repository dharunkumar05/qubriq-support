import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

export default function RoutesPage() {
  const [vehicles, setVehicles] = useState([]);
  const [selectedVehicleId, setSelectedVehicleId] = useState('');
  const [routePlan, setRoutePlan] = useState(null);
  const [loading, setLoading] = useState(true);
  const [planning, setPlanning] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    apiClient.get('/api/fleet/vehicles')
      .then((v) => {
        setVehicles(v);
        if (v.length > 0) setSelectedVehicleId(v[0].id);
      })
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    if (!selectedVehicleId) return;
    apiClient.get(`/api/routes/vehicle/${selectedVehicleId}`)
      .then((r) => setRoutePlan(r))
      .catch(() => setRoutePlan(null));
  }, [selectedVehicleId]);

  const handlePlan = async () => {
    if (!selectedVehicleId) return;
    setError('');
    setPlanning(true);
    try {
      const res = await apiClient.post('/api/routes/plan', { vehicleId: selectedVehicleId });
      setRoutePlan(res);
    } catch (err) {
      setError(err.message);
    } finally {
      setPlanning(false);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="card">
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '1rem', justifyContent: 'space-between', alignItems: 'center' }}>
          <div>
            <h1 style={{ fontSize: '1.4rem' }}>Route Planning</h1>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>
              Multi-stop deadline-aware route sequencing via configured external routing provider.
            </p>
          </div>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <select className="select" style={{ minWidth: '220px' }} value={selectedVehicleId} onChange={(e) => setSelectedVehicleId(e.target.value)}>
              {vehicles.length === 0 && <option value="">No vehicles available</option>}
              {vehicles.map((v) => (
                <option key={v.id} value={v.id}>{v.registrationNumber}</option>
              ))}
            </select>
            <button className="btn btn-primary" disabled={!selectedVehicleId || planning} onClick={handlePlan}>
              {planning ? 'Computing...' : 'Compute Route'}
            </button>
          </div>
        </div>
        {error && <div className="error-banner" style={{ marginTop: '1rem' }}>{error}</div>}
      </div>

      {loading ? (
        <div className="card empty-state">Loading vehicles...</div>
      ) : !routePlan ? (
        <div className="card empty-state">No route plan computed for this vehicle yet.</div>
      ) : (
        <div className="card">
          <div style={{ display: 'flex', gap: '1.5rem', marginBottom: '1rem', flexWrap: 'wrap' }}>
            <div><strong>Provider:</strong> {routePlan.providerName}</div>
            <div><strong>Distance:</strong> {routePlan.totalDistanceKm} km</div>
            <div><strong>Est. Duration:</strong> {routePlan.estimatedDurationMinutes} min</div>
            <div><strong>ETA:</strong> {new Date(routePlan.estimatedArrivalUtc).toLocaleString()}</div>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>#</th>
                  <th>Type</th>
                  <th>Location</th>
                  <th>Est. Arrival</th>
                  <th>Deadline</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                {routePlan.stops.map((st) => (
                  <tr key={st.id}>
                    <td>{st.sequenceOrder}</td>
                    <td><span className="badge">{st.stopType}</span></td>
                    <td>{st.locationName}</td>
                    <td>{new Date(st.estimatedArrivalUtc).toLocaleString()}</td>
                    <td>{new Date(st.deadlineUtc).toLocaleString()}</td>
                    <td>
                      <span className={`badge ${st.isDeadlineMet ? 'badge-success' : 'badge-danger'}`}>
                        {st.isDeadlineMet ? 'On Time' : 'At Risk'}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
