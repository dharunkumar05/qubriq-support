import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

export default function DisruptionsPage() {
  const [graph, setGraph] = useState({ hubs: [], edges: [] });
  const [vehicles, setVehicles] = useState([]);
  const [events, setEvents] = useState([]);
  const [analysis, setAnalysis] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [hubForm, setHubForm] = useState({ code: '', name: '', latitude: 12.97, longitude: 77.59 });
  const [edgeForm, setEdgeForm] = useState({ fromHubId: '', toHubId: '', distanceKm: 350, estimatedMinutes: 360 });
  const [disruptionType, setDisruptionType] = useState('HubFailure');
  const [targetId, setTargetId] = useState('');

  const loadAll = async () => {
    setLoading(true);
    setError('');
    try {
      const [g, v, ev] = await Promise.all([
        apiClient.get('/api/network/graph'),
        apiClient.get('/api/fleet/vehicles'),
        apiClient.get('/api/disruptions'),
      ]);
      setGraph(g);
      setVehicles(v);
      setEvents(ev);
      if (g.hubs.length > 0 && !targetId) setTargetId(g.hubs[0].id);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadAll();
  }, []);

  const createHub = async (e) => {
    e.preventDefault();
    setError('');
    try {
      await apiClient.post('/api/network/hubs', {
        ...hubForm,
        latitude: Number(hubForm.latitude),
        longitude: Number(hubForm.longitude),
      });
      setHubForm({ code: '', name: '', latitude: 12.97, longitude: 77.59 });
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  };

  const createEdge = async (e) => {
    e.preventDefault();
    setError('');
    try {
      await apiClient.post('/api/network/edges', {
        fromHubId: edgeForm.fromHubId,
        toHubId: edgeForm.toHubId,
        distanceKm: Number(edgeForm.distanceKm),
        estimatedMinutes: Number(edgeForm.estimatedMinutes),
      });
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  };

  const runAnalysis = async (e) => {
    e.preventDefault();
    if (!targetId) return;
    setError('');
    try {
      const res = await apiClient.post('/api/disruptions/analyze', { disruptionType, targetId });
      setAnalysis(res);
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  };

  const targets =
    disruptionType === 'HubFailure'
      ? graph.hubs.map((h) => ({ id: h.id, label: `${h.code} — ${h.name}` }))
      : disruptionType === 'RouteBlocked'
        ? graph.edges.map((e) => ({ id: e.id, label: `Edge ${e.distanceKm} km` }))
        : vehicles.map((v) => ({ id: v.id, label: v.registrationNumber }));

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      {error && <div className="error-banner">{error}</div>}

      <div className="grid-2">
        <div className="card">
          <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Add Network Hub</h2>
          <form onSubmit={createHub} style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
            <input className="input" placeholder="Hub Code (e.g. BLR)" value={hubForm.code} onChange={(e) => setHubForm({ ...hubForm, code: e.target.value })} required />
            <input className="input" placeholder="Hub Name (e.g. Bengaluru)" value={hubForm.name} onChange={(e) => setHubForm({ ...hubForm, name: e.target.value })} required />
            <button type="submit" className="btn btn-primary">Add Hub</button>
          </form>
        </div>

        <div className="card">
          <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Connect Hubs (Route Edge)</h2>
          <form onSubmit={createEdge} style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
            <div className="grid-2">
              <select className="select" value={edgeForm.fromHubId} onChange={(e) => setEdgeForm({ ...edgeForm, fromHubId: e.target.value })} required>
                <option value="">From Hub...</option>
                {graph.hubs.map((h) => <option key={h.id} value={h.id}>{h.code} ({h.name})</option>)}
              </select>
              <select className="select" value={edgeForm.toHubId} onChange={(e) => setEdgeForm({ ...edgeForm, toHubId: e.target.value })} required>
                <option value="">To Hub...</option>
                {graph.hubs.map((h) => <option key={h.id} value={h.id}>{h.code} ({h.name})</option>)}
              </select>
            </div>
            <div className="grid-2">
              <input type="number" className="input" placeholder="Distance (km)" value={edgeForm.distanceKm} onChange={(e) => setEdgeForm({ ...edgeForm, distanceKm: e.target.value })} required />
              <input type="number" className="input" placeholder="Est. Minutes" value={edgeForm.estimatedMinutes} onChange={(e) => setEdgeForm({ ...edgeForm, estimatedMinutes: e.target.value })} required />
            </div>
            <button type="submit" className="btn btn-primary">Add Edge</button>
          </form>
        </div>
      </div>

      <div className="card">
        <h1 style={{ fontSize: '1.3rem', marginBottom: '0.5rem' }}>Network Disruption & Recovery Analyzer</h1>
        <form onSubmit={runAnalysis} className="grid-4" style={{ alignItems: 'end' }}>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Disruption Type</label>
            <select className="select" value={disruptionType} onChange={(e) => { setDisruptionType(e.target.value); setTargetId(''); }}>
              <option value="HubFailure">Hub Failure</option>
              <option value="RouteBlocked">Route Blocked</option>
              <option value="VehicleBreakdown">Vehicle Breakdown</option>
            </select>
          </div>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Target</label>
            <select className="select" value={targetId} onChange={(e) => setTargetId(e.target.value)} required>
              <option value="">Select target...</option>
              {targets.map((t) => <option key={t.id} value={t.id}>{t.label}</option>)}
            </select>
          </div>
          <button type="submit" className="btn btn-danger" disabled={!targetId}>Simulate & Plan Recovery</button>
        </form>

        {analysis && (
          <div style={{ marginTop: '1rem', padding: '0.85rem', background: 'var(--surface-elevated)', borderRadius: '8px' }}>
            <div style={{ fontWeight: 600, marginBottom: '0.5rem' }}>{analysis.recoverySummary}</div>
            {analysis.affectedShipments.map((s) => (
              <div key={s.shipmentId} style={{ padding: '0.45rem 0', borderTop: '1px solid var(--border)', fontSize: '0.88rem' }}>
                <strong>{s.trackingCode}</strong>: {s.recommendedAction}
                {s.hasEWayBillRisk && <span className="badge badge-warning" style={{ marginLeft: '0.5rem' }}>E-Way Bill Risk</span>}
              </div>
            ))}
          </div>
        )}
      </div>

      <div className="card">
        <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Disruption History</h2>
        {loading ? (
          <div className="empty-state">Loading network graph...</div>
        ) : events.length === 0 ? (
          <div className="empty-state">No disruption events analyzed yet.</div>
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.45rem' }}>
            {events.map((ev) => (
              <div key={ev.disruptionEventId} style={{ padding: '0.6rem', background: 'var(--bg)', borderRadius: '6px', display: 'flex', justifyContent: 'space-between' }}>
                <span><strong>{ev.disruptionType}</strong> ({ev.targetLabel}) — {ev.recoverySummary}</span>
                <span className="badge">{ev.affectedCount} affected</span>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
