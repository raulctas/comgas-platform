import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';

import { COMPANY } from 'constants/company';

/**
 * Pone el título de la pestaña («<página> · COMGAS») y la descripción de la página
 * en el idioma activo. Sin página, el título general de la web (el de Inicio).
 * `page` llega ya traducido, así que cambia solo al cambiar de idioma.
 */
export const usePageTitle = (page?: string) => {
  const { t, i18n } = useTranslation();

  useEffect(() => {
    document.title = page ? `${page} · ${COMPANY.brandName}` : t('meta.title');
    document
      .querySelector('meta[name="description"]')
      ?.setAttribute('content', t('meta.description'));
  }, [page, t, i18n.language]);
};
