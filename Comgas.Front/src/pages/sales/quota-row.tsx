import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { panelStyles } from 'components/panel';
import { TextField } from 'components/text-field';
import type { SalesQuota } from 'interfaces/sales';
import { ApiError } from 'libs/api/api-error';
import { formatDay, localized, todayInCuba } from 'libs/format';
import { useSetSalesQuota } from 'queries/sales';

import styles from './sales.module.css';

/** El límite de la API. */
const MAX_QUANTITY = 100_000;

/** Un producto en un punto: lo que queda, lo reservado sin pagar, lo vendido y cómo cambiarlo. */
export const QuotaRow = ({
  quota,
  onSaved,
}: {
  quota: SalesQuota;
  onSaved: (text: string | null) => void;
}) => {
  const { t, i18n } = useTranslation();
  const [isEditing, setIsEditing] = useState(false);
  const [units, setUnits] = useState('');
  const [error, setError] = useState<string>();
  const save = useSetSalesQuota(quota);
  const names = { product: localized(quota.productName, i18n.language), point: quota.pointName };

  const isWrongDate = save.isError && ApiError.from(save.error).code === 'InvalidBackOnSaleDate';

  const close = () => {
    setIsEditing(false);
    setError(undefined);
    save.reset();
  };

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const text = units.trim();
    const date = new FormData(event.currentTarget).get('backOnSaleOn');
    if (!/^\d{1,6}$/.test(text) || Number(text) > MAX_QUANTITY) {
      setError(t('sales.quotas.invalid'));
      return;
    }
    setError(undefined);
    save.mutate(
      { availableQuantity: Number(text), backOnSaleOn: date ? String(date) : null },
      {
        onSuccess: () => {
          close();
          onSaved(t('sales.quotas.saved', names));
        },
      },
    );
  };

  return (
    <li className={styles.quota}>
      <h3>{names.product}</h3>
      <dl className={styles.figures}>
        <div>
          <dt>{t('sales.quotas.left')}</dt>
          <dd className={quota.available ? undefined : styles.soldOut}>
            {quota.available === null
              ? t('sales.quotas.notSet')
              : quota.available || t('sales.quotas.soldOut')}
          </dd>
          {quota.backOnSaleOn && (
            <dd className={panelStyles.meta}>
              {t('sales.quotas.backOn', { date: formatDay(quota.backOnSaleOn, i18n.language) })}
            </dd>
          )}
        </div>
        <div>
          <dt>{t('sales.quotas.awaiting')}</dt>
          <dd>{quota.awaitingPayment}</dd>
        </div>
        <div>
          <dt>{t('sales.quotas.sold')}</dt>
          <dd>{quota.sold}</dd>
        </div>
      </dl>
      {isEditing ? (
        <form className={`${panelStyles.form} ${styles.form}`} noValidate onSubmit={submit}>
          <TextField
            label={t('sales.quotas.newQuantity')}
            name="quantity"
            inputMode="numeric"
            autoComplete="off"
            required
            autoFocus
            value={units}
            onChange={({ target }) => setUnits(target.value)}
            error={error}
          />
          {/^0+$/.test(units.trim()) && (
            <TextField
              label={t('sales.quotas.backOnSaleOn')}
              hint={t('sales.quotas.backOnSaleHint')}
              name="backOnSaleOn"
              type="date"
              min={todayInCuba()}
              defaultValue={quota.backOnSaleOn ?? ''}
              error={isWrongDate ? t('sales.quotas.invalidDate') : undefined}
            />
          )}
          {save.isError && !isWrongDate && (
            <Alert variant="error">
              {t(
                `sales.quotas.${ApiError.from(save.error).status === 409 ? 'conflict' : 'saveError'}`,
              )}
            </Alert>
          )}
          <div className={panelStyles.actions}>
            <Button type="submit" isLoading={save.isPending}>
              {t('sales.quotas.save')}
            </Button>
            <Button variant="ghost" disabled={save.isPending} onClick={close}>
              {t('sales.quotas.cancel')}
            </Button>
          </div>
        </form>
      ) : (
        <Button
          variant="outline"
          aria-label={t('sales.quotas.changeOf', names)}
          onClick={() => {
            onSaved(null);
            setUnits(String(quota.available ?? ''));
            setIsEditing(true);
          }}
        >
          {t('sales.quotas.change')}
        </Button>
      )}
    </li>
  );
};
