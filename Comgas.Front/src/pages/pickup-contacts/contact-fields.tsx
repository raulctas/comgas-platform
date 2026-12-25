import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { TextField } from 'components/text-field';
import { ApiError } from 'libs/api/api-error';
import { translateError } from 'libs/validation';

import type { useContactForm } from './use-contact-form';

/** Nombre, carné y teléfono: lo que hace falta para entregarle un pedido. */
export const ContactFields = ({
  form: {
    register,
    formState: { errors },
  },
  error,
}: Pick<ReturnType<typeof useContactForm>, 'form' | 'error'>) => {
  const { t } = useTranslation();
  const isRepeated = error !== null && ApiError.from(error).status === 409;

  return (
    <>
      <TextField
        label={t('contacts.fullName')}
        autoComplete="off"
        required
        error={translateError(t, errors.fullName)}
        {...register('fullName')}
      />
      <TextField
        label={t('contacts.nationalId')}
        hint={t('contacts.nationalIdHint')}
        inputMode="numeric"
        maxLength={11}
        autoComplete="off"
        required
        error={translateError(t, errors.nationalId)}
        {...register('nationalId')}
      />
      <TextField
        label={t('contacts.phone')}
        hint={t('contacts.phoneHint')}
        type="tel"
        autoComplete="off"
        required
        error={translateError(t, errors.phone)}
        {...register('phone')}
      />
      {error && (
        <Alert variant="error">{t(isRepeated ? 'contacts.repeated' : 'contacts.saveError')}</Alert>
      )}
    </>
  );
};
