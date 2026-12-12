import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowRight, Building2, House, MapPin } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Breadcrumbs } from 'components/breadcrumbs';
import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { maskName } from 'libs/format';
import { BUSINESS_TYPES, ContractForm, contractSchema, translateError } from 'libs/validation';
import { useMunicipalities, useProvinces } from 'queries/coverage';

import styles from './contract.module.css';

/** Lo que la pantalla de demostración necesita mostrar; no se guarda en ningún sitio. */
export interface ContractCreatedState {
  holderMaskedName: string;
  municipalityName: string;
  email: string;
}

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

const SEGMENTS = [
  { value: 'Family', Icon: House },
  { value: 'Business', Icon: Building2 },
] as const;

/**
 * Contratar (POST ~/contracts en la fase 2): familia o negocio, titular y contacto,
 * domicilio con aviso de los puntos cercanos, y aceptaciones. En la demostración
 * valida como la API y pasa a una pantalla de ejemplo sin crear nada.
 */
export const Contract = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('contractPage.title'));
  const navigate = useNavigate();
  const {
    register,
    handleSubmit,
    watch,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<ContractForm>({
    resolver: zodResolver(contractSchema),
    defaultValues: EMPTY,
    shouldFocusError: true,
  });

  const segment = watch('segment');
  const provinceId = watch('provinceId');
  const municipalityId = watch('municipalityId');
  const provinces = useProvinces();
  const municipalities = useMunicipalities(provinceId || undefined);
  const province = provinces.data?.find(({ id }) => id === provinceId);
  const municipality = municipalities.data?.find(({ id }) => id === municipalityId);
  const provincePoints = (municipalities.data ?? []).reduce(
    (total, { pickupPointsQuantity }) => total + pickupPointsQuantity,
    0,
  );

  const onSubmit = (values: ContractForm) => {
    // En la fase 2: POST ~/contracts con el comando validado, languageCode
    // (i18n.resolvedLanguage) e idempotencyKey (crypto.randomUUID()).
    const state: ContractCreatedState = {
      holderMaskedName: maskName(values.holderFullName),
      municipalityName: municipality?.name ?? '',
      email: values.email.trim(),
    };
    navigate(routes.contractCreated, { state });
  };

  const pointsLink = (
    <Link
      to={`${routes.pickupPoints}?province=${provinceId}${
        municipality && municipality.pickupPointsQuantity > 0
          ? `&municipality=${municipalityId}`
          : ''
      }`}
    >
      {t('contractPage.address.seePoints')}
    </Link>
  );

  return (
    <div className={styles.page}>
      <Breadcrumbs
        items={[{ label: t('common.home'), to: routes.home }, { label: t('contractPage.title') }]}
      />

      <header className={styles.header}>
        <p className={styles.step}>{t('contractPage.step')}</p>
        <h1>{t('contractPage.heading')}</h1>
        <p className={styles.lead}>{t('contractPage.lead')}</p>
      </header>

      <div className={styles.layout}>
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
                  options={(provinces.data ?? []).map(({ id, name, hasCoverage }) => ({
                    value: id,
                    label: hasCoverage ? name : t('home.pickupFinder.withoutCoverage', { name }),
                  }))}
                  {...register('provinceId', {
                    onChange: () => setValue('municipalityId', ''),
                  })}
                />
                <SelectField
                  label={t('home.pickupFinder.municipality')}
                  placeholder={t('contractPage.address.municipalityPlaceholder')}
                  required
                  disabled={!province?.hasCoverage || municipalities.isPending}
                  options={(municipalities.data ?? []).map(({ id, name }) => ({
                    value: id,
                    label: name,
                  }))}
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
                      {municipality.pickupPointsQuantity > 0
                        ? t('contractPage.address.pointsInMunicipality', {
                            name: municipality.name,
                            count: municipality.pickupPointsQuantity,
                          })
                        : t('contractPage.address.pointsInProvince', {
                            name: municipality.name,
                            province: province?.name,
                            count: provincePoints,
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

          <Button
            type="submit"
            size="lg"
            fullWidth
            isLoading={isSubmitting}
            iconEnd={<ArrowRight aria-hidden="true" size={20} />}
          >
            {t('contractPage.submit')}
          </Button>
        </form>

        <aside className={styles.aside}>
          <h2>{t('contractPage.aside.title')}</h2>
          <ol>
            <li>{t('contractPage.aside.step1')}</li>
            <li>{t('contractPage.aside.step2')}</li>
            <li>{t('contractPage.aside.step3')}</li>
          </ol>
          <p className={styles.already}>
            {t('contractPage.aside.already')}{' '}
            <Link to={routes.buy}>{t('contractPage.aside.buyLink')}</Link>
          </p>
        </aside>
      </div>
    </div>
  );
};
