import { StrictMode, Suspense } from 'react';
import ReactDOM from 'react-dom/client';
import { RouterProvider } from 'react-router-dom';
import { QueryClientProvider } from '@tanstack/react-query';

// Space Grotesk para títulos e Inter para el texto (servidas desde la propia web, sin Google Fonts).
import '@fontsource/space-grotesk/600.css';
import '@fontsource/space-grotesk/700.css';
import '@fontsource/inter/400.css';
import '@fontsource/inter/500.css';
import '@fontsource/inter/600.css';
import '@fontsource/inter/700.css';

import 'src/styles/design-tokens.css';
import 'src/styles/global.css';

import { PageLoader } from 'components/page-loader';
import { i18nextInit } from 'libs/i18n';
import { queryClient } from 'libs/query-client';

import { router } from './router';

i18nextInit();

ReactDOM.createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {/* Mientras llegan los textos no hay traducción posible: la etiqueta va en los dos idiomas. */}
    <QueryClientProvider client={queryClient}>
      <Suspense fallback={<PageLoader label="Cargando · Loading" />}>
        <RouterProvider router={router} future={{ v7_startTransition: true }} />
      </Suspense>
    </QueryClientProvider>
  </StrictMode>,
);
