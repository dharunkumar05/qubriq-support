import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import DeliveryPage from '../pages/DeliveryPage';
import { apiClient } from '../services/apiClient';

describe('DeliveryPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no notifications exist', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<DeliveryPage user={{ role: 'ShipmentRecipient' }} />);
    await waitFor(() => expect(screen.getByText(/no notifications yet/i)).toBeInTheDocument());
  });
});
