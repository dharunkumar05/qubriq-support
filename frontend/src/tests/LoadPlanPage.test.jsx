import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import LoadPlanPage from '../pages/LoadPlanPage';
import { apiClient } from '../services/apiClient';

describe('LoadPlanPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders empty state when no load plan exists', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue([]);
    render(<LoadPlanPage />);
    await waitFor(() => expect(screen.getByText(/no 3d load plan generated/i)).toBeInTheDocument());
  });
});
