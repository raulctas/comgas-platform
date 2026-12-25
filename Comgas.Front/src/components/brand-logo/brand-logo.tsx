import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import logoColor from 'src/assets/brand/logo-color.svg';
import logoNegative from 'src/assets/brand/logo-header.svg';
import symbolNegative from 'src/assets/brand/logo-symbol.svg';
import { COMPANY } from 'constants/company';
import { routes } from 'constants/routes';

import styles from './brand-logo.module.css';

interface BrandLogoProps {
  /** `dark`: en negativo, sobre fondo azul (cabecera y pie). */
  tone?: 'light' | 'dark';
  /** En el móvil, solo el símbolo: en la cabecera pública no cabe el logo entero. */
  compact?: boolean;
  /** `lg`: más grande, donde el logo es el protagonista (página de acceso). */
  size?: 'md' | 'lg';
  /** Destino; por defecto, la portada. */
  to?: string;
}

/** El logo (docs/diseno.md), que enlaza a la portada o al inicio de cada usuario. */
export const BrandLogo = ({
  tone = 'light',
  compact = false,
  size = 'md',
  to = routes.home,
}: BrandLogoProps) => {
  const { t } = useTranslation();

  return (
    <Link to={to} className={styles.logo}>
      <picture>
        {compact && (
          <source media="(width < 480px)" srcSet={symbolNegative} width={40} height={40} />
        )}
        <img
          src={tone === 'dark' ? logoNegative : logoColor}
          width={size === 'lg' ? 247 : 123}
          height={size === 'lg' ? 80 : 40}
          alt={COMPANY.brandName}
        />
      </picture>
      <span className="visually-hidden"> {t('common.homeLink')}</span>
    </Link>
  );
};
