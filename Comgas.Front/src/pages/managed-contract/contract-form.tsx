import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { TextareaField } from 'components/textarea-field';
import { ApiError } from 'libs/api/api-error';
import { translateError } from 'libs/validation';
import { BUSINESS_TYPES, contractSchema } from 'libs/validation/contract';
import { requiredText } from 'libs/validation/rules';
import { useMunicipalities, useProvinces } from 'queries/coverage';
import { type ManagedContract, useUpdateContract } from 'queries/managed-contracts';

import styles from '../managed-orders/managed-orders.module.css';

/** Las mismas reglas que al contratar, más la nota. */
const correctionSchema = contractSchema.and(z.object({ note: requiredText(1, 500) }));
type CorrectionForm = z.input<typeof correctionSchema>;

/** Los errores de la API que la persona puede arreglar. */
const KNOWN_ERRORS = ['InvalidPhoneNumber', 'InvalidNationalId', 'MunicipalityNotActive'];

type ContractFormProps = {
  contract: ManagedContract;
  onSaved: () => void;
  onCancel: () => void;
};

/** Corrige los datos de un contrato; el tipo no cambia. */
export const ContractForm = ({ contract, onSaved, onCancel }: ContractFormProps) => {
  const { t } = useTranslation();
  const update = useUpdateContract(contract.contractNumber);
  /** La de la ficha al abrir el formulario: si alguien la cambia mientras tanto, la API avisa. */
  const [rowVersion] = useState(contract.rowVersion);
  const {
    register,
    handleSubmit,
    watch,
    setValue,
    formState: { errors },
  } = useForm<CorrectionForm>({
    resolver: zodResolver(correctionSchema),
    defaultValues: {
      segment: contract.segment,
      businessType: contract.businessType ?? '',
      businessName: contract.businessName ?? '',
      taxId: contract.taxId ?? '',
      holderFullName: contract.holderFullName,
      nationalId: contract.nationalId,
      phone: contract.phone,
      email: contract.email,
      provinceId: contract.provinceId,
      municipalityId: contract.municipalityId,
      address: contract.address,
      website: '',
      acceptsTerms: true,
      acceptsPrivacy: true,
      note: '',
    },
  });

  const provinceId = watch('provinceId');
  const provinces = useProvinces();
  const municipalities = useMunicipalities(provinceId || undefined);
  // Donde hay servicio y, aunque ya no lo haya, donde está ahora.
  const provinceOptions = (provinces.data ?? [])
    .filter(({ id, hasCoverage }) => hasCoverage || id === contract.provinceId)
    .map(({ id, name }) => ({ value: id, label: name }));
  const municipalityOptions = (municipalities.data ?? [])
    .filter(({ id, hasCoverage }) => hasCoverage || id === contract.municipalityId)
    .map(({ id, name }) => ({ value: id, label: name }));

  const save = async (values: CorrectionForm) => {
    // El resolver ya entrega la salida del esquema, aunque react-hook-form la tipe como el formulario.
    const data = values as unknown as z.output<typeof correctionSchema>;
    try {
      await update.mutateAsync({
        businessType: data.businessType,
        businessName: data.businessName,
        taxId: data.taxId,
        holderFullName: data.holderFullName,
        nationalId: data.nationalId,
        phone: data.phone,
        email: data.email,
        municipalityId: data.municipalityId,
        address: data.address,
        languageCode: contract.languageCode,
        note: data.note,
        rowVersion,
      });
      onSaved();
    } catch {
      // El error se muestra junto a los botones.
    }
  };

  const failure = update.error && ApiError.from(update.error);
  const failureText = () => {
    if (failure?.code && KNOWN_ERRORS.includes(failure.code)) {
      return t(`contractPage.error.${failure.code}`);
    }
    return t(`managedContract.${failure?.status === 409 ? 'formConflict' : 'saveError'}`);
  };

  // Los campos se montan con las listas ya cargadas: si no, se perdería lo elegido.
  if (!provinces.data || (!municipalities.data && provinceId === contract.provinceId)) {
    return provinces.isError || municipalities.isError ? (
      <Alert variant="error">{t('managedContract.error')}</Alert>
    ) : (
      <p>{t('managedContract.loading')}</p>
    );
  }

  return (
    <form
      className={styles.changeForm}
      noValidate
      onSubmit={(event) => void handleSubmit(save)(event)}
    >
      <p className={styles.muted}>{t('managedContract.formHint')}</p>
      {contract.segment === 'Business' && (
        <>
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
          <TextField
            label={t('contractPage.business.name')}
            required
            error={translateError(t, errors.businessName)}
            {...register('businessName')}
          />
          <TextField
            label={t('contractPage.business.taxId')}
            required
            error={translateError(t, errors.taxId)}
            {...register('taxId')}
          />
        </>
      )}
      <TextField
        label={t('contractPage.holder.fullName')}
        required
        error={translateError(t, errors.holderFullName)}
        {...register('holderFullName')}
      />
      <TextField
        label={t('contractPage.holder.nationalId')}
        inputMode="numeric"
        maxLength={11}
        required
        error={translateError(t, errors.nationalId)}
        {...register('nationalId')}
      />
      <TextField
        label={t('contractPage.holder.phone')}
        hint={t('contractPage.holder.phoneHint')}
        type="tel"
        required
        error={translateError(t, errors.phone)}
        {...register('phone')}
      />
      <TextField
        label={t('contractPage.holder.email')}
        type="email"
        required
        error={translateError(t, errors.email)}
        {...register('email')}
      />
      <SelectField
        label={t('home.pickupFinder.province')}
        placeholder={t('home.pickupFinder.provincePlaceholder')}
        required
        options={provinceOptions}
        {...register('provinceId', { onChange: () => setValue('municipalityId', '') })}
      />
      <SelectField
        label={t('home.pickupFinder.municipality')}
        placeholder={t('contractPage.address.municipalityPlaceholder')}
        required
        disabled={!municipalities.data}
        options={municipalityOptions}
        error={translateError(t, errors.municipalityId)}
        {...register('municipalityId')}
      />
      <TextField
        label={t('contractPage.address.address')}
        required
        error={translateError(t, errors.address)}
        {...register('address')}
      />
      <TextareaField
        label={t('managedContract.note')}
        hint={t('managedContract.noteHint')}
        rows={2}
        maxLength={500}
        required
        error={translateError(t, errors.note)}
        {...register('note')}
      />
      {failure && <Alert variant="error">{failureText()}</Alert>}
      <div className={styles.actions}>
        <Button type="submit" isLoading={update.isPending}>
          {t('managedPoints.save')}
        </Button>
        <Button variant="ghost" disabled={update.isPending} onClick={onCancel}>
          {t('managedPoints.cancel')}
        </Button>
      </div>
    </form>
  );
};
