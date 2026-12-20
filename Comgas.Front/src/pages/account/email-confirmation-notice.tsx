import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { useResendEmailConfirmation } from 'queries/accounts';

/** Cliente con el correo sin confirmar: aviso y botón para recibir un enlace nuevo. */
export const EmailConfirmationNotice = ({ email }: { email: string }) => {
  const { t } = useTranslation();
  const resend = useResendEmailConfirmation();

  return (
    <Alert
      variant="warning"
      title={t('accountPage.confirmEmail.title')}
      action={
        !resend.isSuccess && (
          <Button variant="secondary" isLoading={resend.isPending} onClick={() => resend.mutate()}>
            {t('accountPage.confirmEmail.resend')}
          </Button>
        )
      }
    >
      {t('accountPage.confirmEmail.lead', { email })}
      {resend.isSuccess && <> {t('accountPage.confirmEmail.sent')}</>}
      {resend.isError && <> {t('accountPage.confirmEmail.resendError')}</>}
    </Alert>
  );
};
