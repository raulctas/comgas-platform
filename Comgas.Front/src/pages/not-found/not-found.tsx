import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';

import styles from './not-found.module.css';

export const NotFound = () => {
  const { t } = useTranslation();
  usePageTitle(t('notFound.title'));

  return (
    <main className={styles.notFound}>
      <h1>{t('notFound.title')}</h1>
      <p>{t('notFound.text')}</p>
      <Link to={routes.home}>{t('common.homeLink')}</Link>
    </main>
  );
};
