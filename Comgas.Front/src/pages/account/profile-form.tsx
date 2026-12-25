import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { residenceOptions } from 'constants/countries';
import { formatLanguage } from 'libs/format';
import { CurrentUser, useUpdateProfile } from 'queries/accounts';

import styles from './account.module.css';

/** El cliente corrige sus datos. El correo no: es con lo que entra y está confirmado. */
export const ProfileForm = ({ user, onClose }: { user: CurrentUser; onClose: () => void }) => {
  const { t, i18n } = useTranslation();
  const update = useUpdateProfile();
  const [form, setForm] = useState({
    fullName: user.fullName,
    phone: user.phone ?? '',
    countryId: user.countryId ?? '',
    languageCode: user.languageCode,
  });
  const set = (field: keyof typeof form) => (event: { target: { value: string } }) =>
    setForm((current) => ({ ...current, [field]: event.target.value }));

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        update.mutate(
          { ...form, fullName: form.fullName.trim(), phone: form.phone.trim() || null },
          { onSuccess: onClose },
        );
      }}
    >
      <TextField
        label={t('accountPage.details.name')}
        autoComplete="name"
        minLength={2}
        maxLength={120}
        required
        value={form.fullName}
        onChange={set('fullName')}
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
        options={residenceOptions(i18n.language)}
        value={form.countryId}
        onChange={set('countryId')}
      />
      <SelectField
        label={t('accountPage.details.language')}
        hint={t('accountPage.details.languageHint')}
        required
        options={['es', 'en'].map((code) => ({
          value: code,
          label: formatLanguage(code, i18n.language),
        }))}
        value={form.languageCode}
        onChange={set('languageCode')}
      />
      {update.isError && <Alert variant="error">{t('accountPage.details.saveError')}</Alert>}
      <div className={styles.actions}>
        <Button type="submit" isLoading={update.isPending}>
          {t('accountPage.details.save')}
        </Button>
        <Button variant="outline" onClick={onClose} disabled={update.isPending}>
          {t('accountPage.details.cancel')}
        </Button>
      </div>
    </form>
  );
};
