import { useTranslation } from 'react-i18next';

import { TextField } from 'components/text-field';

import { cylinderErrors, type CylinderInput } from './cylinder-input';

type CylinderFieldsProps = {
  value: CylinderInput;
  onChange: (value: CylinderInput) => void;
  showErrors: boolean;
};

/** Número, peso en la báscula y tara de un cilindro lleno que se entrega. */
export const CylinderFields = ({ value, onChange, showErrors }: CylinderFieldsProps) => {
  const { t } = useTranslation();
  const errors = showErrors ? cylinderErrors(value, t) : null;

  return (
    <>
      <TextField
        label={t('deliverOrder.serial')}
        required
        maxLength={30}
        autoCapitalize="characters"
        autoComplete="off"
        value={value.serialNumber}
        error={errors?.serialNumber}
        onChange={(event) => onChange({ ...value, serialNumber: event.target.value })}
      />
      <TextField
        label={t('deliverOrder.grossWeight')}
        hint={t('deliverOrder.grossWeightHint')}
        required
        inputMode="decimal"
        autoComplete="off"
        value={value.grossWeight}
        error={errors?.grossWeight}
        onChange={(event) => onChange({ ...value, grossWeight: event.target.value })}
      />
      <TextField
        label={t('deliverOrder.tareWeight')}
        hint={t('deliverOrder.tareWeightHint')}
        inputMode="decimal"
        autoComplete="off"
        value={value.tareWeight}
        error={errors?.tareWeight}
        onChange={(event) => onChange({ ...value, tareWeight: event.target.value })}
      />
    </>
  );
};
