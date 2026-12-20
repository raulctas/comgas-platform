import { Clock, Mail, MessageSquareWarning } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import { ContentPage } from 'layouts/content-page';

import { ContactForm } from './contact-form';
import styles from './contact.module.css';

/** Contacto: dudas sobre el servicio. Las quejas y sugerencias tienen su propia página. */
export const Contact = () => {
  const { t } = useTranslation();

  return (
    <ContentPage title={t('contactPage.title')} lead={t('contactPage.lead')} showContact={false}>
      <ul className={styles.channels}>
        <li>
          <Mail aria-hidden="true" size={22} />
          <span>{t('contactPage.channels.pending')}</span>
        </li>
        <li>
          <Clock aria-hidden="true" size={22} />
          <span>{t('contactPage.channels.answer')}</span>
        </li>
        <li>
          <MessageSquareWarning aria-hidden="true" size={22} />
          <span>
            {t('contactPage.channels.faq')} <Link to={routes.faq}>{t('nav.items.faq')}</Link>.
          </span>
        </li>
      </ul>

      <section id="message" aria-labelledby="contact-message" className={styles.panel}>
        <h2 id="contact-message">{t('contactPage.messageTitle')}</h2>
        <p className={styles.panelLead}>{t('contactPage.messageLead')}</p>
        <ContactForm />
      </section>

      <p>
        {t('contactPage.complaintLink')}{' '}
        <Link to={routes.complaints}>{t('contactPage.complaint.title')}</Link>.
      </p>
    </ContentPage>
  );
};
