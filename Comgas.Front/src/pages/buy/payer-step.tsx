import { zodResolver } from '@hookform/resolvers/zod';
import { Lock } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { PayerForm, payerSchema, translateError } from 'libs/validation';

import styles from './buy.module.css';
import { countryOptions } from 'constants/countries';

interface PayerStepProps {
  /** Total ya formateado, para el botón. */
  totalText: string;
}

const EMPTY: PayerForm = { fullName: '', email: '', phone: '', countryId: '', acceptsTerms: false };

/**
 * Paso 4: quién paga (puede ser otra persona) y aceptación de las condiciones de
 * venta. En la fase 1 el botón Pagar se ve, desactivado: el pago llegará más adelante.
 */
export const PayerStep = ({ totalText }: PayerStepProps) => {
  const { t, i18n } = useTranslation();
  const {
    register,
    formState: { errors },
  } = useForm<PayerForm>({
    resolver: zodResolver(payerSchema),
    defaultValues: EMPTY,
    mode: 'onTouched',
  });

  return (
    <form className={styles.payer} noValidate onSubmit={(event) => event.preventDefault()}>
      <p className={styles.muted}>{t('buyPage.payer.lead')}</p>
      <TextField
        label={t('contactPage.fields.name')}
        autoComplete="name"
        required
        error={translateError(t, errors.fullName)}
        {...register('fullName')}
      />
      <div className={styles.row}>
        <TextField
          label={t('contactPage.fields.email')}
          type="email"
          autoComplete="email"
          hint={t('buyPage.payer.emailHint')}
          required
          error={translateError(t, errors.email)}
          {...register('email')}
        />
        <TextField
          label={t('contactPage.fields.phone')}
          type="tel"
          autoComplete="tel"
          error={translateError(t, errors.phone)}
          {...register('phone')}
        />
      </div>
      <SelectField
        label={t('buyPage.payer.country')}
        placeholder={t('buyPage.payer.countryPlaceholder')}
        required
        options={countryOptions(i18n.language)}
        error={translateError(t, errors.countryId)}
        {...register('countryId')}
      />
      <CheckboxField
        label={
          <Trans
            i18nKey="buyPage.payer.acceptsTerms"
            components={{ terms: <Link to={routes.terms} /> }}
          />
        }
        error={translateError(t, errors.acceptsTerms)}
        {...register('acceptsTerms')}
      />

      <div className={styles.pay}>
        <Button
          type="submit"
          size="lg"
          fullWidth
          disabled
          aria-describedby="buy-pay-soon"
          iconStart={<Lock aria-hidden="true" size={18} />}
        >
          {t('buyPage.payer.pay', { total: totalText })}
        </Button>
        <p id="buy-pay-soon" className={styles.paySoon}>
          {t('buyPage.payer.paySoon')}
        </p>
        <p className={styles.seller}>{t('buyPage.payer.seller')}</p>
      </div>
    </form>
  );
};
