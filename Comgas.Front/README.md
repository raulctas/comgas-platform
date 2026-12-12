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
| `yarn format`     | Formatea con Prettier                             |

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
