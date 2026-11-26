import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';
import CargoViewer3D from '../components/CargoViewer3D';

const LEGEND_COLORS = ['#3b82f6', '#10b981', '#f59e0b', '#8b5cf6', '#ec4899', '#06b6d4'];

export default function LoadPlanPage() {
  const [vehicles, setVehicles] = useState([]);
  const [selectedVehicleId, setSelectedVehicleId] = useState('');
  const [plan, setPlan] = useState(null);
  const [loading, setLoading] = useState(true);
  const [optimizing, setOptimizing] = useState(false);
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
    apiClient.get(`/api/load-plans/vehicle/${selectedVehicleId}`)
      .then((p) => setPlan(p))
      .catch(() => setPlan(null));
  }, [selectedVehicleId]);

  const handleOptimize = async () => {
    if (!selectedVehicleId) return;
    setError('');
    setOptimizing(true);
    try {
      const res = await apiClient.post('/api/load-plans/optimize', { vehicleId: selectedVehicleId });
      setPlan(res);
    } catch (err) {
      setError(err.message);
    } finally {
      setOptimizing(false);
    }
  };

  const stops = plan ? [...new Set(plan.placements.map((p) => p.stopSequence))].sort((a, b) => a - b) : [];

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="card">
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '1rem', justifyContent: 'space-between', alignItems: 'center' }}>
          <div>
            <h1 style={{ fontSize: '1.4rem' }}>3D Load Optimization</h1>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>
              Priority-based 3D bin-packing respecting axle weight distribution and LIFO unloading order.
            </p>
          </div>
          <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
            <select className="select" style={{ minWidth: '220px' }} value={selectedVehicleId} onChange={(e) => setSelectedVehicleId(e.target.value)}>
              {vehicles.length === 0 && <option value="">No vehicles available</option>}
              {vehicles.map((v) => (
                <option key={v.id} value={v.id}>{v.registrationNumber} ({v.vehicleType})</option>
              ))}
            </select>
            <button className="btn btn-primary" disabled={!selectedVehicleId || optimizing} onClick={handleOptimize}>
              {optimizing ? 'Optimizing...' : 'Optimize 3D Load'}
            </button>
          </div>
        </div>
        {error && <div className="error-banner" style={{ marginTop: '1rem' }}>{error}</div>}
      </div>

      {loading ? (
        <div className="card empty-state">Loading vehicles...</div>
      ) : !plan ? (
        <div className="card empty-state">No 3D load plan generated for this vehicle yet.</div>
      ) : (
        <>
          <div className="grid-4">
            <div className="card">
              <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Total Weight</div>
              <div style={{ fontSize: '1.4rem', fontWeight: 700 }}>{plan.totalWeightKg} kg</div>
            </div>
            <div className="card">
              <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Weight Utilization</div>
              <div style={{ fontSize: '1.4rem', fontWeight: 700 }}>{plan.weightUtilizationPct}%</div>
            </div>
            <div className="card">
              <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Volume Utilization</div>
              <div style={{ fontSize: '1.4rem', fontWeight: 700 }}>{plan.volumeUtilizationPct}%</div>
            </div>
            <div className="card">
              <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>Center of Gravity (cm)</div>
              <div style={{ fontSize: '1.05rem', fontWeight: 600 }}>
                ({plan.centerOfGravityXCm}, {plan.centerOfGravityYCm}, {plan.centerOfGravityZCm})
              </div>
            </div>
          </div>

          <div className="card">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
              <h2 style={{ fontSize: '1.1rem' }}>3D Container Visualization</h2>
              <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
                {stops.map((s) => (
                  <span key={s} className="badge" style={{ borderLeft: `8px solid ${LEGEND_COLORS[(s - 1) % LEGEND_COLORS.length]}` }}>
                    Stop #{s}
                  </span>
                ))}
              </div>
            </div>
            <CargoViewer3D plan={plan} />
          </div>

          <div className="card">
            <h2 style={{ fontSize: '1.1rem', marginBottom: '0.75rem' }}>Placements ({plan.placements.length})</h2>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Item</th>
                    <th>Stop</th>
                    <th>Coords (X, Y, Z cm)</th>
                    <th>Dims (L×W×H)</th>
                    <th>Orientation</th>
                    <th>Weight</th>
                  </tr>
                </thead>
                <tbody>
                  {plan.placements.map((p) => (
                    <tr key={p.id}>
                      <td>{p.itemDescription} {p.isFragile && <span className="badge badge-warning">Fragile</span>}</td>
                      <td>#{p.stopSequence}</td>
                      <td>({p.xCm}, {p.yCm}, {p.zCm})</td>
                      <td>{p.lengthCm}×{p.widthCm}×{p.heightCm}</td>
                      <td>{p.orientation}</td>
                      <td>{p.weightKg} kg</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          {plan.unplacedItems.length > 0 && (
            <div className="card">
              <h2 style={{ fontSize: '1.1rem', marginBottom: '0.5rem', color: '#fca5a5' }}>
                Unplaced Items ({plan.unplacedItems.length})
              </h2>
              {plan.unplacedItems.map((u, i) => (
                <div key={i} style={{ fontSize: '0.88rem', padding: '0.35rem 0' }}>
                  <strong>{u.itemDescription}</strong>: {u.reason}
                </div>
              ))}
            </div>
          )}
        </>
      )}
    </div>
  );
}
