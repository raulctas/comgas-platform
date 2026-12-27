import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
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
  });
  const [pointIds, setPointIds] = useState(manager?.pickupPoints.map(({ id }) => id) ?? []);
  const [isPointMissing, setIsPointMissing] = useState(false);
  const [languageCode, setLanguageCode] = useState('es');
  const set = (field: keyof typeof form) => (event: { target: { value: string } }) =>
    setForm((current) => ({ ...current, [field]: event.target.value }));

  return (
    <form
      className={`${styles.changeForm} ${styles.personForm}`}
      onSubmit={(event) => {
        event.preventDefault();
        if (form.role === 'Manager' && pointIds.length === 0) {
          setIsPointMissing(true);
          return;
        }
        const fullName = form.fullName.trim();
        save.mutate(
          {
            ...form,
            fullName,
            email: form.email.trim(),
            pickupPointIds: form.role === 'Manager' ? pointIds : [],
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
        <fieldset className={styles.points}>
          <legend>{t('managers.points')}</legend>
          <p className={styles.muted}>{t('managers.pointsHint')}</p>
          {points.isError && <Alert variant="error">{t('managers.pointsError')}</Alert>}
          {(points.data ?? []).map(({ id, name }) => (
            <CheckboxField
              key={id}
              label={name}
              checked={pointIds.includes(id)}
              onChange={({ target }) => {
                setIsPointMissing(false);
                setPointIds((current) =>
                  target.checked ? [...current, id] : current.filter((point) => point !== id),
                );
              }}
            />
          ))}
          {isPointMissing && <Alert variant="error">{t('managers.choosePoint')}</Alert>}
        </fieldset>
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
