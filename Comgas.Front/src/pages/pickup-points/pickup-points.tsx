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
import { useProducts } from 'queries/catalog';
import { useMunicipalities, useProvinces } from 'queries/coverage';
import { usePickupPoints } from 'queries/pickup-points';

import styles from './pickup-points.module.css';

const PROVINCE_PARAM = 'province';
const MUNICIPALITY_PARAM = 'municipality';

/**
 * Puntos de entrega por provincia y municipio. La elección va en la URL
 * (?province=…&municipality=…) para poder compartir el enlace y volver atrás.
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
  const pickupPoints = usePickupPoints(
    !hasCoverage
      ? {}
      : municipality && !municipalityWithoutPoints
        ? { municipalityId }
        : { provinceId },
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

  const provinceOptions = (provinces.data ?? []).map(({ id, name, hasCoverage: covered }) => ({
    value: id,
    label: covered ? name : t('home.pickupFinder.withoutCoverage', { name }),
  }));
  const municipalityOptions = (municipalities.data ?? []).map(
    ({ id, name, pickupPointsQuantity }) => ({
      value: id,
      label:
        pickupPointsQuantity > 0
          ? t('home.pickupFinder.municipalityOption', { name, count: pickupPointsQuantity })
          : t('pickupPointsPage.municipalityWithoutPoints', { name }),
    }),
  );
  const coveredProvinces = (provinces.data ?? []).filter(({ hasCoverage: covered }) => covered);

  const contactLink = <Link to={routes.contact}>{t('pickupPointsPage.contactLink')}</Link>;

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
            placeholder={t('home.pickupFinder.provincePlaceholder')}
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
        {!provinceId && coveredProvinces.length > 0 && (
          <div className={styles.quick}>
            <p>{t('pickupPointsPage.quickTitle')}</p>
            <ul>
              {coveredProvinces.map(({ id, name }) => (
                <li key={id}>
                  <Button variant="outline" onClick={() => choose({ province: id })}>
                    {name}
                  </Button>
                </li>
              ))}
            </ul>
          </div>
        )}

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

        {hasCoverage && pickupPoints.isPending && (
          <Spinner label={t('home.pickupFinder.loading')} />
        )}

        {hasCoverage && pickupPoints.isError && (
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

        {hasCoverage && pickupPoints.data && (
          <>
            <h2 className={styles.count}>
              {t('home.pickupFinder.count', { count: pickupPoints.data.length })}
            </h2>
            <ul className={styles.grid}>
              {pickupPoints.data.map((point) => (
                <li key={point.id}>
                  <PickupPointCard
                    pickupPoint={point}
                    services={point.productIds
                      .map((id) => serviceNames.get(id))
                      .filter((name): name is string => Boolean(name))}
                  />
                </li>
              ))}
            </ul>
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
