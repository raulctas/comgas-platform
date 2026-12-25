import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';

import { COMPANY } from 'constants/company';

/**
 * Pone el título de la pestaña («<página> · Energy Comgas») y la descripción de la página
 * en el idioma activo. Sin página, el título general de la web (el de Inicio).
 * `page` llega ya traducido, así que cambia solo al cambiar de idioma. Con `null`
 * no toca nada (la página aún carga, o delega en otra que pone el suyo).
 */
export const usePageTitle = (page?: string | null) => {
  const { t, i18n } = useTranslation();

  useEffect(() => {
    if (page === null) {
      return;
    }
    document.title = page ? `${page} · ${COMPANY.brandName}` : t('meta.title');
    document
      .querySelector('meta[name="description"]')
      ?.setAttribute('content', t('meta.description'));
  }, [page, t, i18n.language]);
};
