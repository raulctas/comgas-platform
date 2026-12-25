import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowRight, Building2, House, MapPin } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { ApiError } from 'libs/api/api-error';
import {
  BUSINESS_TYPES,
  ContractCommand,
  ContractForm,
  contractSchema,
  translateError,
} from 'libs/validation';
import type { CurrentUser } from 'queries/accounts';
import { useCreateContract } from 'queries/contracts';
import { useMunicipalities, useProvinces } from 'queries/coverage';

import styles from './person-form.module.css';

const EMPTY: ContractForm = {
  segment: 'Family',
  businessType: '',
  businessName: '',
  taxId: '',
  holderFullName: '',
  nationalId: '',
  phone: '',
  email: '',
  provinceId: '',
  municipalityId: '',
  address: '',
  website: '',
  acceptsTerms: false,
  acceptsPrivacy: false,
};

/** Errores de POST ~/contracts con su propio texto; el resto, genérico. */
const CONTRACT_ERRORS = [
  'MunicipalityNotActive',
  'ContractBusinessDataRequired',
  'InvalidNationalId',
  'InvalidPhoneNumber',
  'Validation',
  'TooManyRequests',
];

const SEGMENTS = [
  { value: 'Family', Icon: House },
  { value: 'Business', Icon: Building2 },
] as const;

interface PersonFormProps {
  user: CurrentUser;
  /** Con el número de su contrato, cuando ya está en la cuenta. */
  onCreated: (contractNumber: string) => void;
}

/**
 * Los datos de una persona o un negocio nuevos, dentro de la compra. Al continuar se crea su contrato
 * (POST ~/contracts) en la cuenta, sin que el cliente tenga que saberlo. Valida como la API; un reintento del mismo
 * formulario no crea otro.
 */
export const PersonForm = ({ user, onCreated }: PersonFormProps) => {
  const { t, i18n } = useTranslation();
  const createContract = useCreateContract();
  // Una clave por formulario: si el envío se repite (doble clic, red), la API devuelve el mismo contrato.
  const [idempotencyKey] = useState(() => crypto.randomUUID());
  // El titular puede ser quien tiene la cuenta (se supone si vive en Cuba) o un familiar suyo.
  const account = { holderFullName: user.fullName, phone: user.phone ?? '', email: user.email };
  const [isHolder, setIsHolder] = useState(user.countryId === 'CU');
  const {
    register,
    handleSubmit,
    watch,
    setValue,
    getValues,
    formState: { errors, isSubmitting, isSubmitted },
  } = useForm<ContractForm>({
    resolver: zodResolver(contractSchema),
    defaultValues: isHolder ? { ...EMPTY, ...account } : EMPTY,
    shouldFocusError: true,
  });

  const changeHolder = (checked: boolean) => {
    setIsHolder(checked);
    (['holderFullName', 'phone', 'email'] as const).forEach((field) => {
      // Al quitarlo solo se borra lo que puso la cuenta, no lo escrito a mano.
      if (checked ? account[field] : getValues(field) === account[field]) {
        setValue(field, checked ? account[field] : '', { shouldValidate: checked && isSubmitted });
      }
    });
  };

  const segment = watch('segment');
  const provinceId = watch('provinceId');
  const municipalityId = watch('municipalityId');
  const provinces = useProvinces();
  const municipalities = useMunicipalities(provinceId || undefined);
  const province = provinces.data?.find(({ id }) => id === provinceId);
  const municipality = municipalities.data?.find(({ id }) => id === municipalityId);

  // El resolver ya entrega la salida del esquema (comando validado y normalizado), aunque
  // react-hook-form la tipe como el formulario: volver a validarla fallaría.
  const onSubmit = async (values: ContractForm) => {
    const command = values as unknown as ContractCommand;
    try {
      const created = await createContract.mutateAsync({
        ...command,
        languageCode: i18n.resolvedLanguage === 'en' ? 'en' : 'es',
        idempotencyKey,
      });
      onCreated(created.contractNumber);
    } catch {
      // El aviso sale del estado de la mutación.
    }
  };

  const submitError = createContract.error ? ApiError.from(createContract.error) : null;

  const pointsLink = (
    <Link
      to={`${routes.pickupPoints}?province=${provinceId}${municipality ? `&municipality=${municipalityId}` : ''}`}
    >
      {t('contractPage.address.seePoints')}
    </Link>
  );

  return (
    <form
      className={styles.form}
      noValidate
      lang={i18n.resolvedLanguage}
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
    >
      <fieldset className={styles.block}>
        <legend>{t('contractPage.segment.legend')}</legend>
        <div className={styles.segments}>
          {SEGMENTS.map(({ value, Icon }) => (
            <label key={value} className={styles.segment}>
              <input type="radio" value={value} {...register('segment')} />
              <Icon aria-hidden="true" size={24} />
              <span>
                <span className={styles.segmentTitle}>
                  {t(`contractPage.segment.${value}.title`)}
                </span>
                <span className={styles.segmentText}>
                  {t(`contractPage.segment.${value}.text`)}
                </span>
              </span>
            </label>
          ))}
        </div>

        {segment === 'Business' && (
          <div className={styles.fields}>
            <SelectField
              label={t('contractPage.business.type')}
              placeholder={t('contractPage.business.typePlaceholder')}
              required
              options={BUSINESS_TYPES.map((type) => ({
                value: type,
                label: t(`businessType.${type}`),
              }))}
              error={translateError(t, errors.businessType)}
              {...register('businessType')}
            />
            <div className={styles.row}>
              <TextField
                label={t('contractPage.business.name')}
                autoComplete="organization"
                required
                error={translateError(t, errors.businessName)}
                {...register('businessName')}
              />
              <TextField
                label={t('contractPage.business.taxId')}
                required
                spellCheck={false}
                error={translateError(t, errors.taxId)}
                {...register('taxId')}
              />
            </div>
          </div>
        )}
      </fieldset>

      <fieldset className={styles.block}>
        <legend>
          {t(
            segment === 'Business'
              ? 'contractPage.holder.legendBusiness'
              : 'contractPage.holder.legend',
          )}
        </legend>
        <div className={styles.fields}>
          <CheckboxField
            label={t('contractPage.holder.isMe')}
            checked={isHolder}
            onChange={(event) => changeHolder(event.target.checked)}
          />
          <TextField
            label={t('contractPage.holder.fullName')}
            autoComplete="name"
            required
            error={translateError(t, errors.holderFullName)}
            {...register('holderFullName')}
          />
          <TextField
            label={t('contractPage.holder.nationalId')}
            hint={t('contractPage.holder.nationalIdHint')}
            inputMode="numeric"
            maxLength={11}
            autoComplete="off"
            required
            error={translateError(t, errors.nationalId)}
            {...register('nationalId')}
          />
          <div className={styles.row}>
            <TextField
              label={t('contractPage.holder.phone')}
              hint={t('contractPage.holder.phoneHint')}
              type="tel"
              autoComplete="tel"
              required
              error={translateError(t, errors.phone)}
              {...register('phone')}
            />
            <TextField
              label={t('contractPage.holder.email')}
              hint={t('contractPage.holder.emailHint')}
              type="email"
              autoComplete="email"
              required
              error={translateError(t, errors.email)}
              {...register('email')}
            />
          </div>
        </div>
      </fieldset>

      <fieldset className={styles.block}>
        <legend>{t('contractPage.address.legend')}</legend>
        <p className={styles.blockHint}>{t('contractPage.address.hint')}</p>
        <div className={styles.fields}>
          <div className={styles.row}>
            <SelectField
              label={t('home.pickupFinder.province')}
              placeholder={t('home.pickupFinder.provincePlaceholder')}
              required
              disabled={provinces.isPending}
              options={(provinces.data ?? [])
                .filter(({ hasCoverage }) => hasCoverage)
                .map(({ id, name }) => ({ value: id, label: name }))}
              {...register('provinceId', {
                onChange: () => setValue('municipalityId', ''),
              })}
            />
            <SelectField
              label={t('home.pickupFinder.municipality')}
              placeholder={t('contractPage.address.municipalityPlaceholder')}
              required
              hint={t('contractPage.address.municipalityHint')}
              disabled={!province?.hasCoverage || municipalities.isPending}
              // La API solo crea contratos donde ya hay un punto de entrega (MunicipalityNotActive).
              options={(municipalities.data ?? [])
                .filter(({ hasCoverage }) => hasCoverage)
                .map(({ id, name }) => ({ value: id, label: name }))}
              error={translateError(t, errors.municipalityId)}
              {...register('municipalityId')}
            />
          </div>

          <div aria-live="polite">
            {province && !province.hasCoverage && (
              <Alert
                variant="warning"
                title={t('contractPage.address.noServiceTitle', { name: province.name })}
              >
                {t('contractPage.address.noServiceText')}{' '}
                <Link to={routes.contact}>{t('pickupPointsPage.contactLink')}</Link>
              </Alert>
            )}
            {municipality && (
              <p className={styles.points}>
                <MapPin aria-hidden="true" size={20} />
                <span>
                  {t('contractPage.address.pointsInMunicipality', {
                    name: municipality.name,
                    count: municipality.pickupPointsQuantity,
                  })}{' '}
                  {pointsLink}
                </span>
              </p>
            )}
          </div>

          <TextField
            label={t('contractPage.address.address')}
            hint={t('contractPage.address.addressHint')}
            autoComplete="street-address"
            required
            error={translateError(t, errors.address)}
            {...register('address')}
          />
        </div>
      </fieldset>

      <div className={styles.trap} aria-hidden="true">
        <input type="text" tabIndex={-1} autoComplete="off" {...register('website')} />
      </div>

      <div className={styles.accept}>
        <CheckboxField
          label={
            <Trans
              i18nKey="contractPage.acceptsTerms"
              components={{ terms: <Link to={routes.terms} /> }}
            />
          }
          error={translateError(t, errors.acceptsTerms)}
          {...register('acceptsTerms')}
        />
        <CheckboxField
          label={
            <Trans
              i18nKey="contractPage.acceptsPrivacy"
              components={{ privacy: <Link to={routes.privacy} /> }}
            />
          }
          error={translateError(t, errors.acceptsPrivacy)}
          {...register('acceptsPrivacy')}
        />
      </div>

      {submitError && (
        <Alert variant="error" title={t('contractPage.error.title')}>
          {t(
            `contractPage.error.${CONTRACT_ERRORS.includes(submitError.code ?? '') ? submitError.code : 'generic'}`,
          )}
        </Alert>
      )}

      <Button
        type="submit"
        size="lg"
        fullWidth
        isLoading={isSubmitting || createContract.isPending}
        iconEnd={<ArrowRight aria-hidden="true" size={20} />}
      >
        {t('buyPage.continue')}
      </Button>
    </form>
  );
};
