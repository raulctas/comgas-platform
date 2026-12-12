import { useTranslation } from 'react-i18next';

import { LanguageSelector } from 'components/language-selector';
import { usePageTitle } from 'hooks/use-page-title';

import styles from './home.module.css';

/**
 * Portada provisional: la portada real es la tarea F1-07. El selector de idioma
 * va aquí hasta que la cabecera (F1-06) lo recoja.
 */
export const Home = () => {
  const { t } = useTranslation();
  usePageTitle();

  return (
    <main className={styles.home}>
      <div className={styles.language}>
        <LanguageSelector />
      </div>
      <h1>{t('home.title')}</h1>
      <p>{t('home.text')}</p>
    </main>
  );
};
