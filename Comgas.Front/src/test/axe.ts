import { configureAxe } from 'vitest-axe';

/**
 * axe para los tests. El contraste de color no se puede medir en jsdom (no hay
 * estilos calculados); lo comprueba design-tokens.spec.ts sobre los tokens.
 */
export const axe = configureAxe({
  rules: { 'color-contrast': { enabled: false } },
});
