import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import RoutesPage from '../pages/RoutesPage';
import { apiClient } from '../services/apiClient';

describe('RoutesPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no route plan exists', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<RoutesPage />);
    await waitFor(() => expect(screen.getByText(/no route plan computed/i)).toBeInTheDocument());
  });
});
