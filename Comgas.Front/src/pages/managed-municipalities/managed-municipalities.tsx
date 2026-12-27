import { useState } from 'react';
import { MapPin, Plus } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { PageLoader } from 'components/page-loader';
import { PanelCount, PanelEmpty, PanelFilters, PanelPage, panelStyles } from 'components/panel';
import { SelectField } from 'components/select-field';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { ManagedMunicipality } from 'interfaces/managed-pickup-points';
import { StaffOnly } from 'pages/managed-orders';
import { useManagedMunicipalities } from 'queries/managed-pickup-points';

import { MunicipalityRow } from './municipality-row';

/** El primero es el que sale al entrar. */
const FILTERS: Record<string, (municipality: ManagedMunicipality) => boolean> = {
  withService: ({ isActive }) => isActive,
  missingPoint: ({ isActive, openPoints }) => isActive && openPoints === 0,
  withoutService: ({ isActive }) => !isActive,
  all: () => true,
};

const MunicipalitiesList = () => {
  const { t } = useTranslation();
  /** El último al que se ha dado servicio: ya no sale en «Sin servicio». */
  const [added, setAdded] = useState<ManagedMunicipality>();
  const municipalities = useManagedMunicipalities();
  const [params, setParams] = useSearchParams();
  const all = municipalities.data ?? [];
  const provinces = [...new Map(all.map((item) => [item.provinceId, item.provinceName]))];
  const status = Object.keys(FILTERS).find((key) => key === params.get('status')) ?? 'withService';
  const provinceId = provinces.find(([id]) => id === params.get('province'))?.[0] ?? '';
  const inProvince = all.filter((item) => !provinceId || item.provinceId === provinceId);
  const found = inProvince.filter(FILTERS[status]);

  /** Lo mismo que el filtro, y quita el aviso anterior. */
  const filter = (next: { status?: string; province?: string }) => {
    setAdded(undefined);
    const query = new URLSearchParams();
    const values = { status, province: provinceId, ...next };
    Object.entries(values).forEach(([key, value]) => value && query.set(key, value));
    setParams(query);
  };
  usePageTitle(t('managedMunicipalities.title'));

  return (
    <PanelPage
      title={t('managedMunicipalities.title')}
      lead={t('managedMunicipalities.lead')}
      action={
        status !== 'withoutService' && (
          <Button
            iconStart={<Plus aria-hidden="true" />}
            onClick={() => filter({ status: 'withoutService' })}
          >
            {t('managedMunicipalities.addTitle')}
          </Button>
        )
      }
    >
      {municipalities.isPending && <PageLoader label={t('managedMunicipalities.loading')} />}
      {municipalities.isError && <Alert variant="error">{t('managedMunicipalities.error')}</Alert>}
      {municipalities.data && (
        <>
          <PanelFilters>
            <SelectField
              label={t('managedOrders.filters.status')}
              value={status}
              options={Object.entries(FILTERS).map(([value, matches]) => ({
                value,
                label: `${t(`managedMunicipalities.filters.${value}`)} (${inProvince.filter(matches).length})`,
              }))}
              onChange={({ target }) => filter({ status: target.value })}
            />
            <SelectField
              label={t('managedMunicipalities.filters.province')}
              placeholder={t('managedMunicipalities.filters.allProvinces')}
              value={provinceId}
              options={provinces.map(([value, label]) => ({ value, label }))}
              onChange={({ target }) => filter({ province: target.value })}
            />
          </PanelFilters>
          {found.length === 0 ? (
            <PanelEmpty
              icon={<MapPin />}
              title={t('managedOrders.filters.none')}
              onClear={params.size > 0 ? () => filter({ status: '', province: '' }) : undefined}
            />
          ) : (
            <PanelCount>
              {t(`managedMunicipalities.${status === 'withService' ? 'count' : 'countFound'}`, {
                count: found.length,
              })}
            </PanelCount>
          )}
          {added && (
            <Alert variant="success">
              {t(`managedMunicipalities.${added.openPoints > 0 ? 'added' : 'addedWithoutPoint'}`, {
                name: added.name,
              })}{' '}
              {added.openPoints === 0 && (
                <Link to={`${routes.accountPickupPointNew}?municipality=${added.id}`}>
                  {t('managedMunicipalities.addPointIn', { name: added.name })}
                </Link>
              )}
            </Alert>
          )}
          <ul className={panelStyles.list}>
            {found.map((municipality) => (
              <MunicipalityRow
                key={municipality.id}
                municipality={municipality}
                onAdded={setAdded}
              />
            ))}
          </ul>
        </>
      )}
    </PanelPage>
  );
};

/** /account/municipalities: dónde hay servicio (solo administradores). */
export const ManagedMunicipalities = () => (
  <StaffOnly roles={['Administrator']}>
    <MunicipalitiesList />
  </StaffOnly>
);
