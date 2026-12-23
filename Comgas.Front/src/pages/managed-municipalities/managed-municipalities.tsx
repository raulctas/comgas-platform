import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { PageLoader } from 'components/page-loader';
import { usePageTitle } from 'hooks/use-page-title';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedMunicipalities } from 'queries/managed-pickup-points';

import { AddMunicipality } from './add-municipality';
import { MunicipalityRow } from './municipality-row';

import styles from '../managed-orders/managed-orders.module.css';

const MunicipalitiesList = () => {
  const { t } = useTranslation();
  const municipalities = useManagedMunicipalities();
  const served = municipalities.data?.filter(({ isActive }) => isActive) ?? [];
  usePageTitle(t('managedMunicipalities.title'));

  return (
    <div className={styles.page}>
      <h1>{t('managedMunicipalities.title')}</h1>
      <p className={styles.productsLead}>{t('managedMunicipalities.lead')}</p>
      {municipalities.isPending && <PageLoader label={t('managedMunicipalities.loading')} />}
      {municipalities.isError && <Alert variant="error">{t('managedMunicipalities.error')}</Alert>}
      {municipalities.data && (
        <>
          <AddMunicipality municipalities={municipalities.data} />
          <p className={styles.count}>
            {t('managedMunicipalities.count', { count: served.length })}
          </p>
          <ul className={styles.list}>
            {served.map((municipality) => (
              <MunicipalityRow key={municipality.id} municipality={municipality} />
            ))}
          </ul>
        </>
      )}
    </div>
  );
};

/** /account/municipalities: dónde hay servicio (solo administradores). */
export const ManagedMunicipalities = () => (
  <StaffOnly administratorOnly>
    <MunicipalitiesList />
  </StaffOnly>
);
