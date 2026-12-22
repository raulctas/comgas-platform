import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { SelectField } from 'components/select-field';
import type { ManagedMunicipality } from 'interfaces/managed-pickup-points';
import { useUpdateCoverage } from 'queries/managed-pickup-points';

import styles from '../managed-orders/managed-orders.module.css';

/** Da servicio en un municipio que aún no lo tiene. */
export const AddMunicipality = ({ municipalities }: { municipalities: ManagedMunicipality[] }) => {
  const { t } = useTranslation();
  const [provinceId, setProvinceId] = useState('');
  const [municipalityId, setMunicipalityId] = useState('');
  const [added, setAdded] = useState<ManagedMunicipality>();
  const update = useUpdateCoverage();
  const available = municipalities.filter(({ isActive }) => !isActive);
  const provinces = [
    ...new Map(available.map((item) => [item.provinceId, item.provinceName])).entries(),
  ];

  const submit = (event: FormEvent) => {
    event.preventDefault();
    const municipality = available.find(({ id }) => id === municipalityId);
    if (!municipality) {
      return;
    }
    setAdded(undefined);
    update.mutate(
      { id: municipality.id, isActive: true },
      {
        onSuccess: () => {
          setAdded(municipality);
          setMunicipalityId('');
        },
      },
    );
  };

  return (
    <form className={styles.changeForm} onSubmit={submit}>
      <h2>{t('managedMunicipalities.addTitle')}</h2>
      <div className={styles.filters}>
        <SelectField
          label={t('managedMunicipalities.province')}
          placeholder={t('managedMunicipalities.chooseProvince')}
          options={provinces.map(([value, label]) => ({ value, label }))}
          value={provinceId}
          onChange={(event) => {
            setProvinceId(event.target.value);
            setMunicipalityId('');
          }}
        />
        <SelectField
          label={t('managedPoints.municipality')}
          placeholder={t('managedPoints.chooseMunicipality')}
          options={available
            .filter((item) => item.provinceId === provinceId)
            .map(({ id, name }) => ({ value: id, label: name }))}
          value={municipalityId}
          disabled={!provinceId}
          onChange={(event) => setMunicipalityId(event.target.value)}
        />
      </div>
      <div className={styles.actions}>
        <Button type="submit" disabled={!municipalityId} isLoading={update.isPending}>
          {t('managedMunicipalities.add')}
        </Button>
      </div>
      {update.isError && <Alert variant="error">{t('managedMunicipalities.saveError')}</Alert>}
      {added && (
        <Alert variant="success">
          {t(`managedMunicipalities.${added.openPoints > 0 ? 'added' : 'addedWithoutPoint'}`, {
            name: added.name,
          })}
        </Alert>
      )}
    </form>
  );
};
