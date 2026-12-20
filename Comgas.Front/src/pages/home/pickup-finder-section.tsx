import { MapPinOff } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PickupPointCard } from 'components/pickup-point-card';
import { SelectField } from 'components/select-field';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { useMunicipalities, useProvinces } from 'queries/coverage';
import { usePickupPoints } from 'queries/pickup-points';

import styles from './home.module.css';

/** Buscador de puntos de entrega: provincia, municipio (opcional) y los puntos que hay. */
export const PickupFinderSection = () => {
  const { t } = useTranslation();
  const [provinceId, setProvinceId] = useState('');
  const [municipalityId, setMunicipalityId] = useState('');

  const provinces = useProvinces();
  const municipalities = useMunicipalities(provinceId || undefined);
  const province = provinces.data?.find(({ id }) => id === provinceId);
  const hasCoverage = Boolean(province?.hasCoverage);
  const pickupPoints = usePickupPoints(
    hasCoverage ? (municipalityId ? { municipalityId } : { provinceId }) : {},
  );

  // Solo se ofrecen las provincias con servicio y los municipios con puntos de entrega.
  const provinceOptions = (provinces.data ?? [])
    .filter(({ hasCoverage: covered }) => covered)
    .map(({ id, name }) => ({ value: id, label: name }));
  const municipalityOptions = (municipalities.data ?? [])
    .filter(({ pickupPointsQuantity }) => pickupPointsQuantity > 0)
    .map(({ id, name, pickupPointsQuantity }) => ({
      value: id,
      label: t('home.pickupFinder.municipalityOption', { name, count: pickupPointsQuantity }),
    }));

  return (
    <section className={styles.section} aria-labelledby="home-pickup">
      <div className={styles.container}>
        <header className={styles.sectionHeader}>
          <p className={styles.eyebrow}>{t('home.pickupFinder.eyebrow')}</p>
          <h2 id="home-pickup">{t('home.pickupFinder.title')}</h2>
          <p className={styles.sectionLead}>{t('home.pickupFinder.lead')}</p>
        </header>

        {provinces.isError ? (
          <Alert
            variant="error"
            title={t('home.pickupFinder.error')}
            action={
              <Button variant="outline" onClick={() => void provinces.refetch()}>
                {t('common.retry')}
              </Button>
            }
          />
        ) : (
          <div className={styles.finderFields}>
            <SelectField
              label={t('home.pickupFinder.province')}
              placeholder={t('home.pickupFinder.provincePlaceholder')}
              options={provinceOptions}
              value={provinceId}
              disabled={provinces.isPending}
              onChange={(event) => {
                setProvinceId(event.target.value);
                setMunicipalityId('');
              }}
            />
            <SelectField
              label={t('home.pickupFinder.municipality')}
              placeholder={t('home.pickupFinder.allMunicipalities')}
              options={municipalityOptions}
              value={municipalityId}
              disabled={!hasCoverage || municipalities.isPending}
              onChange={(event) => setMunicipalityId(event.target.value)}
            />
          </div>
        )}

        <div className={styles.finderResults} aria-live="polite">
          {!provinceId && <p className={styles.finderHint}>{t('home.pickupFinder.hint')}</p>}

          {province && !hasCoverage && (
            <EmptyState
              icon={<MapPinOff aria-hidden="true" size={32} />}
              title={t('home.pickupFinder.noCoverageTitle', { name: province.name })}
              text={t('home.pickupFinder.noCoverageText')}
            />
          )}

          {hasCoverage && pickupPoints.isPending && (
            <Spinner label={t('home.pickupFinder.loading')} />
          )}

          {hasCoverage && pickupPoints.data && (
            <>
              <p className={styles.finderCount}>
                {t('home.pickupFinder.count', { count: pickupPoints.data.length })}
              </p>
              <ul className={styles.pointGrid}>
                {pickupPoints.data.map((point) => (
                  <li key={point.id}>
                    <PickupPointCard pickupPoint={point} />
                  </li>
                ))}
              </ul>
            </>
          )}
        </div>

        <p className={styles.sectionFooter}>
          <Link to={routes.pickupPoints}>{t('home.pickupFinder.allCta')}</Link>
        </p>
      </div>
    </section>
  );
};
