import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import emblem from 'src/assets/brand/emblem.webp';
import { routes } from 'constants/routes';

import styles from './brand-logo.module.css';

interface BrandLogoProps {
  /** `dark`: sobre fondo azul marino (cabecera y pie). */
  tone?: 'light' | 'dark';
  /** En pantallas muy estrechas, solo el emblema (la cabecera pública no da para más). */
  compact?: boolean;
}

/**
 * Emblema del logotipo del cliente y nombre de la marca. El logotipo es provisional
 * (llegará uno nuevo con los mismos colores). Enlaza a la portada.
 */
export const BrandLogo = ({ tone = 'light', compact = false }: BrandLogoProps) => {
  const { t } = useTranslation();

  return (
    <Link
      to={routes.home}
      className={`${styles.logo} ${styles[tone]} ${compact ? styles.compact : ''}`}
    >
      <img className={styles.mark} src={emblem} width={40} height={40} alt="" />
      <span className={styles.name}>{t('common.brandName')}</span>
      <span className="visually-hidden">{t('common.homeLink')}</span>
    </Link>
  );
};
