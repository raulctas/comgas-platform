import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { GuardPhone } from 'components/guard-phone';
import { routes } from 'constants/routes';
import { ContentPage } from 'layouts/content-page';

import { EmailPanel } from './email-panel';

/** Contacto: dudas sobre el servicio. Las quejas y sugerencias tienen su propia página. */
export const Contact = () => {
  const { t } = useTranslation();

  return (
    <ContentPage title={t('contactPage.title')} lead={t('contactPage.lead')} showContact={false}>
      <GuardPhone />
      <p>
        {t('contactPage.faq')} <Link to={routes.faq}>{t('nav.items.faq')}</Link>.
      </p>
      <EmailPanel
        title={t('contactPage.messageTitle')}
        text={t('contactPage.messageLead')}
        subject={t('contactPage.subject')}
      />
      <p>
        {t('contactPage.complaintLink')}{' '}
        <Link to={routes.complaints}>{t('contactPage.complaint.title')}</Link>.
      </p>
    </ContentPage>
  );
};
