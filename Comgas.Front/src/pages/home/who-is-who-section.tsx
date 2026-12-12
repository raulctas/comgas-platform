import { Building2, Truck } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { LEGAL_ENTITIES } from 'data/legal-entities';

import styles from './home.module.css';

export const WhoIsWhoSection = () => {
  const { t } = useTranslation();
  const companies = [
    { id: 'seller', Icon: Building2, legalName: LEGAL_ENTITIES.seller.legalName },
    { id: 'provider', Icon: Truck, legalName: LEGAL_ENTITIES.deliveryProvider.legalName },
  ] as const;

  return (
    <section className={`${styles.section} ${styles.tinted}`} aria-labelledby="home-who">
      <div className={styles.container}>
        <header className={styles.sectionHeader}>
          <p className={styles.eyebrow}>{t('home.whoIsWho.eyebrow')}</p>
          <h2 id="home-who">{t('home.whoIsWho.title')}</h2>
          <p className={styles.sectionLead}>{t('home.whoIsWho.lead')}</p>
        </header>

        <ul className={styles.companies}>
          {companies.map(({ id, Icon, legalName }) => (
            <li key={id} className={styles.company}>
              <Icon aria-hidden="true" size={28} className={styles.companyIcon} />
              <p className={styles.companyRole}>{t(`home.whoIsWho.${id}.role`)}</p>
              <h3 className={styles.companyName}>{legalName}</h3>
              <p className={styles.companyCountry}>{t(`home.whoIsWho.${id}.country`)}</p>
              <p>{t(`home.whoIsWho.${id}.text`)}</p>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
};
