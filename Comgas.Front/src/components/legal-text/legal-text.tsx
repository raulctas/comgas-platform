import { Fragment } from 'react';
import { useTranslation } from 'react-i18next';

import styles from './legal-text.module.css';
import { PENDING } from './pending';

/** Texto de un borrador legal con los datos pendientes marcados y anunciados como tales. */
export const LegalText = ({ text }: { text: string }) => {
  const { t } = useTranslation();
  const parts = text.split(PENDING);

  return (
    <>
      {parts.map((part, index) =>
        // split con un grupo deja el texto normal en las posiciones pares y los huecos en las impares.
        index % 2 === 1 ? (
          <mark key={index} className={styles.pending} title={t('legalDocument.pending')}>
            <span className="visually-hidden">
              {t('legalDocument.pendingLabel', { text: part })}
            </span>
            <span aria-hidden="true">{part}</span>
          </mark>
        ) : (
          <Fragment key={index}>{part}</Fragment>
        ),
      )}
    </>
  );
};
