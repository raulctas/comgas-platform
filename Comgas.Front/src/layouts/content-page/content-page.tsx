import { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Breadcrumbs } from 'components/breadcrumbs';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';

import styles from './content-page.module.css';

interface ContentPageProps {
  title: string;
  lead?: string;
  children: ReactNode;
  /** Pie con enlace a contacto (por defecto, sí). */
  showContact?: boolean;
}

/** Estructura de las páginas de contenido: migas, título, entradilla, secciones y contacto. */
export const ContentPage = ({ title, lead, children, showContact = true }: ContentPageProps) => {
  const { t } = useTranslation();
  usePageTitle(title);

  return (
    <div className={styles.page}>
      <Breadcrumbs items={[{ label: t('common.home'), to: routes.home }, { label: title }]} />
      <header className={styles.header}>
        <h1>{title}</h1>
        {lead && <p className={styles.lead}>{lead}</p>}
      </header>
      <div className={styles.body}>{children}</div>
      {showContact && (
        <aside className={styles.contact}>
          <h2>{t('contentPage.contactTitle')}</h2>
          <p>
            {t('contentPage.contactText')}{' '}
            <Link to={routes.contact}>{t('contentPage.contactLink')}</Link>.
          </p>
        </aside>
      )}
    </div>
  );
};
