import { useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { PhoneField } from 'components/phone-field';
import { PasswordField } from 'components/password-field';
import { TextField } from 'components/text-field';
import { residenceOptions } from 'constants/countries';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { ApiError } from 'libs/api/api-error';
import { safeNext, withNext } from 'libs/next-path';
import { useRegisterCustomer } from 'queries/accounts';

import styles from '../login/account-page.module.css';

/**
 * /signup: alta de cliente. La API deja la sesión iniciada y envía el enlace para confirmar el
 * correo. Después sigue donde estaba (?next=, la compra o el contrato) o va a Mi cuenta.
 */
export const Signup = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('signupPage.title'));
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const next = safeNext(searchParams.get('next'));
  const loginPath = withNext(routes.login, next);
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
              phone: form.phone || null,
              countryId: form.countryId,
              languageCode: i18n.language.startsWith('en') ? 'en' : 'es',
              acceptsTerms: true,
            },
            { onSuccess: () => navigate(next ?? routes.account, { replace: true }) },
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
        <PasswordField
          label={t('loginPage.password')}
          hint={t('resetPasswordPage.passwordHint')}
          autoComplete="new-password"
          minLength={12}
          maxLength={128}
          required
          value={form.password}
          onChange={set('password')}
        />
        <SelectField
          label={t('signupPage.country')}
          placeholder={t('buyPage.payer.countryPlaceholder')}
          required
          options={residenceOptions(i18n.language)}
          value={form.countryId}
          onChange={set('countryId')}
        />
        <PhoneField
          label={t('signupPage.phone')}
          hint={t('signupPage.optional')}
          autoComplete="tel"
          defaultCountry={form.countryId}
          value={form.phone}
          onChange={(phone) => setForm((current) => ({ ...current, phone }))}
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
                {t('signupPage.duplicate')} <Link to={loginPath}>{t('loginPage.submit')}</Link>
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
        {t('signupPage.haveAccount')} <Link to={loginPath}>{t('loginPage.submit')}</Link>
      </p>
    </div>
  );
};
