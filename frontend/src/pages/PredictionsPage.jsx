import React, { useEffect, useState } from 'react';
import { apiClient } from '../services/apiClient';

export default function PredictionsPage() {
  const [models, setModels] = useState([]);
  const [trainResult, setTrainResult] = useState(null);
  const [prediction, setPrediction] = useState(null);
  const [loading, setLoading] = useState(true);
  const [training, setTraining] = useState(false);
  const [error, setError] = useState('');

  const [delayInput, setDelayInput] = useState({
    totalWeightKg: 500,
    totalVolumeM3: 2.5,
    priorityScore: 1,
    distanceKm: 350,
    hoursUntilDeadline: 12,
  });

  const loadModels = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await apiClient.get('/api/ml/models');
      setModels(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadModels();
  }, []);

  const handleTrain = async () => {
    setTraining(true);
    setError('');
    try {
      const res = await apiClient.post('/api/ml/train');
      setTrainResult(res);
      await loadModels();
    } catch (err) {
      setError(err.message);
    } finally {
      setTraining(false);
    }
  };

  const runDelayPrediction = async (e) => {
    e.preventDefault();
    setError('');
    try {
      const res = await apiClient.post('/api/ml/predict/delay', {
        totalWeightKg: Number(delayInput.totalWeightKg),
        totalVolumeM3: Number(delayInput.totalVolumeM3),
        priorityScore: Number(delayInput.priorityScore),
        distanceKm: Number(delayInput.distanceKm),
        hoursUntilDeadline: Number(delayInput.hoursUntilDeadline),
      });
      setPrediction(res);
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '1rem' }}>
          <div>
            <h1 style={{ fontSize: '1.4rem' }}>AI Predictive Engine (ML.NET)</h1>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>
              Trains and serves delay, breakdown, and exception risk models strictly from real operational history in MySQL.
            </p>
          </div>
          <button className="btn btn-primary" disabled={training} onClick={handleTrain}>
            {training ? 'Training...' : 'Train Models from MySQL'}
          </button>
        </div>
        {error && <div className="error-banner" style={{ marginTop: '1rem' }}>{error}</div>}

        {trainResult && (
          <div style={{ marginTop: '1rem', display: 'flex', flexDirection: 'column', gap: '0.45rem' }}>
            {trainResult.outcomes.map((o) => (
              <div key={o.modelType} style={{ padding: '0.6rem', background: 'var(--bg)', borderRadius: '6px', display: 'flex', justifyContent: 'space-between' }}>
                <div>
                  <strong>{o.modelType}</strong> — {o.message}
                </div>
                <span className={`badge ${o.status === 'trained' ? 'badge-success' : 'badge-warning'}`}>
                  {o.status} ({o.currentSamples}/{o.requiredSamples})
                </span>
              </div>
            ))}
          </div>
        )}
      </div>

      <div className="card">
        <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Delivery Delay Risk Prediction</h2>
        <form onSubmit={runDelayPrediction} className="grid-4" style={{ alignItems: 'end' }}>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Weight (kg)</label>
            <input type="number" className="input" value={delayInput.totalWeightKg} onChange={(e) => setDelayInput({ ...delayInput, totalWeightKg: e.target.value })} />
          </div>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Distance (km)</label>
            <input type="number" className="input" value={delayInput.distanceKm} onChange={(e) => setDelayInput({ ...delayInput, distanceKm: e.target.value })} />
          </div>
          <div>
            <label style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>Hours to Deadline</label>
            <input type="number" className="input" value={delayInput.hoursUntilDeadline} onChange={(e) => setDelayInput({ ...delayInput, hoursUntilDeadline: e.target.value })} />
          </div>
          <button type="submit" className="btn btn-primary">Predict Delay Risk</button>
        </form>

        {prediction && (
          <div style={{ marginTop: '1rem', padding: '0.75rem', background: 'var(--surface-elevated)', borderRadius: '8px' }}>
            {prediction.status === 'insufficient_data' ? (
              <div>
                <span className="badge badge-warning" style={{ marginRight: '0.5rem' }}>Insufficient Data</span>
                <span>{prediction.message}</span>
              </div>
            ) : (
              <div>
                <span className={`badge ${prediction.atRisk ? 'badge-danger' : 'badge-success'}`} style={{ marginRight: '0.5rem' }}>
                  {prediction.atRisk ? 'At Risk' : 'Low Risk'}
                </span>
                <span>Probability: {(prediction.riskProbability * 100).toFixed(1)}% (Model v{prediction.modelVersion})</span>
              </div>
            )}
          </div>
        )}
      </div>

      <div className="card">
        <h2 style={{ fontSize: '1.15rem', marginBottom: '0.75rem' }}>Trained Model Registry</h2>
        {loading ? (
          <div className="empty-state">Loading models...</div>
        ) : models.length === 0 ? (
          <div className="empty-state">No trained ML.NET models yet.</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Model Type</th>
                  <th>Version</th>
                  <th>Samples</th>
                  <th>Accuracy</th>
                  <th>AUC</th>
                  <th>F1</th>
                </tr>
              </thead>
              <tbody>
                {models.map((m) => (
                  <tr key={m.id}>
                    <td><strong>{m.modelType}</strong></td>
                    <td>v{m.version}</td>
                    <td>{m.trainingSamples}</td>
                    <td>{(m.accuracy * 100).toFixed(1)}%</td>
                    <td>{m.auc}</td>
                    <td>{m.f1Score}</td>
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
