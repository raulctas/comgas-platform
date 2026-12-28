import { zodResolver } from '@hookform/resolvers/zod';
import { useQueryClient } from '@tanstack/react-query';
import { Lock } from 'lucide-react';
import { useRef } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { PhoneField } from 'components/phone-field';
import { TextField } from 'components/text-field';
import { countryOptions, payerCountry } from 'constants/countries';
import { withDialingCode } from 'constants/dialing-codes';
import { queryKeys } from 'constants/query-keys';
import { routes } from 'constants/routes';
import { useFirstError } from 'hooks/use-first-error';
import { ApiError } from 'libs/api/api-error';
import { savePurchase } from 'libs/purchase-storage';
import { PayerForm, PayerInput, payerSchema, translateError } from 'libs/validation';
import type { CurrentUser } from 'queries/accounts';
import { PlaceOrderInput, usePayOrder, usePlaceOrder } from 'queries/payments';

import styles from './buy.module.css';

interface PayerStepProps {
  /** Total ya formateado, para el botón. */
  totalText: string;
  /** Si en este entorno se puede pagar en línea. */
  isPaymentAvailable: boolean;
  /** Lo elegido en los pasos anteriores. */
  purchase: Pick<PlaceOrderInput, 'pickupPointId' | 'contactId' | 'messengerContactId' | 'lines'>;
  /** Quien compra: sus datos rellenan los del pagador, que se pueden cambiar. */
  user: CurrentUser;
  /** El pedido ya está hecho: solo falta ir a la pasarela. */
  onPlaced: () => void;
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
 * Paso 3: quién paga (por defecto, quien tiene la cuenta) y las condiciones, en una sola casilla.
 * Pagar crea el pedido y lleva a la pasarela; donde no la hay, el botón se ve desactivado.
 */
export const PayerStep = ({
  totalText,
  isPaymentAvailable,
  purchase,
  user,
  onPlaced,
}: PayerStepProps) => {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const client = useQueryClient();
  const placeOrder = usePlaceOrder();
  const pay = usePayOrder();
  // La misma compra lleva siempre la misma clave: repetir el envío no crea dos pedidos.
  const sent = useRef({ purchase: '', key: '' });
  const canPay = isPaymentAvailable && user.isEmailConfirmed;
  const {
    register,
    control,
    watch,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<PayerForm>({
    resolver: zodResolver(payerSchema),
    defaultValues: {
      fullName: user.fullName,
      email: user.email,
      phone: withDialingCode(user.phone, user.countryId),
      countryId: payerCountry(user.countryId),
      acceptsTerms: false,
    },
    mode: 'onTouched',
    shouldFocusError: false, // Lo hace useFirstError, sin que lo tape la cabecera.
  });

  const { formRef, goToFirstError } = useFirstError();
  const countryId = watch('countryId');

  // El resolver ya entrega la salida del esquema, aunque react-hook-form la tipe como el formulario.
  const onSubmit = async (values: PayerForm) => {
    const { fullName, email, phone, countryId } = values as unknown as PayerInput;
    const order = {
      ...purchase,
      payer: { fullName, email, phone, countryId },
      languageCode: i18n.resolvedLanguage === 'en' ? ('en' as const) : ('es' as const),
      acceptsTerms: true as const,
    };
    const text = JSON.stringify(order);
    if (sent.current.purchase !== text) {
      sent.current = { purchase: text, key: crypto.randomUUID() };
    }
    let code: string;
    try {
      code = await placeOrder.mutateAsync({ ...order, idempotencyKey: sent.current.key });
    } catch (error) {
      if (ApiError.from(error).code === 'ProductSoldOut') {
        // Con lo que queda ahora se vuelve al paso 1, ya ajustado.
        void client.invalidateQueries({ queryKey: queryKeys.pickupPoints.all });
      }
      return; // El aviso sale del estado de la mutación.
    }
    onPlaced();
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
      ref={formRef}
      className={styles.payer}
      noValidate
      onSubmit={(event) => void handleSubmit(onSubmit, goToFirstError)(event)}
    >
      <p className={styles.muted}>{t('buyPage.payer.lead')}</p>
      <TextField
        label={t('buyPage.payer.name')}
        autoComplete="name"
        required
        error={translateError(t, errors.fullName)}
        {...register('fullName')}
      />
      <div className={styles.row}>
        <TextField
          label={t('buyPage.payer.email')}
          type="email"
          autoComplete="email"
          hint={t('buyPage.payer.emailHint')}
          required
          error={translateError(t, errors.email)}
          {...register('email')}
        />
        <Controller
          name="phone"
          control={control}
          render={({ field }) => (
            <PhoneField
              label={t('buyPage.payer.phone')}
              autoComplete="tel"
              defaultCountry={countryId}
              error={translateError(t, errors.phone)}
              {...field}
              value={field.value ?? ''}
            />
          )}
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

      <Alert variant="info" title={t('buyPage.payer.checkTitle')}>
        {t('buyPage.payer.checkText')}
      </Alert>

      <CheckboxField
        label={
          <Trans
            i18nKey="buyPage.payer.acceptsTerms"
            components={{
              terms: <Link to={routes.terms} />,
              privacy: <Link to={routes.privacy} />,
            }}
          />
        }
        error={translateError(t, errors.acceptsTerms)}
        {...register('acceptsTerms')}
      />

      {!user.isEmailConfirmed && (
        <Alert variant="warning" title={t('buyPage.payer.unconfirmedTitle')}>
          {t('buyPage.payer.unconfirmedText')}
        </Alert>
      )}

      {submitError && (
        <Alert variant="error" title={t('buyPage.payer.errorTitle')}>
          {t(
            submitError.code === 'ProductSoldOut'
              ? 'buyPage.payer.errorSoldOut'
              : CHANGED_ERRORS.includes(submitError.code ?? '')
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
      </div>
    </form>
  );
};
