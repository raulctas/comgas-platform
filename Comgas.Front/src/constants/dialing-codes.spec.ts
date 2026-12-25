import { withDialingCode } from './dialing-codes';

describe('withDialingCode', () => {
  it.each([
    ['600 000 000', 'ES', '+34600000000'],
    ['+53 5 123 4567', 'ES', '+53 5 123 4567'],
    ['600 000 000', null, '600 000 000'],
    [null, 'ES', ''],
  ])('%s de %s: %s', (phone, country, expected) => {
    expect(withDialingCode(phone, country)).toBe(expected);
  });
});
