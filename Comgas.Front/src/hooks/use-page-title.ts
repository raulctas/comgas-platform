import { useEffect } from 'react';

import { COMPANY } from 'constants/company';

/** Título por defecto, el de `index.html` (el de Inicio). */
const DEFAULT_TITLE = document.title;

/** Pone el título de la pestaña: «<página> · COMGAS». Sin página, el de Inicio. */
export const usePageTitle = (page?: string) => {
  useEffect(() => {
    document.title = page ? `${page} · ${COMPANY.brandName}` : DEFAULT_TITLE;
  }, [page]);
};
