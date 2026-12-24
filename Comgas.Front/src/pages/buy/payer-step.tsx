import { zodResolver } from '@hookform/resolvers/zod';
import { Lock } from 'lucide-react';
import { useRef } from 'react';
import { useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { countryOptions, payerCountry } from 'constants/countries';
import { routes } from 'constants/routes';
import type { PurchaseOptions } from 'interfaces/catalog';
import { ApiError } from 'libs/api/api-error';
import { savePurchase } from 'libs/purchase-storage';
import { PayerInput, PurchaseForm, purchaseSchema, translateError } from 'libs/validation';
import type { CurrentUser } from 'queries/accounts';
import { PlaceOrderInput, usePayOrder, usePlaceOrder } from 'queries/payments';

import styles from './buy.module.css';

interface PayerStepProps {
  /** Total ya formateado, para el botón. */
  totalText: string;
  /** El contrato: su titular, enmascarado, y si aquí se puede pagar. */
  options: PurchaseOptions;
  lines: PlaceOrderInput['lines'];
  pickupPointId: string;
  /** Quien compra: sus datos rellenan los del pagador, que se pueden cambiar. */
  user: CurrentUser;
}

/** Lo elegido ha dejado de valer mientras se compraba (otra compra, un punto cerrado...). */
const CHANGED_ERRORS = [
  'ContractNotActive',
  'CylinderLimitExceeded',
  'RefillExceedsHeldCylinders',
  'PickupPointNotActive',
  'PickupPointNotFound',
  'ProductNotAvailableAtPickupPoint',
];

/**
 * Paso 4: quién paga (por defecto, quien tiene la cuenta), quién recoge (el titular o
 * una persona autorizada, con su carné) y las condiciones de venta. Pagar crea el pedido
 * y lleva a la pasarela; donde no la hay, el botón se ve desactivado.
 */
export const PayerStep = ({ totalText, options, lines, pickupPointId, user }: PayerStepProps) => {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const placeOrder = usePlaceOrder();
  const pay = usePayOrder();
  // La misma compra lleva siempre la misma clave: repetir el envío no crea dos pedidos.
  const sent = useRef({ purchase: '', key: '' });
  const { holderMaskedName, isPaymentAvailable } = options;
  const canPay = isPaymentAvailable && user.isEmailConfirmed;
  const {
    register,
    handleSubmit,
    watch,
    formState: { errors, isSubmitting },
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

  // El resolver ya entrega la salida del esquema, aunque react-hook-form la tipe como el formulario.
  const onSubmit = async (values: PurchaseForm) => {
    const { fullName, email, phone, countryId } = values as unknown as PayerInput;
    const purchase = {
      contractNumber: options.contractNumber,
      pickupPointId,
      lines,
      payer: { fullName, email, phone, countryId },
      pickup:
        values.pickupMode === 'other'
          ? { fullName: values.pickupFullName, nationalId: values.pickupNationalId }
          : null,
      languageCode: i18n.resolvedLanguage === 'en' ? ('en' as const) : ('es' as const),
      acceptsTerms: true as const,
    };
    const text = JSON.stringify(purchase);
    if (sent.current.purchase !== text) {
      sent.current = { purchase: text, key: crypto.randomUUID() };
    }
    let code: string;
    try {
      code = await placeOrder.mutateAsync({ ...purchase, idempotencyKey: sent.current.key });
    } catch {
      return; // El aviso sale del estado de la mutación.
    }
    savePurchase(null);
    try {
      await pay.mutateAsync(code);
    } catch {
      // El pedido ya existe: se paga desde su página.
      navigate(routes.myOrder(code));
    }
  };

  const submitError = placeOrder.error ? ApiError.from(placeOrder.error) : null;

  return (
    <form
      className={styles.payer}
      noValidate
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
    >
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

      {submitError && (
        <Alert variant="error" title={t('buyPage.payer.errorTitle')}>
          {t(
            CHANGED_ERRORS.includes(submitError.code ?? '')
              ? 'buyPage.payer.errorChanged'
              : 'buyPage.payer.errorGeneric',
          )}
        </Alert>
      )}

      <div className={styles.pay}>
        <Button
          type="submit"
          size="lg"
          fullWidth
          disabled={!canPay || isSubmitting}
          aria-describedby={isPaymentAvailable ? undefined : 'buy-pay-soon'}
          iconStart={<Lock aria-hidden="true" size={18} />}
        >
          {t('buyPage.payer.pay', { total: totalText })}
        </Button>
        {!isPaymentAvailable && (
          <p id="buy-pay-soon" className={styles.paySoon}>
            {t('buyPage.payer.paySoon')}
          </p>
        )}
        <p className={styles.seller}>{t('buyPage.payer.seller')}</p>
      </div>
    </form>
  );
};
