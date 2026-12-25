import { zodResolver } from '@hookform/resolvers/zod';
import { Send } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { TextareaField } from 'components/textarea-field';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import {
  ComplaintForm as ComplaintFormValues,
  complaintSchema,
  translateError,
} from 'libs/validation';

import styles from './contact.module.css';
import { DemoSentNotice } from './demo-sent-notice';

const EMPTY: ComplaintFormValues = {
  type: 'Complaint',
  contractNumber: '',
  reservationCode: '',
  senderName: '',
  senderEmail: '',
  message: '',
  acceptsPrivacy: false,
};

/**
 * Queja o sugerencia con número de contrato (POST ~/complaints, aún sin hacer en la
 * API). De momento valida como la API y no guarda nada.
 */
export const ComplaintForm = () => {
  const { t } = useTranslation();
  /** Envíos hechos: cada uno vuelve a montar el aviso y le lleva el foco. */
  const [sentCount, setSentCount] = useState(0);
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<ComplaintFormValues>({
    resolver: zodResolver(complaintSchema),
    defaultValues: EMPTY,
    shouldFocusError: true,
  });

  const onSubmit = () => {
    reset(EMPTY);
    setSentCount((count) => count + 1);
  };

  return (
    <form
      className={styles.form}
      noValidate
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
    >
      {sentCount > 0 && <DemoSentNotice key={sentCount} />}
      <fieldset className={styles.types}>
        <legend>{t('contactPage.complaint.type')}</legend>
        {(['Complaint', 'Suggestion'] as const).map((type) => (
          <label key={type} className={styles.typeOption}>
            <input type="radio" value={type} {...register('type')} />
            <span>{t(`contactPage.complaint.types.${type}`)}</span>
          </label>
        ))}
      </fieldset>
      <div className={styles.row}>
        <TextField
          label={t('contactPage.complaint.contractNumber')}
          placeholder="CG-2027-000123-7"
          autoCapitalize="characters"
          spellCheck={false}
          required
          error={translateError(t, errors.contractNumber)}
          {...register('contractNumber')}
        />
        <TextField
          label={t('contactPage.complaint.reservationCode')}
          hint={t('contactPage.complaint.reservationCodeHint')}
          autoCapitalize="characters"
          spellCheck={false}
          error={translateError(t, errors.reservationCode)}
          {...register('reservationCode')}
        />
      </div>
      <div className={styles.row}>
        <TextField
          label={t('contactPage.fields.name')}
          autoComplete="name"
          required
          error={translateError(t, errors.senderName)}
          {...register('senderName')}
        />
        <TextField
          label={t('contactPage.fields.email')}
          type="email"
          autoComplete="email"
          required
          hint={t('contactPage.complaint.emailHint')}
          error={translateError(t, errors.senderEmail)}
          {...register('senderEmail')}
        />
      </div>
      <TextareaField
        label={t('contactPage.complaint.message')}
        rows={6}
        required
        hint={t('contactPage.fields.messageHint')}
        error={translateError(t, errors.message)}
        {...register('message')}
      />
      <CheckboxField
        label={
          <Trans
            i18nKey="contactPage.fields.acceptsPrivacy"
            components={{ privacy: <Link to={routes.privacy} /> }}
          />
        }
        error={translateError(t, errors.acceptsPrivacy)}
        {...register('acceptsPrivacy')}
      />
      <div>
        <Button
          type="submit"
          size="lg"
          isLoading={isSubmitting}
          iconEnd={<Send aria-hidden="true" size={18} />}
        >
          {t('contactPage.complaint.send')}
        </Button>
      </div>
    </form>
  );
};
