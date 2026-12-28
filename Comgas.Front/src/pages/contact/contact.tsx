import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { COMPANY } from 'constants/company';
import { routes } from 'constants/routes';
import { ContentPage } from 'layouts/content-page';

import { MessageForm } from './message-form';

/** Contacto: dudas sobre el servicio. Las quejas y sugerencias tienen su propia página. */
export const Contact = () => {
  const { t } = useTranslation();

  return (
    <ContentPage title={t('contactPage.title')} lead={t('contactPage.lead')} showContact={false}>
      <p>
        {t('contactPage.faq')} <Link to={routes.faq}>{t('nav.items.faq')}</Link>.
      </p>
      <MessageForm kind="contact" />
      <p>
        {t('contactPage.direct')}{' '}
        <a href={`mailto:${COMPANY.contactEmail}`}>{COMPANY.contactEmail}</a>.
      </p>
      <p>
        {t('contactPage.complaintLink')}{' '}
        <Link to={routes.complaints}>{t('contactPage.complaint.title')}</Link>.
      </p>
    </ContentPage>
  );
};
