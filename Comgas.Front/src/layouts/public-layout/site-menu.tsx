import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { ButtonLink } from 'components/button';
import { LanguageSelector } from 'components/language-selector';
import { MENU_SECTIONS } from 'constants/navigation';
import { routes } from 'constants/routes';

import styles from './site-menu.module.css';

interface SiteMenuProps {
  id: string;
}

/**
 * Menú desplegable con los siete apartados. En móvil incluye además el selector de
 * idioma y el botón Contratar, que en escritorio están en la cabecera (Comprar se ve siempre).
 */
export const SiteMenu = ({ id }: SiteMenuProps) => {
  const { t } = useTranslation();

  return (
    <div id={id} className={styles.panel}>
      <div className={styles.inner}>
        <div className={styles.mobileActions}>
          <ButtonLink to={routes.contract} variant="outline" fullWidth>
            {t('nav.contract')}
          </ButtonLink>
          <LanguageSelector />
        </div>

        <nav aria-label={t('nav.mainNavigation')}>
          <ul className={styles.sections}>
            {MENU_SECTIONS.map((section) => (
              <li key={section.id} className={styles.section}>
                <h2 className={styles.sectionTitle} id={`menu-${section.id}`}>
                  {t(`nav.sections.${section.id}`)}
                </h2>
                <ul className={styles.items} aria-labelledby={`menu-${section.id}`}>
                  {section.items.map((item) => (
                    <li key={item.id}>
                      <Link to={item.to} className={styles.item}>
                        {t(`nav.items.${item.id}`)}
                      </Link>
                    </li>
                  ))}
                </ul>
              </li>
            ))}
          </ul>
        </nav>
      </div>
    </div>
  );
};
