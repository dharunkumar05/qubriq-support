import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import PredictionsPage from '../pages/PredictionsPage';
import { apiClient } from '../services/apiClient';

describe('PredictionsPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no ML models exist', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<PredictionsPage />);
    await waitFor(() => expect(screen.getByText(/no trained ml\.net models yet/i)).toBeInTheDocument());
  });
});
