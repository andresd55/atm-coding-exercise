import { HttpErrorResponse } from '@angular/common/http';
import { getErrorMessage } from './api-error';

describe('getErrorMessage', () => {
  it('prefers the ProblemDetails detail', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { title: 'Invalid operation', detail: 'Insufficient funds.' },
    });

    expect(getErrorMessage(error)).toBe('Insufficient funds.');
  });

  it('falls back to the ProblemDetails title', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { title: 'One or more validation errors occurred.' },
    });

    expect(getErrorMessage(error)).toBe('One or more validation errors occurred.');
  });

  it('explains when the API cannot be reached', () => {
    const error = new HttpErrorResponse({ status: 0 });

    expect(getErrorMessage(error)).toContain('Unable to reach the API');
  });
});
