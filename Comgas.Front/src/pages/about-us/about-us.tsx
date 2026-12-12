import { Building2, Quote, Truck } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { useContent } from 'hooks/use-content';
import { ContentPage } from 'layouts/content-page';

import styles from './about-us.module.css';

interface CompanyText {
  role: string;
  name: string;
  motto?: string;
  text: string[];
}

/** Quiénes somos: el vendedor (ENERGY & COMGAS SRL) y el prestador (COMGAS SURL), con misión y visión. */
export const AboutUs = () => {
  const { t } = useTranslation();
  const content = useContent();
  const companies = [
    { id: 'seller', Icon: Building2, ...content<CompanyText>('aboutUsPage.seller') },
    { id: 'provider', Icon: Truck, ...content<CompanyText>('aboutUsPage.provider') },
  ];

  return (
    <ContentPage title={t('aboutUsPage.title')} lead={t('aboutUsPage.lead')}>
      <div className={styles.companies}>
        {companies.map(({ id, Icon, role, name, motto, text }) => (
          <section key={id} aria-labelledby={`about-${id}`} className={styles.company}>
            <Icon aria-hidden="true" size={32} className={styles.icon} />
            <p className={styles.role}>{role}</p>
            <h2 id={`about-${id}`}>{name}</h2>
            {motto && <p className={styles.motto}>{motto}</p>}
            {text.map((paragraph) => (
              <p key={paragraph}>{paragraph}</p>
            ))}
          </section>
        ))}
      </div>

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
