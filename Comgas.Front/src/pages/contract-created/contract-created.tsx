import { CircleCheck, Mail } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Navigate, useLocation } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { ContractCreatedState } from 'pages/contract';

import styles from './contract-created.module.css';

/** Formato del número de contrato; en la demostración se muestra en lugar de uno real. */
const SAMPLE_CONTRACT_NUMBER = 'CG-AAAA-NNNNNN-D';

/**
 * Contrato creado. En la demostración no hay número real: se explica qué se verá y
 * qué llegará por correo. Sin datos del formulario (recarga o enlace directo), vuelve a /contract.
 */
export const ContractCreated = () => {
  const { t } = useTranslation();
  usePageTitle(t('contractCreatedPage.title'));
  const state = useLocation().state as ContractCreatedState | null;

  if (!state) {
    return <Navigate to={routes.contract} replace />;
  }

  return (
    <div className={styles.page}>
      <CircleCheck aria-hidden="true" size={56} className={styles.icon} />
      <h1>{t('contractCreatedPage.title')}</h1>

      <Alert variant="info" title={t('contractCreatedPage.demoTitle')}>
        {t('contractCreatedPage.demoText')}
      </Alert>

      <dl className={styles.card}>
        <div className={styles.number}>
          <dt>{t('contractCreatedPage.number')}</dt>
          <dd>
            <span className={styles.sample}>{SAMPLE_CONTRACT_NUMBER}</span>
            <span className={styles.note}>{t('contractCreatedPage.numberNote')}</span>
          </dd>
        </div>
        <div>
          <dt>{t('contractCreatedPage.holder')}</dt>
          <dd>{state.holderMaskedName}</dd>
        </div>
        <div>
          <dt>{t('contractCreatedPage.municipality')}</dt>
          <dd>{state.municipalityName}</dd>
        </div>
      </dl>

      <p className={styles.mail}>
        <Mail aria-hidden="true" size={20} />
        <span>{t('contractCreatedPage.mail', { email: state.email })}</span>
      </p>

      <div className={styles.ctas}>
        <ButtonLink to={routes.buy} size="lg">
          {t('contractCreatedPage.buy')}
        </ButtonLink>
        <ButtonLink to={routes.home} size="lg" variant="outline">
          {t('common.homeLink')}
        </ButtonLink>
      </div>
    </div>
  );
};
