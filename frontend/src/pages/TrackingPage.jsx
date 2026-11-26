import React, { useEffect, useRef, useState } from 'react';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import * as signalR from '@microsoft/signalr';
import { apiClient, getAccessToken } from '../services/apiClient';

export default function TrackingPage({ user }) {
  const [shipments, setShipments] = useState([]);
  const [selectedShipmentId, setSelectedShipmentId] = useState('');
  const [pings, setPings] = useState([]);
  const [timeline, setTimeline] = useState([]);
  const [gpsForm, setGpsForm] = useState({ latitude: 12.9716, longitude: 77.5946, speedKmh: 60 });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  const mapRef = useRef(null);
  const leafletMap = useRef(null);
  const markerRef = useRef(null);

  const selectedShipment = shipments.find((s) => s.id === selectedShipmentId);

  useEffect(() => {
    apiClient.get('/api/shipments')
      .then((s) => {
        setShipments(s);
        if (s.length > 0) setSelectedShipmentId(s[0].id);
      })
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    if (!selectedShipmentId) return;
    apiClient.get(`/api/tracking/shipment/${selectedShipmentId}/timeline`)
      .then(setTimeline)
      .catch(() => setTimeline([]));

    const sh = shipments.find((s) => s.id === selectedShipmentId);
    if (sh?.assignedVehicleId) {
      apiClient.get(`/api/tracking/vehicle/${sh.assignedVehicleId}`)
        .then(setPings)
        .catch(() => setPings([]));
    } else {
      setPings([]);
    }
  }, [selectedShipmentId, shipments]);

  useEffect(() => {
    if (!mapRef.current || leafletMap.current) return;
    const map = L.map(mapRef.current).setView([12.9716, 77.5946], 6);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap contributors',
    }).addTo(map);
    leafletMap.current = map;

    return () => {
      map.remove();
      leafletMap.current = null;
      markerRef.current = null;
    };
  }, []);

  useEffect(() => {
    if (!leafletMap.current || pings.length === 0) return;
    const latest = pings[0];
    if (markerRef.current) {
      markerRef.current.setLatLng([latest.latitude, latest.longitude]);
    } else {
      markerRef.current = L.circleMarker([latest.latitude, latest.longitude], {
        radius: 8,
        color: '#3b82f6',
        fillColor: '#06b6d4',
        fillOpacity: 0.9,
      }).addTo(leafletMap.current);
    }
    leafletMap.current.setView([latest.latitude, latest.longitude], 10);
  }, [pings]);

  useEffect(() => {
    const token = getAccessToken();
    if (!token) return;
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/tracking', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .build();

    connection.on('ReceiveGpsUpdate', (ping) => {
      if (selectedShipment?.assignedVehicleId === ping.vehicleId) {
        setPings((prev) => [ping, ...prev]);
      }
    });
    connection.on('ReceiveTimelineUpdate', (evt) => {
      if (evt.shipmentId === selectedShipmentId) {
        setTimeline((prev) => [evt, ...prev]);
      }
    });

    connection.start().catch(() => {});
    return () => {
      connection.stop().catch(() => {});
    };
  }, [selectedShipmentId, selectedShipment?.assignedVehicleId]);

  const sendPing = async (e) => {
    e.preventDefault();
    if (!selectedShipment?.assignedVehicleId) return;
    setError('');
    try {
      const ping = await apiClient.post('/api/tracking/gps', {
        vehicleId: selectedShipment.assignedVehicleId,
        latitude: Number(gpsForm.latitude),
        longitude: Number(gpsForm.longitude),
        speedKmh: Number(gpsForm.speedKmh),
      });
      setPings((prev) => [ping, ...prev]);
    } catch (err) {
      setError(err.message);
    }
  };

  const handleDispatch = async () => {
    if (!selectedShipment?.assignedVehicleId) return;
    setError('');
    try {
      await apiClient.post(`/api/tracking/dispatch/${selectedShipment.assignedVehicleId}`);
      const tl = await apiClient.get(`/api/tracking/shipment/${selectedShipmentId}/timeline`);
      setTimeline(tl);
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="card">
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '1rem', justifyContent: 'space-between', alignItems: 'center' }}>
          <div>
            <h1 style={{ fontSize: '1.4rem' }}>Real-Time Tracking</h1>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>
              Live GPS telemetry via SignalR + OpenStreetMap and shipment status timeline.
            </p>
          </div>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <select className="select" value={selectedShipmentId} onChange={(e) => setSelectedShipmentId(e.target.value)}>
              {shipments.length === 0 && <option value="">No shipments</option>}
              {shipments.map((s) => (
                <option key={s.id} value={s.id}>{s.trackingCode} ({s.status})</option>
              ))}
            </select>
            {(user?.role === 'Admin' || user?.role === 'Dispatcher') && selectedShipment?.assignedVehicleId && (
              <button className="btn btn-primary" onClick={handleDispatch}>Dispatch Vehicle</button>
            )}
          </div>
        </div>
        {error && <div className="error-banner" style={{ marginTop: '1rem' }}>{error}</div>}
      </div>

      <div className="card">
        <div ref={mapRef} style={{ width: '100%', height: '360px', borderRadius: '8px' }} />
      </div>

      {(user?.role === 'Admin' || user?.role === 'Dispatcher') && selectedShipment?.assignedVehicleId && (
        <div className="card">
          <h2 style={{ fontSize: '1.1rem', marginBottom: '0.75rem' }}>Ingest GPS Telemetry</h2>
          <form onSubmit={sendPing} className="grid-4" style={{ alignItems: 'end' }}>
            <div>
              <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Latitude</label>
              <input type="number" step="any" className="input" value={gpsForm.latitude} onChange={(e) => setGpsForm({ ...gpsForm, latitude: e.target.value })} />
            </div>
            <div>
              <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Longitude</label>
              <input type="number" step="any" className="input" value={gpsForm.longitude} onChange={(e) => setGpsForm({ ...gpsForm, longitude: e.target.value })} />
            </div>
            <div>
              <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Speed (km/h)</label>
              <input type="number" step="any" className="input" value={gpsForm.speedKmh} onChange={(e) => setGpsForm({ ...gpsForm, speedKmh: e.target.value })} />
            </div>
            <button type="submit" className="btn btn-primary">Send GPS Ping</button>
          </form>
        </div>
      )}

      <div className="card">
        <h2 style={{ fontSize: '1.1rem', marginBottom: '0.75rem' }}>Shipment Timeline</h2>
        {loading ? (
          <div className="empty-state">Loading tracking data...</div>
        ) : timeline.length === 0 ? (
          <div className="empty-state">No tracking events recorded yet.</div>
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
            {timeline.map((t) => (
              <div key={t.id} style={{ padding: '0.65rem', background: 'var(--bg)', borderRadius: '6px', display: 'flex', justifyContent: 'space-between' }}>
                <div>
                  <span className="badge badge-info" style={{ marginRight: '0.5rem' }}>{t.status}</span>
                  <strong>{t.location}</strong> — {t.notes}
                </div>
                <span style={{ color: 'var(--text-muted)', fontSize: '0.8rem' }}>
                  {new Date(t.occurredAtUtc).toLocaleString()}
                </span>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
