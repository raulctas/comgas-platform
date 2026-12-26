import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PhoneField } from 'components/phone-field';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { residenceOptions } from 'constants/countries';
import { withDialingCode } from 'constants/dialing-codes';
import type { Customer } from 'interfaces/people';
import { formatLanguage } from 'libs/format';
import { accountErrorKey } from 'pages/people';
import { type CustomerInput, useSaveCustomer } from 'queries/people';

import styles from '../managed-orders/managed-orders.module.css';

/** Los datos de la cuenta de un cliente; sin `customer`, lo da de alta y le envía la invitación. */
export const CustomerForm = ({
  customer,
  onClose,
  onSaved,
}: {
  customer?: Customer;
  onClose: () => void;
  onSaved: (name: string) => void;
}) => {
  const { t, i18n } = useTranslation();
  const save = useSaveCustomer(customer?.customerId);
  const [form, setForm] = useState({
    fullName: customer?.fullName ?? '',
    email: customer?.email ?? '',
    phone: customer ? withDialingCode(customer.phone, customer.countryId) : '',
    countryId: customer?.countryId ?? '',
    languageCode: customer?.languageCode ?? 'es',
  });
  const set = (field: keyof typeof form) => (event: { target: { value: string } }) =>
    setForm((current) => ({ ...current, [field]: event.target.value }));

  return (
    <form
      className={`${styles.changeForm} ${styles.personForm}`}
      onSubmit={(event) => {
        event.preventDefault();
        const fullName = form.fullName.trim();
        save.mutate(
          {
            ...form,
            languageCode: form.languageCode as CustomerInput['languageCode'],
            fullName,
            email: form.email.trim(),
            phone: form.phone || null,
          },
          { onSuccess: () => onSaved(fullName) },
        );
      }}
    >
      <TextField
        label={t('signupPage.fullName')}
        autoComplete="off"
        minLength={2}
        maxLength={120}
        required
        value={form.fullName}
        onChange={set('fullName')}
      />
      <TextField
        label={t('loginPage.email')}
        hint={t(customer ? 'customers.emailHint' : 'people.inviteHint')}
        type="email"
        autoComplete="off"
        maxLength={254}
        required
        value={form.email}
        onChange={set('email')}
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
        defaultCountry={form.countryId}
        value={form.phone}
        onChange={(phone) => setForm((current) => ({ ...current, phone }))}
      />
      <SelectField
        label={t('people.language')}
        required
        options={['es', 'en'].map((code) => ({
          value: code,
          label: formatLanguage(code, i18n.language),
        }))}
        value={form.languageCode}
        onChange={set('languageCode')}
      />
      {customer && customer.contracts.length > 0 && (
        <p className={styles.muted}>{t('customers.contractHint')}</p>
      )}
      {save.isError && <Alert variant="error">{t(accountErrorKey(save.error))}</Alert>}
      <div className={styles.actions}>
        <Button type="submit" isLoading={save.isPending}>
          {t(customer ? 'people.save' : 'people.invite')}
        </Button>
        <Button variant="ghost" disabled={save.isPending} onClick={onClose}>
          {t('people.cancel')}
        </Button>
      </div>
    </form>
  );
};
