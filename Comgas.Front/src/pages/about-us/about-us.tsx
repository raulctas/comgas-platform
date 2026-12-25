import { Quote } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ContentPage } from 'layouts/content-page';

import styles from './about-us.module.css';

/** Quiénes somos: misión y visión. */
export const AboutUs = () => {
  const { t } = useTranslation();

  return (
    <ContentPage title={t('aboutUsPage.title')} lead={t('aboutUsPage.lead')}>
      <div className={styles.statements}>
        {(['mission', 'vision'] as const).map((id) => (
          <figure key={id} className={styles.statement}>
            <Quote aria-hidden="true" size={28} className={styles.quote} />
            <figcaption>
              <h2>{t(`aboutUsPage.${id}Title`)}</h2>
            </figcaption>
            <blockquote>
              <p>{t(`aboutUsPage.${id}`)}</p>
            </blockquote>
          </figure>
        ))}
      </div>
    </ContentPage>
  );
};
