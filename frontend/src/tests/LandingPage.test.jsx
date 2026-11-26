import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import LandingPage from '../pages/LandingPage';
import { apiClient } from '../services/apiClient';

describe('LandingPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('submits login credentials and calls onAuthSuccess', async () => {
    const onAuthSuccess = vi.fn();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ googleEnabled: false, googleClientId: null });
    vi.spyOn(apiClient, 'post').mockResolvedValue({
      accessToken: 'jwt-123',
      refreshToken: 'ref-123',
      user: { id: '1', fullName: 'Test User', email: 'test@qubriq.local', role: 'Dispatcher' },
    });

    render(<LandingPage onAuthSuccess={onAuthSuccess} />);
    fireEvent.change(screen.getByLabelText(/email/i), { target: { value: 'test@qubriq.local' } });
    fireEvent.change(screen.getByLabelText(/password/i), { target: { value: 'Password123!' } });
    const submitButtons = screen.getAllByRole('button', { name: /^sign in$/i });
    fireEvent.click(submitButtons[submitButtons.length - 1]);

    await waitFor(() => expect(onAuthSuccess).toHaveBeenCalledWith(expect.objectContaining({ role: 'Dispatcher' })));
  });
});
