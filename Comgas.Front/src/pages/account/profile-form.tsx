import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { panelStyles } from 'components/panel';
import { SelectField } from 'components/select-field';
import { PhoneField } from 'components/phone-field';
import { TextField } from 'components/text-field';
import { residenceOptions } from 'constants/countries';
import { withDialingCode } from 'constants/dialing-codes';
import { formatLanguage } from 'libs/format';
import { CurrentUser, isStaff, useUpdateProfile, useUpdateStaffProfile } from 'queries/accounts';

/** Cada uno corrige sus datos; el equipo, solo el nombre y el idioma. El correo no: es con lo que entra. */
export const ProfileForm = ({ user, onClose }: { user: CurrentUser; onClose: () => void }) => {
  const { t, i18n } = useTranslation();
  const updateCustomer = useUpdateProfile();
  const updateStaff = useUpdateStaffProfile();
  const isStaffMember = isStaff(user);
  const update = isStaffMember ? updateStaff : updateCustomer;
  const [form, setForm] = useState({
    fullName: user.fullName,
    phone: withDialingCode(user.phone, user.countryId),
    countryId: user.countryId ?? '',
    languageCode: user.languageCode,
  });
  const set = (field: keyof typeof form) => (event: { target: { value: string } }) =>
    setForm((current) => ({ ...current, [field]: event.target.value }));

  return (
    <form
      className={panelStyles.form}
      onSubmit={(event) => {
        event.preventDefault();
        const fullName = form.fullName.trim();
        if (isStaffMember) {
          updateStaff.mutate({ fullName, languageCode: form.languageCode }, { onSuccess: onClose });
        } else {
          updateCustomer.mutate(
            { ...form, fullName, phone: form.phone || null },
            { onSuccess: onClose },
          );
        }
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
      {!isStaffMember && (
        <>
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
        </>
      )}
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
      <div className={panelStyles.actions}>
        <Button type="submit" isLoading={update.isPending}>
          {t('accountPage.details.save')}
        </Button>
        <Button variant="ghost" onClick={onClose} disabled={update.isPending}>
          {t('accountPage.details.cancel')}
        </Button>
      </div>
    </form>
  );
};
