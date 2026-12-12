import { StrictMode, Suspense } from 'react';
import ReactDOM from 'react-dom/client';
import { RouterProvider } from 'react-router-dom';

import 'src/styles/design-tokens.css';
import 'src/styles/global.css';

import { PageLoader } from 'components/page-loader';
import { i18nextInit } from 'libs/i18n';

import { router } from './router';

i18nextInit();

ReactDOM.createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {/* Mientras llegan los textos no hay traducción posible: la etiqueta va en los dos idiomas. */}
    <Suspense fallback={<PageLoader label="Cargando · Loading" />}>
      <RouterProvider router={router} />
    </Suspense>
  </StrictMode>,
);
