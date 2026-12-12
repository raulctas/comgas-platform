import { useTranslation } from 'react-i18next';

import { usePageTitle } from 'hooks/use-page-title';

import styles from './home.module.css';

/** Portada provisional: la portada real es la tarea F1-07. */
export const Home = () => {
  const { t } = useTranslation();
  usePageTitle();

  return (
    <main className={styles.home}>
      <h1>{t('home.title')}</h1>
      <p>{t('home.text')}</p>
    </main>
  );
};
