import { useTranslation } from 'react-i18next';

/**
 * Lee un bloque de los ficheros de traducción como objeto (listas y secciones de
 * las páginas de contenido). El tipo lo da quien lo usa.
 */
export const useContent = () => {
  const { t } = useTranslation();
  return <T>(key: string) => t(key, { returnObjects: true }) as T;
};
