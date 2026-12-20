import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Navigate } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { TwoFactorSetup, useConfigureTwoFactor, useCurrentUser, useLogout } from 'queries/accounts';

import styles from '../login/account-page.module.css';

/**
 * /admin: entrada del panel. Sin sesión, al acceso; sin doble factor, su configuración
 * (clave para la app de autenticación y código de prueba). Las pantallas del panel llegan con F2-19.
 */
export const Admin = () => {
  const { t } = useTranslation();
  usePageTitle(t('adminPage.title'));
  const user = useCurrentUser();
  const configure = useConfigureTwoFactor();
  const logout = useLogout();
  const [code, setCode] = useState('');
  // La clave se guarda aparte: un código equivocado no debe obligar a generar otra.
  const [setup, setSetup] = useState<TwoFactorSetup>();

  if (user.isPending) {
    return null;
  }

  if (!user.data || user.data.role === 'Customer') {
    return <Navigate to={routes.login} replace />;
  }

  return (
    <div className={styles.page}>
      <h1>{t('adminPage.title')}</h1>
      <p className={styles.lead}>{t('adminPage.hello', { name: user.data.fullName })}</p>
      {user.data.twoFactorSetupRequired && (
        <section className={styles.detail}>
          <h2>{t('adminPage.twoFactor.title')}</h2>
          <p>{t('adminPage.twoFactor.lead')}</p>
          {!setup ? (
            <>
              <Button
                onClick={() =>
                  configure.mutate(undefined, { onSuccess: (result) => setSetup(result.setup) })
                }
                isLoading={configure.isPending}
              >
                {t('adminPage.twoFactor.start')}
              </Button>
              {configure.isError && (
                <Alert variant="error" title={t('loginPage.errorTitle')}>
                  {t('adminPage.twoFactor.startError')}
                </Alert>
              )}
            </>
          ) : (
            <form
              onSubmit={(event) => {
                event.preventDefault();
                configure.mutate(code);
              }}
            >
              <p>
                {t('adminPage.twoFactor.key')}: <code>{setup.secret}</code>
              </p>
              <p>
                <a href={setup.provisioningUri}>{t('adminPage.twoFactor.openApp')}</a>
              </p>
              <TextField
                label={t('loginPage.code')}
                inputMode="numeric"
                pattern="[0-9]{6}"
                required
                value={code}
                onChange={(event) => setCode(event.target.value)}
              />
              {configure.isError && (
                <Alert variant="error" title={t('loginPage.errorTitle')}>
                  {t('loginPage.error.InvalidTwoFactorCode')}
                </Alert>
              )}
              <Button type="submit" isLoading={configure.isPending}>
                {t('adminPage.twoFactor.enable')}
              </Button>
            </form>
          )}
        </section>
      )}
      <Button variant="outline" onClick={() => logout.mutate()} isLoading={logout.isPending}>
        {t('adminPage.logout')}
      </Button>
    </div>
  );
};
