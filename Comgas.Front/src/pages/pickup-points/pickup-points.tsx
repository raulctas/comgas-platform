import { MapPinOff, MessageCircle } from 'lucide-react';
import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Breadcrumbs } from 'components/breadcrumbs';
import { Button, ButtonLink } from 'components/button';
import { EmptyState } from 'components/empty-state';
import { PickupPointCard } from 'components/pickup-point-card';
import { SelectField } from 'components/select-field';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import type { PickupPoint } from 'interfaces/catalog';
import { useProducts } from 'queries/catalog';
import { useMunicipalities, useProvinces } from 'queries/coverage';
import { useAllPickupPoints } from 'queries/pickup-points';

import styles from './pickup-points.module.css';

const PROVINCE_PARAM = 'province';
const MUNICIPALITY_PARAM = 'municipality';

/**
 * Puntos de entrega abiertos: al entrar, todos por provincia; con el filtro, los de una
 * provincia o un municipio. La elección va en la URL (?province=…&municipality=…) para poder
 * compartir el enlace y volver atrás.
 * Si el municipio no tiene puntos, se muestran los de su provincia.
 */
export const PickupPoints = () => {
  const { t } = useTranslation();
  usePageTitle(t('pickupPointsPage.title'));
  const [searchParams, setSearchParams] = useSearchParams();
  const provinceId = searchParams.get(PROVINCE_PARAM) ?? '';
  const municipalityId = searchParams.get(MUNICIPALITY_PARAM) ?? '';

  const provinces = useProvinces();
  const municipalities = useMunicipalities(provinceId || undefined);
  const { data: products } = useProducts();

  const province = provinces.data?.find(({ id }) => id === provinceId);
  const municipality = municipalities.data?.find(({ id }) => id === municipalityId);
  const hasCoverage = Boolean(province?.hasCoverage);
  const municipalityWithoutPoints = Boolean(
    municipality && municipality.pickupPointsQuantity === 0,
  );
  const pickupPoints = useAllPickupPoints();
  /** Con una provincia en la URL se espera a saber cuál es, para no enseñar antes las demás. */
  const isReady = pickupPoints.isSuccess && !(provinceId && provinces.isPending);
  const visible = (pickupPoints.data ?? []).filter(
    (point) =>
      (!province || point.provinceName === province.name) &&
      (!municipality || municipalityWithoutPoints || point.municipalityName === municipality.name),
  );
  const visibleProvinces = [...new Set(visible.map(({ provinceName }) => provinceName))].sort(
    (a, b) => a.localeCompare(b, 'es'),
  );

  const serviceNames = useMemo(
    () => new Map((products ?? []).map(({ id, slug }) => [id, t(`products.items.${slug}.name`)])),
    [products, t],
  );

  const choose = (values: { province?: string; municipality?: string }) => {
    const next = new URLSearchParams();
    if (values.province) {
      next.set(PROVINCE_PARAM, values.province);
    }
    if (values.municipality) {
      next.set(MUNICIPALITY_PARAM, values.municipality);
    }
    setSearchParams(next);
  };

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

  const contactLink = <Link to={routes.contact}>{t('pickupPointsPage.contactLink')}</Link>;

  const grid = (points: PickupPoint[], headingLevel: 3 | 4) => (
    <ul className={styles.grid}>
      {points.map((point) => (
        <li key={point.id}>
          <PickupPointCard
            pickupPoint={point}
            headingLevel={headingLevel}
            services={point.productIds
              .map((id) => serviceNames.get(id))
              .filter((name): name is string => Boolean(name))}
          />
        </li>
      ))}
    </ul>
  );

  return (
    <div className={styles.page}>
      <Breadcrumbs
        items={[
          { label: t('common.home'), to: routes.home },
          { label: t('pickupPointsPage.title') },
        ]}
      />

      <header className={styles.header}>
        <h1>{t('pickupPointsPage.title')}</h1>
        <p className={styles.lead}>{t('pickupPointsPage.lead')}</p>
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
        <div className={styles.filters}>
          <SelectField
            label={t('home.pickupFinder.province')}
            placeholder={t('pickupPointsPage.allProvinces')}
            options={provinceOptions}
            value={provinceId}
            disabled={provinces.isPending}
            onChange={(event) => choose({ province: event.target.value })}
          />
          <SelectField
            label={t('home.pickupFinder.municipality')}
            placeholder={t('home.pickupFinder.allMunicipalities')}
            options={municipalityOptions}
            value={municipalityId}
            disabled={!hasCoverage || municipalities.isPending}
            onChange={(event) => choose({ province: provinceId, municipality: event.target.value })}
          />
        </div>
      )}

      <div className={styles.results} aria-live="polite">
        {province && !hasCoverage && (
          <EmptyState
            icon={<MapPinOff aria-hidden="true" size={32} />}
            title={t('home.pickupFinder.noCoverageTitle', { name: province.name })}
            text={t('pickupPointsPage.noCoverageText')}
            action={
              <ButtonLink
                to={routes.contact}
                variant="outline"
                iconStart={<MessageCircle aria-hidden="true" size={18} />}
              >
                {t('pickupPointsPage.contactLink')}
              </ButtonLink>
            }
          />
        )}

        {municipality && municipalityWithoutPoints && province && (
          <Alert
            variant="info"
            title={t('pickupPointsPage.noPointsTitle', { name: municipality.name })}
          >
            {t('pickupPointsPage.noPointsText', { province: province.name })} {contactLink}
          </Alert>
        )}

        {!isReady && !pickupPoints.isError && <Spinner label={t('home.pickupFinder.loading')} />}

        {pickupPoints.isError && (
          <Alert
            variant="error"
            title={t('pickupPointsPage.error')}
            action={
              <Button variant="outline" onClick={() => void pickupPoints.refetch()}>
                {t('common.retry')}
              </Button>
            }
          />
        )}

        {isReady && (!province || hasCoverage) && (
          <>
            <h2 className={styles.count}>
              {t('home.pickupFinder.count', { count: visible.length })}
            </h2>
            {province
              ? grid(visible, 3)
              : visibleProvinces.map((name) => (
                  <section key={name} className={styles.group}>
                    <h3>{name}</h3>
                    {grid(
                      visible.filter(({ provinceName }) => provinceName === name),
                      4,
                    )}
                  </section>
                ))}
          </>
        )}
      </div>

      <aside className={styles.help}>
        <h2>{t('pickupPointsPage.helpTitle')}</h2>
        <p>
          {t('pickupPointsPage.helpText')}{' '}
          <Link to={routes.contact}>{t('pickupPointsPage.helpLink')}</Link>.
        </p>
      </aside>
    </div>
  );
};
