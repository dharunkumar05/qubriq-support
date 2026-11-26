import { describe, it, expect, beforeEach, vi } from 'vitest';
import { apiClient, setTokens, clearTokens, getAccessToken, ApiError } from '../services/apiClient';

describe('apiClient', () => {
  beforeEach(() => {
    clearTokens();
    vi.restoreAllMocks();
  });

  it('stores token in sessionStorage and attaches Authorization header', async () => {
    setTokens('test-jwt-token', 'test-refresh');
    expect(getAccessToken()).toBe('test-jwt-token');

    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      headers: new Headers({ 'content-type': 'application/json' }),
      json: async () => ({ status: 'Healthy' }),
    });
    globalThis.fetch = fetchMock;

    const result = await apiClient.get('/health');
    expect(result).toEqual({ status: 'Healthy' });
    expect(fetchMock).toHaveBeenCalledWith('/health', {
      method: 'GET',
      headers: {
        'Content-Type': 'application/json',
        Authorization: 'Bearer test-jwt-token',
      },
    });
  });

  it('throws ApiError with status and validation errors on failure', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 400,
      headers: new Headers({ 'content-type': 'application/json' }),
      json: async () => ({
        message: 'Validation failed',
        errors: { Email: ['Email is required'] },
      }),
    });

    await expect(apiClient.post('/api/auth/login', {})).rejects.toThrow(ApiError);
    try {
      await apiClient.post('/api/auth/login', {});
    } catch (err) {
      expect(err.status).toBe(400);
      expect(err.errors).toEqual({ Email: ['Email is required'] });
    }
  });
});
