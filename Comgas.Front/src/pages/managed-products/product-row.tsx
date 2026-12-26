import { FormEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { TextField } from 'components/text-field';
import type { ManagedProduct } from 'interfaces/managed-products';
import { ApiError } from 'libs/api/api-error';
import { formatMoney, localized } from 'libs/format';
import { useDeleteProduct, useUpdateProduct } from 'queries/managed-products';

import { parsePrice } from './parse-price';
import { EditProductForm } from './product-form';
import styles from '../managed-orders/managed-orders.module.css';

type Change = { price: number; isActive: boolean };

/** Un producto con su precio. Cada cambio se confirma, porque se ve en la web. */
export const ProductRow = ({
  product,
  onDeleted,
}: {
  product: ManagedProduct;
  onDeleted: (name: string) => void;
}) => {
  const { t, i18n } = useTranslation();
  const [isEditing, setIsEditing] = useState(false);
  const [error, setError] = useState<string>();
  const [change, setChange] = useState<Change | null>(null);
  const [notice, setNotice] = useState<{ variant: 'success' | 'error'; text: string } | null>(null);
  const update = useUpdateProduct(product.productId);
  const name = localized(product.name, i18n.language);
  const [mode, setMode] = useState<'texts' | 'delete' | null>(null);
  const remove = useDeleteProduct(product.productId);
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

      {mode === 'texts' && (
        <EditProductForm
          product={product}
          onClose={() => setMode(null)}
          onSaved={() => {
            setMode(null);
            setNotice({ variant: 'success', text: t('managedProducts.saved') });
          }}
        />
      )}

      {mode === 'delete' && (
        <div className={styles.changeForm}>
          <p>{t('managedProducts.confirm.delete', { name })}</p>
          {remove.isError && <Alert variant="error">{t('managedProducts.saveError')}</Alert>}
          <div className={styles.actions}>
            <Button
              variant="danger"
              isLoading={remove.isPending}
              onClick={() => remove.mutate(undefined, { onSuccess: () => onDeleted(name) })}
            >
              {t('people.actions.delete')}
            </Button>
            <Button variant="ghost" disabled={remove.isPending} onClick={() => setMode(null)}>
              {t('managedProducts.cancel')}
            </Button>
          </div>
        </div>
      )}

      {!isEditing && !change && !mode && (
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
            variant="outline"
            aria-label={t('people.editOf', { name })}
            onClick={() => {
              setNotice(null);
              setMode('texts');
            }}
          >
            {t('people.edit')}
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
          <Button
            variant="ghost"
            aria-label={`${t('people.actions.delete')}: ${name}`}
            onClick={() => {
              setNotice(null);
              remove.reset();
              setMode('delete');
            }}
          >
            {t('people.actions.delete')}
          </Button>
        </div>
      )}
    </li>
  );
};
