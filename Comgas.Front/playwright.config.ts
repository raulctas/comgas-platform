import { defineConfig, devices } from '@playwright/test';

const PORT = 4174;

/**
 * Contra otro servidor (por ejemplo, el Nginx de deploy/test/test-nginx.sh o el
 * entorno de pruebas): E2E_BASE_URL, y si pide contraseña, E2E_USER y E2E_PASSWORD.
 * E2E_HOST_RULES lleva un nombre a 127.0.0.1 (MAP test.comgas-demo.test 127.0.0.1).
 */
const externalBaseUrl = process.env.E2E_BASE_URL;
const hostRules = process.env.E2E_HOST_RULES;

/**
 * Pruebas de extremo a extremo (F1-16) sobre la web compilada, como la verá el
 * usuario, con la API simulada. En escritorio y en un móvil, en español.
 * En local se puede usar el Chrome del sistema con CHROME_PATH=/ruta/a/chrome.
 */
export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  // Contra la API real todas entran con la misma cuenta: dos accesos a la vez chocan (409).
  workers: process.env.VITE_API_MODE === 'api' ? 1 : undefined,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: externalBaseUrl ?? `http://localhost:${PORT}`,
    locale: 'es-ES',
    ignoreHTTPSErrors: Boolean(externalBaseUrl),
    httpCredentials: process.env.E2E_USER
      ? { username: process.env.E2E_USER, password: process.env.E2E_PASSWORD ?? '' }
      : undefined,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    launchOptions: {
      ...(process.env.CHROME_PATH ? { executablePath: process.env.CHROME_PATH } : {}),
      args: hostRules ? [`--host-resolver-rules=${hostRules}`, '--no-proxy-server'] : [],
    },
  },
  projects: [
    { name: 'escritorio', use: { ...devices['Desktop Chrome'] } },
    { name: 'movil', use: { ...devices['Pixel 7'] } },
  ],
  webServer: externalBaseUrl
    ? undefined
    : {
        command: `yarn build && yarn preview --port ${PORT} --strictPort`,
        url: `http://localhost:${PORT}`,
        reuseExistingServer: !process.env.CI,
        timeout: 180_000,
      },
});
