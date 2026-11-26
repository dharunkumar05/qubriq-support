# Qubriq AI Predictive Engine (ML.NET)

## Models
Qubriq includes three binary classification pipelines in `ml/Qubriq.ML/LogisticsMlEngine.cs` using `SdcaLogisticRegression` with `NormalizeMinMax`:

| Model Type | Features | Target Label |
|---|---|---|
| `delivery_delay` | `TotalWeightKg`, `TotalVolumeM3`, `PriorityScore`, `DistanceKm`, `HoursUntilDeadline` | `IsDelayed` (`UpdatedAtUtc > DeliveryDeadlineUtc`) |
| `vehicle_breakdown` | `CapacityKg`, `ActiveLoadKg`, `TotalGpsPings`, `AvgSpeedKmh` | `HasBreakdown` (`VehicleStatus == Maintenance`) |
| `shipment_exception` | `TotalWeightKg`, `FragileItemCount`, `PriorityScore`, `ComplianceAlertCount` | `HasException` (`ShipmentStatus == Exception`) |

## Real-Data Training Policy
- **Zero synthetic training data in the application.**
- `MlPredictionService` queries real operational rows from MySQL (`Shipments`, `Vehicles`, `GpsPings`, `ComplianceAlerts`).
- **Minimum Threshold:** `20` real samples (`LogisticsMlEngine.MinimumSamplesRequired`) containing both positive and negative classes.
- **Insufficient Data Behavior:** If historical data is below threshold or no trained model exists in `MlModelVersions`, `/api/ml/train` and `/api/ml/predict/*` return:
  ```json
  {
    "status": "insufficient_data",
    "modelType": "delivery_delay",
    "requiredSamples": 20,
    "currentSamples": 0,
    "message": "Insufficient historical operational data..."
  }
  ```

## Model Registry & Retraining
- Each successful training run saves a `.zip` model file to `ml_models/{modelType}_v{N}.zip` and records `Version`, `TrainingSamples`, `Accuracy`, `Auc`, and `F1Score` in the `MlModelVersions` table.
- Trigger retraining anytime via `POST /api/ml/train` or the **Train Models from MySQL** button on `/predictions`.
