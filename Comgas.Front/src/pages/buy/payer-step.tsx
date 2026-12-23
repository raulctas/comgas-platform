import { zodResolver } from '@hookform/resolvers/zod';
import { Lock } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { countryOptions, payerCountry } from 'constants/countries';
import { routes } from 'constants/routes';
import { PurchaseForm, purchaseSchema, translateError } from 'libs/validation';
import type { CurrentUser } from 'queries/accounts';

import styles from './buy.module.css';

interface PayerStepProps {
  /** Total ya formateado, para el botón. */
  totalText: string;
  /** Titular del contrato, enmascarado, para la opción «recoge el titular». */
  holderMaskedName: string;
  /** Quien compra: sus datos rellenan los del pagador, que se pueden cambiar. */
  user: CurrentUser;
}

/**
 * Paso 4: quién paga (por defecto, quien tiene la cuenta), quién recoge (el titular o
 * una persona autorizada, con su carné) y las condiciones de venta. El botón Pagar se
 * ve, desactivado: el pago llegará más adelante.
 */
export const PayerStep = ({ totalText, holderMaskedName, user }: PayerStepProps) => {
  const { t, i18n } = useTranslation();
  const {
    register,
    watch,
    formState: { errors },
  } = useForm<PurchaseForm>({
    resolver: zodResolver(purchaseSchema),
    defaultValues: {
      fullName: user.fullName,
      email: user.email,
      phone: user.phone ?? '',
      countryId: payerCountry(user.countryId),
      acceptsTerms: false,
      pickupMode: 'holder',
      pickupFullName: '',
      pickupNationalId: '',
    },
    mode: 'onTouched',
  });
  const pickupMode = watch('pickupMode');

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

      <fieldset className={styles.points}>
        <legend className={styles.pickupLegend}>{t('buyPage.collector.title')}</legend>
        <label className={styles.point}>
          <input type="radio" value="holder" {...register('pickupMode')} />
          <span className={styles.pointBody}>
            <span className={styles.pointName}>{t('buyPage.collector.holder')}</span>
            <span className={styles.pointLine}>
              {t('buyPage.collector.holderText', { name: holderMaskedName })}
            </span>
          </span>
        </label>
        <label className={styles.point}>
          <input type="radio" value="other" {...register('pickupMode')} />
          <span className={styles.pointBody}>
            <span className={styles.pointName}>{t('buyPage.collector.other')}</span>
            <span className={styles.pointLine}>{t('buyPage.collector.otherText')}</span>
          </span>
        </label>
      </fieldset>
      {pickupMode === 'other' && (
        <div className={styles.row}>
          <TextField
            label={t('buyPage.collector.fullName')}
            autoComplete="off"
            required
            error={translateError(t, errors.pickupFullName)}
            {...register('pickupFullName')}
          />
          <TextField
            label={t('buyPage.collector.nationalId')}
            hint={t('buyPage.collector.nationalIdHint')}
            inputMode="numeric"
            autoComplete="off"
            required
            error={translateError(t, errors.pickupNationalId)}
            {...register('pickupNationalId')}
          />
        </div>
      )}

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

      {!user.isEmailConfirmed && (
        <Alert variant="warning" title={t('buyPage.collector.unconfirmedTitle')}>
          {t('buyPage.collector.unconfirmedText')}
        </Alert>
      )}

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
