import { createBrowserRouter, createRoutesFromElements } from 'react-router-dom';

import { routes } from './routes';

export const router = createBrowserRouter(createRoutesFromElements(routes), {
  future: { v7_relativeSplatPath: true },
});
