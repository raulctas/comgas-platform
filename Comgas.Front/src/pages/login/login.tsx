import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { isStaff, useLogin } from 'queries/accounts';

import styles from './account-page.module.css';

const LOGIN_ERRORS = [
  'InvalidCredentials',
  'AccountLocked',
  'TwoFactorCodeRequired',
  'InvalidTwoFactorCode',
];

/** Solo rutas de la propia web (/buy), nunca otra dirección (//otro.sitio o https://…). */
const safeNext = (next: string | null) =>
  next && next.startsWith('/') && !next.startsWith('//') ? next : null;

/** /login: acceso (pagadores con cuenta y gestores, con el código del doble factor). */
export const Login = () => {
  const { t } = useTranslation();
  usePageTitle(t('loginPage.title'));
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const next = safeNext(searchParams.get('next'));
  const login = useLogin();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [code, setCode] = useState('');
  const errorCode = login.error ? ApiError.from(login.error).code ?? 'generic' : null;
  const askCode =
    code !== '' || errorCode === 'TwoFactorCodeRequired' || errorCode === 'InvalidTwoFactorCode';

  return (
    <div className={styles.page}>
      <h1>{t('loginPage.title')}</h1>
      <p className={styles.lead}>{t('loginPage.lead')}</p>
      <form
        className={styles.detail}
        onSubmit={(event) => {
          event.preventDefault();
          login.mutate(
            { email: email.trim(), password, twoFactorCode: code || undefined },
            {
              // Un cliente vuelve a donde venía (?next=) o a la portada; un gestor o un
              // administrador va a su inicio, y si le falta el doble factor, a activarlo.
              onSuccess: (user) => {
                const home = isStaff(user) ? routes.accountDashboard : next ?? routes.home;
                navigate(user.twoFactorSetupRequired ? routes.account : home, { replace: true });
              },
            },
          );
        }}
      >
        <TextField
          label={t('loginPage.email')}
          type="email"
          autoComplete="username"
          required
          value={email}
          onChange={(event) => setEmail(event.target.value)}
        />
        <TextField
          label={t('loginPage.password')}
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(event) => setPassword(event.target.value)}
        />
        {askCode && (
          <TextField
            label={t('loginPage.code')}
            inputMode="numeric"
            autoComplete="one-time-code"
            pattern="[0-9]{6}"
            value={code}
            onChange={(event) => setCode(event.target.value)}
          />
        )}
        {errorCode && errorCode !== 'TwoFactorCodeRequired' && (
          <Alert variant="error" title={t('loginPage.errorTitle')}>
            {t(`loginPage.error.${LOGIN_ERRORS.includes(errorCode) ? errorCode : 'generic'}`)}
          </Alert>
        )}
        <Button type="submit" size="lg" isLoading={login.isPending}>
          {t('loginPage.submit')}
        </Button>
      </form>
      <Link to={routes.resetPassword} className={styles.secondaryLink}>
        {t('loginPage.forgot')}
      </Link>
      <p className={styles.secondaryLink}>
        {t('loginPage.noAccount')} <Link to={routes.signup}>{t('loginPage.signup')}</Link>
      </p>
    </div>
  );
};
