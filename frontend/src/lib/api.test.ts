jest.mock('axios', () => ({
  create: jest.fn(() => ({
    interceptors: {
      request: { use: jest.fn(), eject: jest.fn() },
      response: { use: jest.fn(), eject: jest.fn() },
    },
    get: jest.fn(),
    post: jest.fn(),
    put: jest.fn(),
    delete: jest.fn(),
  })),
}));

import { unwrapApiResponse } from './api';

describe('API utilities', () => {
  describe('unwrapApiResponse', () => {
    it('should extract data from API response', () => {
      const mockResponse = {
        data: {
          data: { id: 1, name: 'Test' },
          success: true,
          message: '',
          errors: [],
        },
        status: 200,
        statusText: 'OK',
        headers: {},
        config: {} as any,
      };

      const result = unwrapApiResponse(mockResponse);

      expect(result).toEqual({ id: 1, name: 'Test' });
    });

    it('should handle array data', () => {
      const mockResponse = {
        data: {
          data: [{ id: 1 }, { id: 2 }],
          success: true,
          message: '',
          errors: [],
        },
        status: 200,
        statusText: 'OK',
        headers: {},
        config: {} as any,
      };

      const result = unwrapApiResponse(mockResponse);

      expect(result).toHaveLength(2);
      expect(result[0]).toEqual({ id: 1 });
    });

    it('should handle null data', () => {
      const mockResponse = {
        data: {
          data: null,
          success: false,
          message: 'Not found',
          errors: ['Item not found'],
        },
        status: 404,
        statusText: 'Not Found',
        headers: {},
        config: {} as any,
      };

      const result = unwrapApiResponse(mockResponse);

      expect(result).toBeNull();
    });
  });
});
