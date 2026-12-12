import { ReactElement, ReactNode } from 'react';
import { render, renderHook, RenderOptions } from '@testing-library/react';
import { I18nextProvider } from 'react-i18next';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import i18n, { i18n as I18n } from 'i18next';

import es from '../../public/locales/es/translation.json';
import en from '../../public/locales/en/translation.json';

/** i18next con los ficheros reales, sin backend HTTP. */
export const createTestI18n = (language = 'es'): I18n => {
  const instance = i18n.createInstance();
  void instance.init({
    lng: language,
    fallbackLng: 'es',
    supportedLngs: ['es', 'en'],
    nonExplicitSupportedLngs: true,
    resources: { es: { translation: es }, en: { translation: en } },
    interpolation: { escapeValue: false },
    initImmediate: false,
  });
  return instance;
};

/** React Query sin reintentos ni caché entre tests. */
export const createTestQueryClient = () =>
  new QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity }, mutations: { retry: false } },
  });

interface ProvidersOptions extends Omit<RenderOptions, 'wrapper'> {
  route?: string;
  language?: string;
}

/** Monta el componente con todos los providers de la web (router e i18n). */
export const renderWithProviders = (
  ui: ReactElement,
  { route = '/', language = 'es', ...options }: ProvidersOptions = {},
) => {
  const testI18n = createTestI18n(language);
  const queryClient = createTestQueryClient();
  const result = render(
    <QueryClientProvider client={queryClient}>
      <I18nextProvider i18n={testI18n}>
        <MemoryRouter
          initialEntries={[route]}
          future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
        >
          {ui}
        </MemoryRouter>
      </I18nextProvider>
    </QueryClientProvider>,
    options,
  );
  return { ...result, i18n: testI18n, queryClient };
};

/** Ejecuta un hook con React Query, router e i18n reales. */
export const renderHookWithProviders = <Result,>(
  hook: () => Result,
  { route = '/', language = 'es' }: { route?: string; language?: string } = {},
) => {
  const testI18n = createTestI18n(language);
  const queryClient = createTestQueryClient();
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>
      <I18nextProvider i18n={testI18n}>
        <MemoryRouter
          initialEntries={[route]}
          future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
        >
          {children}
        </MemoryRouter>
      </I18nextProvider>
    </QueryClientProvider>
  );
  return { ...renderHook(hook, { wrapper }), queryClient, i18n: testI18n };
};
