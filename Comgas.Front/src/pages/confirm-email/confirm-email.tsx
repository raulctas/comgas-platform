import { useEffect, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { useConfirmEmail } from 'queries/accounts';

import styles from '../login/account-page.module.css';

/** /confirm-email?userId=&token=: el enlace de account.verify. Confirma al abrirlo, una sola vez. */
export const ConfirmEmail = () => {
  const { t } = useTranslation();
  usePageTitle(t('confirmEmailPage.title'));
  const [params] = useSearchParams();
  const userId = params.get('userId') ?? '';
  const token = params.get('token') ?? '';
  const confirm = useConfirmEmail();
  const sent = useRef(false);

  useEffect(() => {
    // El token es de un solo uso: StrictMode no debe enviarlo dos veces.
    if (sent.current || !userId || !token) return;
    sent.current = true;
    confirm.mutate({ userId, token });
  }, [confirm, userId, token]);

  const invalid = !userId || !token || confirm.isError;
  return (
    <div className={styles.page}>
      <h1>{t('confirmEmailPage.title')}</h1>
      {confirm.isSuccess ? (
        <Alert variant="success" title={t('confirmEmailPage.doneTitle')}>
          {t('confirmEmailPage.done')}{' '}
          <Link to={routes.account}>{t('confirmEmailPage.toAccount')}</Link>
        </Alert>
      ) : invalid ? (
        <Alert variant="error" title={t('resetPasswordPage.invalidTitle')}>
          {t('confirmEmailPage.invalid')}
        </Alert>
      ) : (
        <Spinner label={t('confirmEmailPage.checking')} />
      )}
    </div>
  );
};
