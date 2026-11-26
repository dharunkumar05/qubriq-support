import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import EWayBillsPage from '../pages/EWayBillsPage';
import { apiClient } from '../services/apiClient';

describe('EWayBillsPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no E-Way Bills exist', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<EWayBillsPage user={{ role: 'Dispatcher' }} />);
    await waitFor(() => expect(screen.getByText(/no e-way bills registered yet/i)).toBeInTheDocument());
  });
});
