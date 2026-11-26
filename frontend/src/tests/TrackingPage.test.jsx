import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import TrackingPage from '../pages/TrackingPage';
import { apiClient } from '../services/apiClient';

vi.mock('leaflet', () => ({
  default: {
    map: () => {
      const m = { remove: () => {} };
      m.setView = () => m;
      return m;
    },
    tileLayer: () => ({ addTo: () => {} }),
    circleMarker: () => ({ addTo: () => ({}), setLatLng: () => {} }),
  },
}));

describe('TrackingPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no tracking events exist', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<TrackingPage user={{ role: 'Dispatcher' }} />);
    await waitFor(() => expect(screen.getByText(/no tracking events recorded yet/i)).toBeInTheDocument());
  });
});
