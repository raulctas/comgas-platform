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
  /** `lg`: más grande, donde el logotipo es el protagonista (página de acceso). */
  size?: 'md' | 'lg';
  /** Destino; por defecto, la portada. */
  to?: string;
}

/**
 * Emblema del logotipo del cliente y nombre de la marca. El logotipo es provisional
 * (llegará uno nuevo con los mismos colores). Enlaza a la portada o al inicio de cada usuario.
 */
export const BrandLogo = ({
  tone = 'light',
  compact = false,
  size = 'md',
  to = routes.home,
}: BrandLogoProps) => {
  const { t } = useTranslation();

  return (
    <Link
      to={to}
      className={`${styles.logo} ${styles[tone]} ${size === 'lg' ? styles.large : ''} ${compact ? styles.compact : ''}`}
    >
      <img
        className={styles.mark}
        src={emblem}
        width={size === 'lg' ? 96 : 40}
        height={size === 'lg' ? 96 : 40}
        alt=""
      />
      <span className={styles.name}>{t('common.brandName')}</span>
      <span className="visually-hidden">{t('common.homeLink')}</span>
    </Link>
  );
};
