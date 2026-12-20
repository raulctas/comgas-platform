import { Cylinder, MapPin, RefreshCw, Wrench } from 'lucide-react';
import { Suspense } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, Outlet } from 'react-router-dom';

import { BrandLogo } from 'components/brand-logo';
import { LanguageSelector } from 'components/language-selector';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';

import styles from './account-layout.module.css';

const BENEFITS = [
  { key: 'newCylinder', Icon: Cylinder },
  { key: 'refill', Icon: RefreshCw },
  { key: 'installationModule', Icon: Wrench },
  { key: 'pickup', Icon: MapPin },
] as const;

/**
 * Páginas de acceso (/login y /reset-password), con la forma habitual de una página de
 * inicio de sesión: la marca centrada arriba y, en escritorio, los servicios de la web a la
 * izquierda y el formulario a la derecha. Sin la cabecera ni el pie de la web pública.
 */
export const AccountLayout = () => {
  const { t } = useTranslation();
  const year = new Date().getFullYear();

  return (
    <div className={styles.layout}>
      <header className={styles.header}>
        <BrandLogo size="lg" />
      </header>
      <main className={styles.main}>
        <aside className={styles.benefits} aria-label={t('accountLayout.benefitsLabel')}>
          <ul>
            {BENEFITS.map(({ key, Icon }) => (
              <li key={key} className={styles.benefit}>
                <Icon className={styles.benefitIcon} aria-hidden="true" strokeWidth={1.5} />
                <div>
                  <h2>{t(`accountLayout.benefits.${key}.title`)}</h2>
                  <p>{t(`accountLayout.benefits.${key}.text`)}</p>
                </div>
              </li>
            ))}
          </ul>
        </aside>
        <div className={styles.form}>
          <Suspense fallback={<Spinner size="lg" label={t('common.loading')} />}>
            <Outlet />
          </Suspense>
          <Link to={routes.home} className={styles.back}>
            <span aria-hidden="true">←</span> {t('accountLayout.backToSite')}
          </Link>
        </div>
      </main>
      <footer className={styles.footer}>
        <span>{t('footer.copyright', { year })}</span>
        <Link to={routes.privacy}>{t('nav.items.privacy')}</Link>
        <Link to={routes.terms}>{t('nav.items.terms')}</Link>
        <LanguageSelector />
      </footer>
    </div>
  );
};
