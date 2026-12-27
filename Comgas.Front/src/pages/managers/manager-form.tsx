import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import type { Manager, StaffRole } from 'interfaces/people';
import { formatLanguage } from 'libs/format';
import { accountErrorKey } from 'pages/people';
import { useManagedPickupPoints } from 'queries/managed-pickup-points';
import { useSaveManager } from 'queries/people';

import styles from '../managed-orders/managed-orders.module.css';

const ROLES: StaffRole[] = ['Manager', 'AdministrativeDirector', 'Administrator'];

/** Los datos de alguien del equipo; sin `manager`, lo da de alta y le envía la invitación. */
export const ManagerForm = ({
  manager,
  isSelf = false,
  onClose,
  onSaved,
}: {
  manager?: Manager;
  /** Nadie cambia su propio rol. */
  isSelf?: boolean;
  onClose: () => void;
  onSaved: (name: string) => void;
}) => {
  const { t, i18n } = useTranslation();
  const save = useSaveManager(manager?.userId);
  const points = useManagedPickupPoints();
  const [form, setForm] = useState({
    fullName: manager?.fullName ?? '',
    email: manager?.email ?? '',
    role: manager?.role ?? ('Manager' as StaffRole),
    pickupPointId: manager?.pickupPoint?.id ?? '',
  });
  const [languageCode, setLanguageCode] = useState('es');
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
            fullName,
            email: form.email.trim(),
            pickupPointId: form.role === 'Manager' ? form.pickupPointId : null,
            ...(!manager && { languageCode }),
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
        hint={t(manager ? 'managers.emailHint' : 'people.inviteHint')}
        type="email"
        autoComplete="off"
        maxLength={254}
        required
        value={form.email}
        onChange={set('email')}
      />
      {!isSelf && (
        <SelectField
          label={t('managers.role')}
          hint={t('managers.roleHint')}
          options={ROLES.map((value) => ({ value, label: t(`managers.roles.${value}`) }))}
          value={form.role}
          onChange={set('role')}
        />
      )}
      {form.role === 'Manager' && (
        <SelectField
          label={t('managers.point')}
          hint={t('managers.pointHint')}
          placeholder={t('managers.choosePoint')}
          required
          options={(points.data ?? []).map(({ id, name }) => ({ value: id, label: name }))}
          value={form.pickupPointId}
          onChange={set('pickupPointId')}
        />
      )}
      {!manager && (
        <SelectField
          label={t('people.language')}
          options={['es', 'en'].map((code) => ({
            value: code,
            label: formatLanguage(code, i18n.language),
          }))}
          value={languageCode}
          onChange={(event) => setLanguageCode(event.target.value)}
        />
      )}
      {save.isError && <Alert variant="error">{t(accountErrorKey(save.error))}</Alert>}
      <div className={styles.actions}>
        <Button type="submit" isLoading={save.isPending}>
          {t(manager ? 'people.save' : 'people.invite')}
        </Button>
        <Button variant="ghost" disabled={save.isPending} onClick={onClose}>
          {t('people.cancel')}
        </Button>
      </div>
    </form>
  );
};
