/// <reference types="vitest/config" />
import { defineConfig, Plugin } from 'vite';
import react from '@vitejs/plugin-react';

/**
 * Solo en desarrollo: i18next lee los `translation.json` una vez, al cargar la
 * página, y la recarga en caliente de Vite no los vuelve a pedir. Si cambia
 * alguno, se recarga la página entera para no ver claves sin traducir.
 */
const reloadOnLocaleChange = (): Plugin => ({
  name: 'reload-on-locale-change',
  apply: 'serve',
  configureServer(server) {
    server.watcher.on('change', (file) => {
      if (/[\\/]public[\\/]locales[\\/]/.test(file)) {
        server.ws.send({ type: 'full-reload' });
      }
    });
  },
});

/** Versión de los textos: cambia en cada build (ver `define`). */
const LOCALES_VERSION = Date.now().toString(36);

/**
 * Precarga el español, que es el idioma de reserva y se descarga siempre: así llega
 * a la vez que el JavaScript y no después (F1-15, Lighthouse).
 */
const preloadDefaultLocale = (): Plugin => ({
  name: 'preload-default-locale',
  transformIndexHtml: () => [
    {
      tag: 'link',
      attrs: {
        rel: 'preload',
        href: `/locales/es/translation.json?v=${LOCALES_VERSION}`,
        as: 'fetch',
        crossorigin: 'anonymous',
      },
      injectTo: 'head',
    },
  ],
});

/**
 * En desarrollo, /api va a la API local (F2-04): http://localhost:5080, o la de
 * COMGAS_API_PROXY en el docker compose. Así la web y la API comparten origen y no
 * hace falta CORS. En el servidor la API está en su propio subdominio.
 */
const API_PROXY_TARGET = process.env.COMGAS_API_PROXY ?? 'http://localhost:5080';

const fromRoot = (folder: string) => new URL(`./src/${folder}`, import.meta.url).pathname;

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react(), reloadOnLocaleChange(), preloadDefaultLocale()],
  define: {
    // Versión de los textos: cambia en cada build y va en la dirección de los
    // `translation.json`, para que tras publicar nadie use textos antiguos.
    __LOCALES_VERSION__: JSON.stringify(LOCALES_VERSION),
  },
  server: {
    proxy: {
      '/api': {
        target: API_PROXY_TARGET,
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/api/, ''),
      },
    },
  },
  resolve: {
    // Garantiza una única copia de React (evita "Invalid hook call").
    dedupe: ['react', 'react-dom'],
    alias: {
      src: fromRoot(''),
      components: fromRoot('components'),
      constants: fromRoot('constants'),
      contexts: fromRoot('contexts'),
      data: fromRoot('data'),
      hooks: fromRoot('hooks'),
      interfaces: fromRoot('interfaces'),
      layouts: fromRoot('layouts'),
      libs: fromRoot('libs'),
      pages: fromRoot('pages'),
      queries: fromRoot('queries'),
      test: fromRoot('test'),
    },
  },
  test: {
    // Las pruebas de extremo a extremo (e2e/) son de Playwright, no de Vitest.
    include: ['src/**/*.spec.{ts,tsx}'],
    globals: true,
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    css: { modules: { classNameStrategy: 'non-scoped' } },
    restoreMocks: true,
  },
});
