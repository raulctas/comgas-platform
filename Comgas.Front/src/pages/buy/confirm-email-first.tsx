import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { useCurrentUser, useResendEmailConfirmation } from 'queries/accounts';

import styles from './buy.module.css';

/**
 * Sin confirmar el correo no se puede comprar: se dice antes de empezar y no al pagar. Al volver
 * de abrir el enlace se vuelve a mirar solo; el botón es por si se abrió en otro dispositivo.
 */
export const ConfirmEmailFirst = ({ email }: { email: string }) => {
  const { t } = useTranslation();
  const user = useCurrentUser();
  const resend = useResendEmailConfirmation();
  const [isChecking, setIsChecking] = useState(false);
  const [isStillPending, setIsStillPending] = useState(false);

  const check = async () => {
    setIsChecking(true);
    setIsStillPending(false);
    const { data } = await user.refetch();
    // Confirmado, la compra ocupa el sitio de este aviso.
    setIsStillPending(!data?.isEmailConfirmed);
    setIsChecking(false);
  };

  return (
    <Alert variant="warning" title={t('buyPage.confirmEmail.title')}>
      <p>{t('accountPage.confirmEmail.lead', { email })}</p>
      <p>{t('buyPage.confirmEmail.text')}</p>
      {resend.isSuccess && <p>{t('accountPage.confirmEmail.sent')}</p>}
      {resend.isError && <p>{t('accountPage.confirmEmail.resendError')}</p>}
      {isStillPending && (
        <p>
          <strong>{t('buyPage.confirmEmail.stillPending')}</strong>
        </p>
      )}
      <div className={styles.confirmActions}>
        <Button isLoading={isChecking} onClick={() => void check()}>
          {t('buyPage.confirmEmail.check')}
        </Button>
        {!resend.isSuccess && (
          <Button variant="outline" isLoading={resend.isPending} onClick={() => resend.mutate()}>
            {t('accountPage.confirmEmail.resend')}
          </Button>
        )}
      </div>
    </Alert>
  );
};
