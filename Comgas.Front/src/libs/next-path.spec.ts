import { safeNext, withNext } from './next-path';

describe('next-path', () => {
  it('solo acepta rutas de la propia web', () => {
    expect(safeNext('/buy?product=recarga-10kg')).toBe('/buy?product=recarga-10kg');
    expect(safeNext('//otro.sitio')).toBeNull();
    expect(safeNext('/\\otro.sitio')).toBeNull();
    expect(safeNext('https://otro.sitio')).toBeNull();
    expect(safeNext(null)).toBeNull();
  });

  it('añade a dónde volver, si hay', () => {
    expect(withNext('/signup', '/buy?product=x')).toBe('/signup?next=%2Fbuy%3Fproduct%3Dx');
    expect(withNext('/signup', null)).toBe('/signup');
  });
});
