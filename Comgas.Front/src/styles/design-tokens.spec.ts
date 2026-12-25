import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

/** Lee los colores hexadecimales de design-tokens.css. */
const readColorTokens = () => {
  const css = readFileSync(resolve(__dirname, 'design-tokens.css'), 'utf8');
  return Object.fromEntries(
    [...css.matchAll(/--(color-[\w-]+):\s*(#[0-9a-f]{6})/gi)].map(([, name, value]) => [
      name,
      value,
    ]),
  );
};

const luminance = (hex: string) => {
  const [r, g, b] = [1, 3, 5].map((index) => {
    const channel = parseInt(hex.slice(index, index + 2), 16) / 255;
    return channel <= 0.03928 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
};

const contrast = (foreground: string, background: string) => {
  const [light, dark] = [luminance(foreground), luminance(background)].sort((a, b) => b - a);
  return (light + 0.05) / (dark + 0.05);
};

const tokens = readColorTokens();

/** Texto normal: 4,5:1. Componentes y foco: 3:1 (WCAG 2.2 AA). */
const TEXT_PAIRS: [string, string][] = [
  ['color-text', 'color-background'],
  ['color-text', 'color-surface-alt'],
  ['color-text', 'color-surface-muted'],
  ['color-text', 'color-secondary'],
  ['color-text-muted', 'color-background'],
  ['color-text-muted', 'color-surface-alt'],
  ['color-text-on-primary', 'color-primary'],
  ['color-text-on-primary', 'color-primary-hover'],
  ['color-text-on-primary', 'color-primary-soft'],
  ['color-text-on-primary-muted', 'color-primary'],
  ['color-text-on-accent', 'color-accent'],
  ['color-text-on-accent', 'color-accent-hover'],
  ['color-accent-text', 'color-background'],
  // Antetítulos y avisos sobre los fondos de sección (F1-15, Lighthouse).
  ['color-accent-text', 'color-secondary'],
  ['color-accent-text', 'color-surface-alt'],
  ['color-text-muted', 'color-secondary'],
  ['color-text-muted', 'color-surface-muted'],
  ['color-text', 'color-warning-bg'],
  ['color-text', 'color-info-bg'],
  ['color-text', 'color-error-bg'],
  ['color-error-strong', 'color-surface-alt'],
  ['color-primary', 'color-secondary'],
  ['color-text-on-primary', 'color-error'],
  ['color-text-on-primary', 'color-error-strong'],
  ['color-error', 'color-background'],
  ['color-success', 'color-success-bg'],
  ['color-warning', 'color-warning-bg'],
  ['color-error-strong', 'color-error-bg'],
  ['color-info', 'color-info-bg'],
  ['color-disabled-text', 'color-disabled-bg'],
];

const UI_PAIRS: [string, string][] = [
  ['color-border-control', 'color-background'],
  ['color-focus', 'color-background'],
  ['color-accent', 'color-primary'],
];

describe('design tokens', () => {
  it.each(TEXT_PAIRS)('%s sobre %s cumple 4,5:1', (foreground, background) => {
    expect(tokens[foreground], foreground).toBeDefined();
    expect(tokens[background], background).toBeDefined();
    expect(contrast(tokens[foreground], tokens[background])).toBeGreaterThanOrEqual(4.5);
  });

  it.each(UI_PAIRS)('%s sobre %s cumple 3:1', (foreground, background) => {
    expect(contrast(tokens[foreground], tokens[background])).toBeGreaterThanOrEqual(3);
  });

  it('el naranja no se usa con texto blanco: no llega a 4,5:1', () => {
    expect(contrast(tokens['color-text-on-primary'], tokens['color-accent'])).toBeLessThan(4.5);
  });
});
