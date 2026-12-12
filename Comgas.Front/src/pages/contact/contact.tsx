import { Clock, Mail, MessageSquareWarning } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';
import { ContentPage } from 'layouts/content-page';

import { ComplaintForm } from './complaint-form';
import { ContactForm } from './contact-form';
import styles from './contact.module.css';

/** Contacto, y quejas y sugerencias con número de contrato (#complaints). */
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

      <section id="complaints" aria-labelledby="contact-complaints" className={styles.panel}>
        <h2 id="contact-complaints">{t('contactPage.complaint.title')}</h2>
        <p className={styles.panelLead}>{t('contactPage.complaint.lead')}</p>
        <ComplaintForm />
      </section>
    </ContentPage>
  );
};
