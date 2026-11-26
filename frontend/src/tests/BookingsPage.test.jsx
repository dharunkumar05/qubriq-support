import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import BookingsPage from '../pages/BookingsPage';
import { apiClient } from '../services/apiClient';

describe('BookingsPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no shipments exist', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<BookingsPage />);
    await waitFor(() => expect(screen.getByText(/no shipment bookings yet/i)).toBeInTheDocument());
  });
});
