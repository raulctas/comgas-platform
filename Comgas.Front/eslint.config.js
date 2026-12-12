import js from '@eslint/js';
import globals from 'globals';
import tseslint from 'typescript-eslint';
import react from 'eslint-plugin-react';
import reactHooks from 'eslint-plugin-react-hooks';
import reactRefresh from 'eslint-plugin-react-refresh';
import i18next from 'eslint-plugin-i18next';
import prettier from 'eslint-config-prettier';

/**
 * Reglas de dependencia entre carpetas (Diseño de la web): un componente
 * reutilizable recibe sus datos por props y no usa queries ni contextos; las
 * queries solo hablan con la API a través de libs/api; nadie importa de una
 * página que no sea la suya.
 */
const noPagesImports = {
  group: ['pages/*'],
  message: 'No se importa de una página desde fuera de ella.',
};

export default tseslint.config(
  { ignores: ['dist', 'node_modules', '.vite', 'coverage'] },
  {
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    files: ['**/*.{ts,tsx}'],
    languageOptions: {
      ecmaVersion: 2020,
      globals: globals.browser,
    },
    settings: {
      react: { version: 'detect' },
    },
    plugins: {
      react,
      'react-hooks': reactHooks,
      'react-refresh': reactRefresh,
      i18next,
    },
    rules: {
      ...reactHooks.configs.recommended.rules,
      ...react.configs.recommended.rules,
      ...react.configs['jsx-runtime'].rules,
      'react/prop-types': 'off',
      // Componentes siempre como arrow functions.
      'react/function-component-definition': [
        'error',
        { namedComponents: 'arrow-function', unnamedComponents: 'arrow-function' },
      ],
      // Ningún texto literal en el JSX: todo pasa por i18n (t()).
      'i18next/no-literal-string': [
        'error',
        { markupOnly: true, ignoreAttribute: ['to', 'href', 'className', 'data-testid'] },
      ],
      'react-refresh/only-export-components': ['warn', { allowConstantExport: true }],
      '@typescript-eslint/no-explicit-any': 'error',
      'no-console': ['error', { allow: ['error'] }],
    },
  },
  {
    files: ['src/components/**/*.{ts,tsx}'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            noPagesImports,
            {
              group: ['queries/*', 'contexts/*'],
              message: 'Un componente reutilizable recibe sus datos por props.',
            },
          ],
        },
      ],
    },
  },
  {
    files: ['src/queries/**/*.{ts,tsx}'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            noPagesImports,
            {
              group: ['components/*', 'contexts/*', 'layouts/*'],
              message: 'Las queries solo usan libs/api.',
            },
          ],
        },
      ],
    },
  },
  {
    // Los tests y la muestra del sistema de diseño (solo en desarrollo) pueden usar textos fijos.
    files: [
      'src/**/*.spec.{ts,tsx}',
      'src/test/**/*.{ts,tsx}',
      'src/pages/design-system/**/*.{ts,tsx}',
    ],
    rules: { 'i18next/no-literal-string': 'off' },
  },
  prettier,
);
