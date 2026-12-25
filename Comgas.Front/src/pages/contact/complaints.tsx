import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import { ContentPage } from 'layouts/content-page';

import { EmailPanel } from './email-panel';

/** Quejas y sugerencias, en su propia página. */
export const Complaints = () => {
  const { t } = useTranslation();

  return (
    <ContentPage
      title={t('contactPage.complaint.title')}
      lead={t('contactPage.complaint.lead')}
      showContact={false}
    >
      <EmailPanel
        title={t('contactPage.complaint.formTitle')}
        text={t('contactPage.complaint.text')}
        subject={t('contactPage.complaint.subject')}
        body={t('contactPage.complaint.body')}
      />
      <p>
        {t('contactPage.complaint.otherQuestions')}{' '}
        <Link to={routes.contact}>{t('nav.items.contact')}</Link>.
      </p>
    </ContentPage>
  );
};
