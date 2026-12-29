import { FormControl } from '@angular/forms';

import { enumValidator } from './CustomValidator';

describe('enumValidator', () => {
  const validate = (value: unknown) => enumValidator([4, 8, 16])(new FormControl(value));

  it('accepts listed values and leaves empty ones to Validators.required', () => {
    expect(validate(8)).toBeNull();
    expect(validate(null)).toBeNull();
    expect(validate('')).toBeNull();
  });

  it('rejects anything else', () => {
    expect(validate(5)).toEqual({ invalidEnum: { value: 5 } });
    expect(validate('8')).toEqual({ invalidEnum: { value: '8' } });
  });
});
