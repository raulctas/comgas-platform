import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach, expect } from 'vitest';
import * as axeMatchers from 'vitest-axe/matchers';

expect.extend(axeMatchers);

afterEach(() => {
  cleanup();
  sessionStorage.clear();
});

// jsdom no implementa el desplazamiento; el layout sube al principio al navegar.
Object.defineProperty(window, 'scrollTo', { value: () => undefined, writable: true });

// Ni canvas: axe lo intenta usar para los iconos y jsdom deja un error en la consola.
Object.defineProperty(HTMLCanvasElement.prototype, 'getContext', {
  value: () => null,
  writable: true,
});
