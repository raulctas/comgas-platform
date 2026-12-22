import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import type { ManagedProduct } from 'interfaces/managed-products';
import { ApiError } from 'libs/api/api-error';
import { formatMoney } from 'libs/format';
import { useUpdateProduct } from 'queries/managed-products';

import styles from '../managed-orders/managed-orders.module.css';

/** Los límites de la API. */
const MIN_PRICE = 0.01;
const MAX_PRICE = 10_000;

/**
 * Con coma o con punto, y dos decimales como máximo: «1.000» no vale, porque no se sabe si es uno o
 * mil. null si no es un precio válido.
 */
const parsePrice = (text: string) => {
  const value = text.trim();
  if (!/^\d{1,5}([.,]\d{1,2})?$/.test(value)) {
    return null;
  }
  const price = Number(value.replace(',', '.'));
  return price >= MIN_PRICE && price <= MAX_PRICE ? price : null;
};

type Change = { price: number; isActive: boolean };

/** Un producto con su precio. Cada cambio se confirma, porque se ve en la web. */
export const ProductRow = ({ product }: { product: ManagedProduct }) => {
  const { t, i18n } = useTranslation();
  const [isEditing, setIsEditing] = useState(false);
  const [error, setError] = useState<string>();
  const [change, setChange] = useState<Change | null>(null);
  const [notice, setNotice] = useState<{ variant: 'success' | 'error'; text: string } | null>(null);
  const update = useUpdateProduct(product.productId);
  const name = t(`products.items.${product.slug}.name`);
  const money = (amount: number) =>
    formatMoney({ amount, currency: product.price.currency }, i18n.language);

  const close = () => {
    setIsEditing(false);
    setChange(null);
    setError(undefined);
  };

  const review = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const price = parsePrice(String(new FormData(event.currentTarget).get('price')));
    if (price === null) {
      setError(t('managedProducts.invalidPrice'));
    } else if (price === product.price.amount) {
      setError(t('managedProducts.samePrice'));
    } else {
      setIsEditing(false);
      setChange({ price, isActive: product.isActive });
    }
  };

  const save = async (next: Change) => {
    try {
      await update.mutateAsync({ ...next, rowVersion: product.rowVersion });
      setNotice({ variant: 'success', text: t('managedProducts.saved') });
    } catch (failure) {
      const isConflict = ApiError.from(failure).status === 409;
      setNotice({
        variant: 'error',
        text: t(`managedProducts.${isConflict ? 'conflict' : 'saveError'}`),
      });
    }
    close();
  };

  const confirmText = ({ price, isActive }: Change) => {
    if (isActive !== product.isActive) {
      return t(`managedProducts.confirm.${isActive ? 'resume' : 'stop'}`, { name });
    }
    return t('managedProducts.confirm.price', {
      name,
      from: money(product.price.amount),
      to: money(price),
    });
  };

  return (
    <li className={`${styles.row} ${styles.product}`}>
      <div className={styles.person}>
        <div className={styles.rowMain}>
          <h2 className={styles.holder}>{name}</h2>
          <span className={styles.total}>{money(product.price.amount)}</span>
        </div>
        <span className={`${styles.status} ${product.isActive ? styles.ready : styles.closed}`}>
          {t(`managedProducts.${product.isActive ? 'onSale' : 'notOnSale'}`)}
        </span>
      </div>

      {notice && <Alert variant={notice.variant}>{notice.text}</Alert>}

      {change && (
        <div className={styles.changeForm}>
          <p>{confirmText(change)}</p>
          <div className={styles.actions}>
            <Button isLoading={update.isPending} onClick={() => void save(change)}>
              {t('managedProducts.confirm.submit')}
            </Button>
            <Button variant="ghost" disabled={update.isPending} onClick={close}>
              {t('managedProducts.cancel')}
            </Button>
          </div>
        </div>
      )}

      {isEditing && (
        <form className={styles.changeForm} noValidate onSubmit={review}>
          <TextField
            label={t('managedProducts.newPrice', { currency: product.price.currency })}
            name="price"
            inputMode="decimal"
            autoComplete="off"
            required
            error={error}
          />
          <div className={styles.actions}>
            <Button type="submit">{t('managedProducts.continue')}</Button>
            <Button variant="ghost" onClick={close}>
              {t('managedProducts.cancel')}
            </Button>
          </div>
        </form>
      )}

      {!isEditing && !change && (
        <div className={styles.actions}>
          <Button
            variant="outline"
            aria-label={t('managedProducts.changePriceOf', { name })}
            onClick={() => {
              setNotice(null);
              setIsEditing(true);
            }}
          >
            {t('managedProducts.changePrice')}
          </Button>
          <Button
            variant="ghost"
            aria-label={t(`managedProducts.${product.isActive ? 'stopOf' : 'resumeOf'}`, { name })}
            onClick={() => {
              setNotice(null);
              setChange({ price: product.price.amount, isActive: !product.isActive });
            }}
          >
            {t(`managedProducts.${product.isActive ? 'stop' : 'resume'}`)}
          </Button>
        </div>
      )}
    </li>
  );
};
