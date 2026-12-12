import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';

import styles from './brand-logo.module.css';

interface BrandLogoProps {
  /** `dark`: sobre fondo azul marino (cabecera y pie). */
  tone?: 'light' | 'dark';
}

/**
 * Marca provisional (letra y nombre) hasta tener el logotipo vectorial del cliente.
 * Enlaza a la portada.
 */
export const BrandLogo = ({ tone = 'light' }: BrandLogoProps) => {
  const { t } = useTranslation();

  return (
    <Link to={routes.home} className={`${styles.logo} ${styles[tone]}`}>
      <span className={styles.mark} aria-hidden="true">
        C
      </span>
      <span className={styles.name}>{t('common.brandName')}</span>
      <span className="visually-hidden">{t('common.homeLink')}</span>
    </Link>
  );
};
