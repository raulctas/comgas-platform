import { expect, Page, test } from '@playwright/test';

import { loginAsCustomer } from './sesion';

/**
 * La web cumple la política de seguridad de contenido de Nginx (deploy/server/
 * configure-site.sh): ningún script, estilo, fuente o conexión fuera de lo
 * permitido. Contra `vite preview` no hay CSP y solo comprueba que no hay errores;
 * contra Nginx (E2E_BASE_URL) comprueba además la CSP y las cabeceras.
 */
const behindNginx = Boolean(process.env.E2E_BASE_URL);

/** Recoge las infracciones de la CSP que ve el navegador. */
const collectViolations = async (page: Page) => {
  await page.addInitScript(() => {
    const store = window as unknown as { cspViolations: string[] };
    store.cspViolations = [];
    document.addEventListener('securitypolicyviolation', (event) => {
      store.cspViolations.push(`${event.violatedDirective} ← ${event.blockedURI || 'inline'}`);
    });
  });
  return () =>
    page.evaluate(() => (window as unknown as { cspViolations: string[] }).cspViolations);
};

test('ninguna página incumple la política de seguridad de contenido', async ({ page }) => {
  const errors: string[] = [];
  page.on('console', (message) => {
    // Sin sesión, la cabecera pregunta por el usuario y la API responde 401: es lo
    // esperado para un visitante anónimo, pero el navegador lo anota como error.
    const anonymousCheck =
      message.location().url.endsWith('/accounts/me') && message.text().includes('401');
    if (message.type() === 'error' && !anonymousCheck) errors.push(message.text());
  });
  page.on('pageerror', (error) => errors.push(error.message));
  const violations = await collectViolations(page);

  const response = await page.goto('/');
  if (behindNginx) {
    const headers = response!.headers();
    expect(headers['content-security-policy']).toContain("script-src 'self'");
    expect(headers['strict-transport-security']).toContain('max-age=');
    expect(headers['x-content-type-options']).toBe('nosniff');
    expect(headers['referrer-policy']).toBe('strict-origin-when-cross-origin');
  }
  await expect(
    page.getByRole('region', { name: 'Tres servicios, precios claros' }).getByRole('article'),
  ).toHaveCount(3);

  // Las pantallas con más piezas distintas: formularios, carga bajo demanda, fuentes e iconos.
  for (const path of [
    '/products/recarga-10kg',
    '/pickup-points',
    '/safety',
    '/contact',
    '/privacy',
  ]) {
    await page.goto(path);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  }
  await loginAsCustomer(page);
  await page.getByRole('button', { name: 'Añadir uno de Módulo de instalación' }).click();
  await page.getByRole('button', { name: 'Continuar' }).click();
  await expect(page.getByRole('radio', { name: /María Pérez García/ })).toBeVisible();

  expect(await violations()).toEqual([]);
  expect(errors).toEqual([]);
});
