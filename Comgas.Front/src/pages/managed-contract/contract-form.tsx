import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import { PhoneField } from 'components/phone-field';
import { TextField } from 'components/text-field';
import { TextareaField } from 'components/textarea-field';
import { ApiError } from 'libs/api/api-error';
import {
  BUSINESS_TYPES,
  type ContractCorrectionForm,
  contractCorrectionSchema,
  translateError,
} from 'libs/validation';
import { useMunicipalities, useProvinces } from 'queries/coverage';
import {
  type ContractCorrection,
  type ManagedContract,
  useUpdateContract,
} from 'queries/managed-contracts';

import styles from '../managed-orders/managed-orders.module.css';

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
    control,
    handleSubmit,
    watch,
    setValue,
    formState: { errors },
  } = useForm<ContractCorrectionForm>({
    resolver: zodResolver(contractCorrectionSchema(contract.segment === 'Business')),
    defaultValues: {
      businessType: contract.businessType ?? '',
      businessName: contract.businessName ?? '',
      taxId: contract.taxId ?? '',
      holderFullName: contract.holderFullName,
      nationalId: contract.nationalId ?? '',
      phone: contract.phone ?? '',
      email: contract.email,
      provinceId: contract.provinceId ?? '',
      municipalityId: contract.municipalityId ?? '',
      address: contract.address ?? '',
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

  const save = async (values: ContractCorrectionForm) => {
    // El resolver ya entrega la salida del esquema, aunque react-hook-form la tipe como el formulario.
    const data = values as unknown as ContractCorrection;
    try {
      await update.mutateAsync({
        ...data,
        languageCode: contract.languageCode,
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
      return t(`contractFields.errors.${failure.code}`);
    }
    return t(`managedContract.${failure?.status === 409 ? 'formConflict' : 'saveError'}`);
  };

  // Los campos se montan con las listas ya cargadas: si no, se perdería lo elegido.
  if (
    !provinces.data ||
    (!municipalities.data && provinceId && provinceId === contract.provinceId)
  ) {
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
            label={t('contractFields.businessType')}
            placeholder={t('contractFields.businessTypePlaceholder')}
            required
            options={BUSINESS_TYPES.map((type) => ({
              value: type,
              label: t(`businessType.${type}`),
            }))}
            error={translateError(t, errors.businessType)}
            {...register('businessType')}
          />
          <TextField
            label={t('contractFields.businessName')}
            required
            error={translateError(t, errors.businessName)}
            {...register('businessName')}
          />
          <TextField
            label={t('contractFields.taxId')}
            required
            error={translateError(t, errors.taxId)}
            {...register('taxId')}
          />
        </>
      )}
      <TextField
        label={t('contacts.fullName')}
        required
        error={translateError(t, errors.holderFullName)}
        {...register('holderFullName')}
      />
      <TextField
        label={t('contacts.nationalId')}
        inputMode="numeric"
        maxLength={11}
        error={translateError(t, errors.nationalId)}
        {...register('nationalId')}
      />
      <Controller
        name="phone"
        control={control}
        render={({ field }) => (
          <PhoneField
            label={t('contacts.phone')}
            error={translateError(t, errors.phone)}
            {...field}
            value={field.value ?? ''}
          />
        )}
      />
      <TextField
        label={t('contractFields.email')}
        type="email"
        required
        error={translateError(t, errors.email)}
        {...register('email')}
      />
      <SelectField
        label={t('home.pickupFinder.province')}
        placeholder={t('home.pickupFinder.provincePlaceholder')}
        options={provinceOptions}
        {...register('provinceId', { onChange: () => setValue('municipalityId', '') })}
      />
      <SelectField
        label={t('home.pickupFinder.municipality')}
        placeholder={t('contractFields.municipalityPlaceholder')}
        disabled={!municipalities.data}
        options={municipalityOptions}
        error={translateError(t, errors.municipalityId)}
        {...register('municipalityId')}
      />
      <TextField
        label={t('contractFields.address')}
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
