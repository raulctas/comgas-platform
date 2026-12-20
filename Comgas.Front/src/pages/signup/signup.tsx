import { useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { countryOptions } from 'constants/countries';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { useRegisterCustomer } from 'queries/accounts';

import styles from '../login/account-page.module.css';

/** /signup: alta de cliente. La API deja la sesión iniciada y envía el enlace para confirmar el correo. */
export const Signup = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('signupPage.title'));
  const navigate = useNavigate();
  const register = useRegisterCustomer();
  const [form, setForm] = useState({
    fullName: '',
    email: '',
    password: '',
    phone: '',
    countryId: '',
  });
  const [acceptsTerms, setAcceptsTerms] = useState(false);
  const set = (field: keyof typeof form) => (event: { target: { value: string } }) =>
    setForm((current) => ({ ...current, [field]: event.target.value }));
  const isDuplicate = register.error ? ApiError.from(register.error).status === 409 : false;

  return (
    <div className={styles.page}>
      <h1>{t('signupPage.title')}</h1>
      <p className={styles.lead}>{t('signupPage.lead')}</p>
      <form
        className={styles.detail}
        onSubmit={(event) => {
          event.preventDefault();
          register.mutate(
            {
              fullName: form.fullName.trim(),
              email: form.email.trim(),
              password: form.password,
              phone: form.phone.trim() || null,
              countryId: form.countryId,
              languageCode: i18n.language.startsWith('en') ? 'en' : 'es',
              acceptsTerms: true,
            },
            { onSuccess: () => navigate(routes.account, { replace: true }) },
          );
        }}
      >
        <TextField
          label={t('signupPage.fullName')}
          autoComplete="name"
          minLength={2}
          maxLength={120}
          required
          value={form.fullName}
          onChange={set('fullName')}
        />
        <TextField
          label={t('loginPage.email')}
          type="email"
          autoComplete="email"
          maxLength={254}
          required
          value={form.email}
          onChange={set('email')}
        />
        <TextField
          label={t('loginPage.password')}
          hint={t('resetPasswordPage.passwordHint')}
          type="password"
          autoComplete="new-password"
          minLength={12}
          maxLength={128}
          required
          value={form.password}
          onChange={set('password')}
        />
        <TextField
          label={t('signupPage.phone')}
          hint={t('signupPage.optional')}
          type="tel"
          autoComplete="tel"
          maxLength={30}
          value={form.phone}
          onChange={set('phone')}
        />
        <SelectField
          label={t('signupPage.country')}
          placeholder={t('buyPage.payer.countryPlaceholder')}
          required
          options={countryOptions(i18n.language)}
          value={form.countryId}
          onChange={set('countryId')}
        />
        <CheckboxField
          label={
            <Trans
              i18nKey="signupPage.acceptsTerms"
              components={{
                terms: <Link to={routes.terms} />,
                privacy: <Link to={routes.privacy} />,
              }}
            />
          }
          required
          checked={acceptsTerms}
          onChange={(event) => setAcceptsTerms(event.target.checked)}
        />
        {register.isError && (
          <Alert variant="error" title={t('signupPage.errorTitle')}>
            {isDuplicate ? (
              <>
                {t('signupPage.duplicate')} <Link to={routes.login}>{t('loginPage.submit')}</Link>
              </>
            ) : (
              t('loginPage.error.generic')
            )}
          </Alert>
        )}
        <Button type="submit" size="lg" isLoading={register.isPending}>
          {t('signupPage.submit')}
        </Button>
      </form>
      <p className={styles.secondaryLink}>
        {t('signupPage.haveAccount')} <Link to={routes.login}>{t('loginPage.submit')}</Link>
      </p>
    </div>
  );
};
