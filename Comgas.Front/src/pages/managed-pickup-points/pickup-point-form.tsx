import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { panelStyles } from 'components/panel';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { TextareaField } from 'components/textarea-field';
import { routes } from 'constants/routes';
import type { OpeningHour, WeekDay } from 'interfaces/catalog';
import type { ManagedMunicipality, ManagedPickupPoint } from 'interfaces/managed-pickup-points';
import type { ManagedProduct } from 'interfaces/managed-products';
import { ApiError } from 'libs/api/api-error';
import { capitalize, formatWeekDay, localized } from 'libs/format';
import {
  type PickupPointInput,
  useCreatePickupPoint,
  useUpdatePickupPoint,
} from 'queries/managed-pickup-points';

import styles from './pickup-point-form.module.css';

const WEEK: WeekDay[] = [
  'monday',
  'tuesday',
  'wednesday',
  'thursday',
  'friday',
  'saturday',
  'sunday',
];

/** Así empiezan las direcciones de arranque: con una de estas, los datos no están confirmados. */
const PENDING_ADDRESS = 'Dirección pendiente';

const PHONE = /^\+?[\d\s()-]{6,20}$/;

type Errors = Partial<
  Record<'municipality' | 'name' | 'address' | 'phone' | 'hours' | 'products', string>
>;

type PickupPointFormProps = {
  /** Sin él, se crea uno. */
  point?: ManagedPickupPoint;
  /** Los que tienen servicio. */
  municipalities: ManagedMunicipality[];
  products: ManagedProduct[];
};

/** Los datos de un punto: dónde está, cuándo abre y qué se recoge. */
export const PickupPointForm = ({ point, municipalities, products }: PickupPointFormProps) => {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  /** El municipio al que se acaba de dar servicio. */
  const initialMunicipality = useSearchParams()[0].get('municipality') ?? '';
  const create = useCreatePickupPoint();
  const update = useUpdatePickupPoint(point?.id ?? '');
  const { isPending, error: failure } = point ? update : create;
  /** La del punto al abrir la ficha: si alguien lo cambia mientras tanto, la API avisa. */
  const [rowVersion] = useState(point?.rowVersion ?? 0);
  const [hours, setHours] = useState<OpeningHour[]>(point?.openingHours ?? []);
  const [productIds, setProductIds] = useState<string[]>(
    point?.productIds ?? products.map((product) => product.productId),
  );
  const [errors, setErrors] = useState<Errors>({});

  const setDay = (weekDay: WeekDay, day: Partial<OpeningHour> | null) =>
    setHours((current) =>
      WEEK.flatMap((item) => {
        const existing = current.find((hour) => hour.weekDay === item);
        if (item !== weekDay) {
          return existing ?? [];
        }
        return day
          ? { ...(existing ?? { weekDay, opensAt: '08:00', closesAt: '16:00' }), ...day }
          : [];
      }),
    );

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const text = (field: string) => String(data.get(field) ?? '').trim();
    const municipalityId = text('municipality');
    const input: PickupPointInput = {
      name: text('name'),
      address: text('address'),
      directions: text('directions') || null,
      phone: text('phone') || null,
      openingHours: hours,
      productIds,
      isProvisional: !data.has('confirmed'),
    };

    const found: Errors = {};
    if (!point && !municipalityId) {
      found.municipality = t('managedPoints.errors.municipality');
    }
    if (input.name.length < 2) {
      found.name = t('managedPoints.errors.name');
    }
    if (input.address.length < 5) {
      found.address = t('managedPoints.errors.address');
    } else if (!input.isProvisional && input.address.startsWith(PENDING_ADDRESS)) {
      found.address = t('managedPoints.errors.pendingAddress');
    }
    if (input.phone && !PHONE.test(input.phone)) {
      found.phone = t('managedPoints.errors.phone');
    }
    if (hours.length === 0) {
      found.hours = t('managedPoints.errors.noDays');
    } else if (hours.some((day) => !day.opensAt || !day.closesAt || day.opensAt >= day.closesAt)) {
      found.hours = t('managedPoints.errors.hours');
    }
    if (productIds.length === 0) {
      found.products = t('managedPoints.errors.products');
    }
    setErrors(found);
    if (Object.keys(found).length > 0) {
      return;
    }

    try {
      await (point
        ? update.mutateAsync({ ...input, isActive: point.isActive, rowVersion })
        : create.mutateAsync({ ...input, municipalityId }));
      navigate(routes.accountPickupPoints, { state: { saved: input.name } });
    } catch {
      // El error se muestra junto a los botones.
    }
  };

  return (
    <form className={panelStyles.form} noValidate onSubmit={submit}>
      {point ? (
        <p>
          {point.municipalityName}, {point.provinceName}
        </p>
      ) : (
        <SelectField
          label={t('managedPoints.municipality')}
          hint={t('managedPoints.municipalityHint')}
          name="municipality"
          defaultValue={initialMunicipality}
          placeholder={t('managedPoints.chooseMunicipality')}
          options={municipalities.map(({ id, name, provinceName }) => ({
            value: id,
            label: `${name}, ${provinceName}`,
          }))}
          required
          error={errors.municipality}
        />
      )}
      <TextField
        label={t('managedPoints.name')}
        name="name"
        maxLength={120}
        defaultValue={point?.name}
        required
        error={errors.name}
      />
      <TextField
        label={t('managedPoints.address')}
        name="address"
        maxLength={250}
        defaultValue={point?.address}
        required
        error={errors.address}
      />
      <TextareaField
        label={t('managedPoints.directions')}
        hint={t('managedPoints.directionsHint')}
        name="directions"
        rows={2}
        maxLength={500}
        defaultValue={point?.directions ?? ''}
      />
      <TextField
        label={t('managedPoints.phone')}
        name="phone"
        type="tel"
        maxLength={20}
        defaultValue={point?.phone ?? ''}
        error={errors.phone}
      />

      <fieldset className={panelStyles.group}>
        <legend>{t('managedPoints.hours')}</legend>
        <p className={panelStyles.meta}>{t('managedPoints.hoursHint')}</p>
        {errors.hours && <Alert variant="error">{errors.hours}</Alert>}
        {WEEK.map((weekDay) => {
          const day = hours.find((hour) => hour.weekDay === weekDay);
          const name = capitalize(formatWeekDay(weekDay, i18n.language), i18n.language);
          return (
            <div key={weekDay} className={styles.day}>
              <CheckboxField
                label={name}
                checked={Boolean(day)}
                onChange={(event) => setDay(weekDay, event.target.checked ? {} : null)}
              />
              {day ? (
                <div className={styles.times}>
                  <TextField
                    label={t('managedPoints.opensAt', { day: name })}
                    hideLabel
                    type="time"
                    value={day.opensAt}
                    onChange={(event) => setDay(weekDay, { opensAt: event.target.value })}
                  />
                  <span aria-hidden="true">–</span>
                  <TextField
                    label={t('managedPoints.closesAt', { day: name })}
                    hideLabel
                    type="time"
                    value={day.closesAt}
                    onChange={(event) => setDay(weekDay, { closesAt: event.target.value })}
                  />
                </div>
              ) : (
                <span className={panelStyles.meta}>{t('managedPoints.dayClosed')}</span>
              )}
            </div>
          );
        })}
      </fieldset>

      <fieldset className={panelStyles.group}>
        <legend>{t('managedPoints.products')}</legend>
        {errors.products && <Alert variant="error">{errors.products}</Alert>}
        {products.map((product) => (
          <CheckboxField
            key={product.productId}
            label={localized(product.name, i18n.language)}
            hint={product.isActive ? undefined : t('managedProducts.notOnSale')}
            checked={productIds.includes(product.productId)}
            onChange={(event) =>
              setProductIds((current) =>
                event.target.checked
                  ? [...current, product.productId]
                  : current.filter((id) => id !== product.productId),
              )
            }
          />
        ))}
      </fieldset>

      <CheckboxField
        label={t('managedPoints.confirmed')}
        hint={t('managedPoints.confirmedHint')}
        name="confirmed"
        defaultChecked={point ? !point.isProvisional : false}
      />

      {Object.keys(errors).length > 0 && (
        <Alert variant="error">{t('managedPoints.errors.review')}</Alert>
      )}
      {failure && (
        <Alert variant="error">
          {t(
            `managedPoints.${ApiError.from(failure).status === 409 && point ? 'formConflict' : 'saveError'}`,
          )}
        </Alert>
      )}
      <div className={panelStyles.actions}>
        <Button type="submit" isLoading={isPending}>
          {t(`managedPoints.${point ? 'save' : 'create'}`)}
        </Button>
        <ButtonLink variant="ghost" to={routes.accountPickupPoints}>
          {t('managedPoints.cancel')}
        </ButtonLink>
      </div>
    </form>
  );
};
