import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PasswordField } from 'components/password-field';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { useRequestPasswordReset, useResetPassword } from 'queries/accounts';

import styles from '../login/account-page.module.css';

/**
 * /reset-password: sin token, pide el enlace por correo; con ?email=&token= (enlace de
 * account.reset o de la invitación staff.invite, con &invite=1), crea la contraseña.
 */
export const ResetPassword = () => {
  const { t } = useTranslation();
  const [params] = useSearchParams();
  const token = params.get('token') ?? '';
  const isInvite = params.get('invite') === '1';
  usePageTitle(t(isInvite ? 'resetPasswordPage.inviteTitle' : 'resetPasswordPage.title'));
  const [email, setEmail] = useState(params.get('email') ?? '');
  const [password, setPassword] = useState('');
  const request = useRequestPasswordReset();
  const reset = useResetPassword();

  if (!token) {
    return (
      <div className={styles.page}>
        <h1>{t('resetPasswordPage.title')}</h1>
        {request.isSuccess ? (
          <Alert variant="success" title={t('resetPasswordPage.sentTitle')}>
            {t('resetPasswordPage.sent')}
          </Alert>
        ) : (
          <form
            className={styles.detail}
            onSubmit={(event) => {
              event.preventDefault();
              request.mutate(email.trim());
            }}
          >
            <TextField
              label={t('loginPage.email')}
              type="email"
              required
              value={email}
              onChange={(event) => setEmail(event.target.value)}
            />
            <Button type="submit" size="lg" isLoading={request.isPending}>
              {t('resetPasswordPage.request')}
            </Button>
          </form>
        )}
        <Link to={routes.login} className={styles.secondaryLink}>
          {t('resetPasswordPage.backToLogin')}
        </Link>
      </div>
    );
  }

  return (
    <div className={styles.page}>
      <h1>{t(isInvite ? 'resetPasswordPage.inviteTitle' : 'resetPasswordPage.title')}</h1>
      {reset.isSuccess ? (
        <Alert variant="success" title={t('resetPasswordPage.doneTitle')}>
          {t(isInvite ? 'resetPasswordPage.doneInvite' : 'resetPasswordPage.done')}{' '}
          <Link to={routes.login}>{t('loginPage.submit')}</Link>
        </Alert>
      ) : (
        <form
          className={styles.detail}
          onSubmit={(event) => {
            event.preventDefault();
            reset.mutate({ email: email.trim(), token, password });
          }}
        >
          <TextField label={t('loginPage.email')} type="email" required value={email} readOnly />
          <PasswordField
            label={t('resetPasswordPage.password')}
            hint={t('resetPasswordPage.passwordHint')}
            autoComplete="new-password"
            minLength={12}
            required
            value={password}
            onChange={(event) => setPassword(event.target.value)}
          />
          {reset.isError && (
            <Alert variant="error" title={t('resetPasswordPage.invalidTitle')}>
              {t('resetPasswordPage.invalid')}
            </Alert>
          )}
          <Button type="submit" size="lg" isLoading={reset.isPending}>
            {t('resetPasswordPage.save')}
          </Button>
        </form>
      )}
    </div>
  );
};
