# Comgas.Front

Web de Comgas en React 18, Vite y TypeScript estricto, a partir de los estándares de Clavel.Front y de las reglas de React de wio.standards.

## Requisitos

- Node.js 20 o superior
- Yarn 1 (`corepack enable` lo activa)

## Scripts

| Script            | Qué hace                                          |
| ----------------- | ------------------------------------------------- |
| `yarn dev`        | Servidor de desarrollo en `http://localhost:5173` |
| `yarn build`      | Comprueba tipos y compila en `dist/`              |
| `yarn preview`    | Sirve la compilación                              |
| `yarn lint`       | ESLint sin avisos                                 |
| `yarn type-check` | Comprobación de tipos                             |
| `yarn test`       | Tests con Vitest y Testing Library                |
| `yarn e2e`        | Pruebas de extremo a extremo con Playwright       |
| `yarn format`     | Formatea con Prettier                             |

## Datos simulados o API

`VITE_API_MODE` (ver `.env.example`) elige de dónde salen los datos: `mock` usa los datos simulados de `src/data` y `api` usa la API real. Durante la fase 2, en modo `api` solo van a la red las rutas que la API ya sirve (`LIVE_ROUTES` en `src/libs/api/mock/mock-adapter.ts`; hoy, el catálogo y los puntos de entrega) y el resto sigue simulado. Los datos simulados usan los mismos identificadores que los datos de arranque de la API. En desarrollo, Vite pasa `/api` a la API local (`http://localhost:5080`, o la dirección de `COMGAS_API_PROXY`). Cómo arrancar la API está en "Entorno local", en el README principal.

## Carpetas

| Carpeta                  | Contenido                                                 |
| ------------------------ | --------------------------------------------------------- |
| `public/locales/{es,en}` | Textos en español e inglés; ningún literal en el JSX      |
| `src/libs`               | Cliente de la API, i18n y configuración                   |
| `src/queries`            | Una carpeta por dominio: llamada, transformer y hooks     |
| `src/contexts`           | Estado global de la interfaz (sesión, avisos)             |
| `src/components`         | Componentes reutilizables; reciben sus datos por props    |
| `src/layouts`            | Estructuras de página (pública, Mi cuenta, panel)         |
| `src/pages`              | Páginas, cada una con sus `components`, `hooks` y `utils` |
| `src/hooks`              | Hooks compartidos                                         |
| `src/constants`          | Rutas, idiomas, marca y claves de caché                   |
| `src/interfaces`         | Tipos de la web                                           |
| `src/styles`             | Design tokens y estilos globales                          |
| `src/test`               | Utilidades de test (`renderWithProviders`)                |

Cada carpeta tiene un alias de importación (`components/…`, `pages/…`, etc.). ESLint comprueba que un componente no use queries ni contextos, que las queries no usen componentes y que nadie importe de una página ajena.

## Accesibilidad y rendimiento

- **Accesibilidad**: `src/test/routes.a11y.spec.tsx` pasa vitest-axe por todas las páginas con su layout, y `src/styles/design-tokens.spec.ts` comprueba el contraste AA de los colores sobre cada fondo que se usa.
- **Imágenes**: solo SVG o WebP, y cada `<img>` con `width` y `height`. Lo comprueba `src/test/assets.spec.ts`.
- **Carga**: la portada, la 404 y la cabecera de la compra van en el paquete principal; el resto de páginas se descarga al entrar en ellas (`src/routes.tsx`). El español, que es el idioma de reserva, se precarga desde el `index.html`.
- **Lighthouse en móvil** (objetivo: 90 o más en Inicio, productos y compra), sobre la compilación:

  ```bash
  yarn build && yarn preview --port 4173
  npx lighthouse http://localhost:4173/buy --form-factor=mobile --chrome-flags="--headless=new --lang=es-ES" --view
  ```

  El SEO sale bajo a propósito mientras la web sea de demostración (`noindex`).

## Pruebas de extremo a extremo

`yarn e2e` compila la web, la sirve en el puerto 4174 y recorre con Playwright, en escritorio y en móvil (`e2e/`):

- portada → producto → compra hasta el botón Pagar, y un contrato suspendido;
- contratar como familia y como negocio;
- cambio de idioma (textos, título, `lang` y que se recuerda);
- buscador de puntos de entrega, en la portada y en su página.

La primera vez hay que instalar el navegador: `yarn playwright install chromium`. También se puede usar el Chrome del sistema: `CHROME_PATH=/ruta/a/chrome yarn e2e`. En la CI corre en un job aparte y deja el informe como artefacto.
