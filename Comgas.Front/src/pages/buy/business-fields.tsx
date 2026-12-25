import type { UseFormReturn } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { BUSINESS_TYPES, type BusinessFormValues, translateError } from 'libs/validation';

import styles from './buy.module.css';

/** Los datos del negocio, solo en su primera compra. */
export const BusinessFields = ({ form }: { form: UseFormReturn<BusinessFormValues> }) => {
  const { t } = useTranslation();
  const {
    register,
    formState: { errors },
  } = form;

  return (
    <div className={styles.fields}>
      <SelectField
        label={t('contractFields.businessType')}
        placeholder={t('contractFields.businessTypePlaceholder')}
        required
        options={BUSINESS_TYPES.map((type) => ({ value: type, label: t(`businessType.${type}`) }))}
        error={translateError(t, errors.businessType)}
        {...register('businessType')}
      />
      <div className={styles.row}>
        <TextField
          label={t('contractFields.businessName')}
          autoComplete="organization"
          required
          error={translateError(t, errors.businessName)}
          {...register('businessName')}
        />
        <TextField
          label={t('contractFields.taxId')}
          required
          spellCheck={false}
          error={translateError(t, errors.taxId)}
          {...register('taxId')}
        />
      </div>
    </div>
  );
};
