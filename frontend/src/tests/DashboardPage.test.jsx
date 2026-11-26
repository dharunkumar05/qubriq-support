import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import DashboardPage from '../pages/DashboardPage';
import { apiClient } from '../services/apiClient';

describe('DashboardPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders role-specific KPIs from analytics API', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue({
      role: 'Dispatcher',
      totalShipments: 12,
      activeShipments: 5,
      deliveredShipments: 7,
      onTimeRatePct: 92.5,
      totalVehicles: 4,
      availableVehicles: 2,
      avgWeightUtilizationPct: 78.4,
      openComplianceAlerts: 1,
      disruptionCount: 0,
      mlModelCount: 0,
    });

    render(<DashboardPage user={{ fullName: 'Disp', role: 'Dispatcher' }} />);
    await waitFor(() => expect(screen.getByText('92.5%')).toBeInTheDocument());
  });
});
