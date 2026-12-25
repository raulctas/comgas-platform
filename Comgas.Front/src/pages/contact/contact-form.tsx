import { zodResolver } from '@hookform/resolvers/zod';
import { Send } from 'lucide-react';
import { useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { TextareaField } from 'components/textarea-field';
import { PhoneField } from 'components/phone-field';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { ContactMessageForm, contactMessageSchema, translateError } from 'libs/validation';

import styles from './contact.module.css';
import { DemoSentNotice } from './demo-sent-notice';

const EMPTY: ContactMessageForm = {
  name: '',
  email: '',
  phone: '',
  message: '',
  website: '',
  acceptsPrivacy: false,
};

/**
 * Mensaje de contacto (POST ~/contact-messages, aún sin hacer en la API). De momento
 * valida como la API y avisa de que el envío llegará pronto, sin guardar nada.
 */
export const ContactForm = () => {
  const { t } = useTranslation();
  /** Envíos hechos: cada uno vuelve a montar el aviso y le lleva el foco. */
  const [sentCount, setSentCount] = useState(0);
  const {
    register,
    control,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<ContactMessageForm>({
    resolver: zodResolver(contactMessageSchema),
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
      <TextField
        label={t('contactPage.fields.name')}
        autoComplete="name"
        required
        error={translateError(t, errors.name)}
        {...register('name')}
      />
      <div className={styles.row}>
        <TextField
          label={t('contactPage.fields.email')}
          type="email"
          autoComplete="email"
          hint={t('contactPage.fields.emailOrPhoneHint')}
          error={translateError(t, errors.email)}
          {...register('email')}
        />
        <Controller
          name="phone"
          control={control}
          render={({ field }) => (
            <PhoneField
              label={t('contactPage.fields.phone')}
              autoComplete="tel"
              error={translateError(t, errors.phone)}
              {...field}
              value={field.value ?? ''}
            />
          )}
        />
      </div>
      <TextareaField
        label={t('contactPage.fields.message')}
        rows={6}
        required
        hint={t('contactPage.fields.messageHint')}
        error={translateError(t, errors.message)}
        {...register('message')}
      />
      {/* Campo trampa: oculto a las personas y a los lectores de pantalla. */}
      <div className={styles.trap} aria-hidden="true">
        <input type="text" tabIndex={-1} autoComplete="off" {...register('website')} />
      </div>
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
          {t('contactPage.send')}
        </Button>
      </div>
    </form>
  );
};
