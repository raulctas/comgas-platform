import { Mail } from 'lucide-react';
import { useId } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { ButtonLink } from 'components/button';
import { COMPANY } from 'constants/company';
import { routes } from 'constants/routes';

import styles from './contact.module.css';

interface EmailPanelProps {
  title: string;
  text: string;
  subject: string;
  /** Texto con el que se abre el correo. */
  body?: string;
}

/** Atención al cliente por correo: abre el programa de correo y deja la dirección a la vista. */
export const EmailPanel = ({ title, text, subject, body }: EmailPanelProps) => {
  const { t } = useTranslation();
  const titleId = useId();
  const address = `mailto:${COMPANY.contactEmail}`;
  // encodeURIComponent y no URLSearchParams: los programas de correo no leen «+» como espacio.
  const query = [`subject=${encodeURIComponent(subject)}`];
  if (body) {
    // En un correo, los saltos de línea son CRLF.
    query.push(`body=${encodeURIComponent(body.replace(/\n/g, '\r\n'))}`);
  }

  return (
    <section aria-labelledby={titleId} className={styles.panel}>
      <h2 id={titleId}>{title}</h2>
      <p>{text}</p>
      <a href={address} className={styles.address}>
        {COMPANY.contactEmail}
      </a>
      <div>
        <ButtonLink
          to={`${address}?${query.join('&')}`}
          size="lg"
          iconStart={<Mail aria-hidden="true" size={18} />}
        >
          {t('contactPage.write')}
        </ButtonLink>
      </div>
      <p className={styles.note}>{t('contactPage.noApp')}</p>
      <p className={styles.note}>
        <Trans
          i18nKey="contactPage.privacy"
          components={{ privacy: <Link to={routes.privacy} /> }}
        />
      </p>
    </section>
  );
};
