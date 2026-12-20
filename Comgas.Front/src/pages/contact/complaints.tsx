import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import { ContentPage } from 'layouts/content-page';

import { ComplaintForm } from './complaint-form';
import styles from './contact.module.css';

/** Quejas y sugerencias con número de contrato, en su propia página. */
export const Complaints = () => {
  const { t } = useTranslation();

  return (
    <ContentPage
      title={t('contactPage.complaint.title')}
      lead={t('contactPage.complaint.lead')}
      showContact={false}
    >
      <section aria-labelledby="complaints-form" className={styles.panel}>
        <h2 id="complaints-form">{t('contactPage.complaint.formTitle')}</h2>
        <ComplaintForm />
      </section>
      <p>
        {t('contactPage.complaint.otherQuestions')}{' '}
        <Link to={routes.contact}>{t('nav.items.contact')}</Link>.
      </p>
    </ContentPage>
  );
};
