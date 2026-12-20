import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import { TwoFactorSetup, useConfigureTwoFactor } from 'queries/accounts';

import styles from './account.module.css';

/** Activar el doble factor: clave para la app de autenticación y código de prueba. */
export const TwoFactorSetupCard = () => {
  const { t } = useTranslation();
  const configure = useConfigureTwoFactor();
  const [code, setCode] = useState('');
  // La clave se guarda aparte: un código equivocado no debe obligar a generar otra.
  const [setup, setSetup] = useState<TwoFactorSetup>();

  return (
    <section className={styles.card}>
      <h2>{t('accountPage.twoFactor.title')}</h2>
      <p>{t('accountPage.twoFactor.lead')}</p>
      {!setup ? (
        <>
          <Button
            onClick={() =>
              configure.mutate(undefined, { onSuccess: (result) => setSetup(result.setup) })
            }
            isLoading={configure.isPending}
          >
            {t('accountPage.twoFactor.start')}
          </Button>
          {configure.isError && (
            <Alert variant="error" title={t('loginPage.errorTitle')}>
              {t('accountPage.twoFactor.startError')}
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
            {t('accountPage.twoFactor.key')}: <code>{setup.secret}</code>
          </p>
          <p>
            <a href={setup.provisioningUri}>{t('accountPage.twoFactor.openApp')}</a>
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
            {t('accountPage.twoFactor.enable')}
          </Button>
        </form>
      )}
    </section>
  );
};
