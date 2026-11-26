import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import FleetPage from '../pages/FleetPage';
import { apiClient } from '../services/apiClient';

describe('FleetPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no vehicles exist', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<FleetPage />);
    await waitFor(() => expect(screen.getByText(/no vehicles yet/i)).toBeInTheDocument());
  });
});
