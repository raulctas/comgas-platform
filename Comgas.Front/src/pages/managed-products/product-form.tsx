import { FormEvent, ReactNode, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { panelStyles } from 'components/panel';
import { SelectField } from 'components/select-field';
import { TextField } from 'components/text-field';
import { TextareaField } from 'components/textarea-field';
import type { ManagedProduct } from 'interfaces/managed-products';
import { ApiError } from 'libs/api/api-error';
import type { Schemas } from 'libs/api/schemas';
import { useCreateProduct, useUpdateProductTexts } from 'queries/managed-products';

import { parsePrice } from './parse-price';

const TYPES: Schemas['ProductType'][] = ['InstallationModule', 'NewCylinderWithGas', 'Refill'];

/** Nombre y descripción, en los dos idiomas de la web. */
const ProductFields = ({ product }: { product?: ManagedProduct }) => {
  const { t } = useTranslation();
  return (
    <>
      <TextField
        label={t('managedProducts.form.name')}
        name="name"
        autoComplete="off"
        minLength={2}
        maxLength={120}
        required
        defaultValue={product?.name.es}
      />
      <TextareaField
        label={t('managedProducts.form.description')}
        name="description"
        rows={3}
        minLength={5}
        maxLength={500}
        required
        defaultValue={product?.description.es}
      />
      <TextField
        label={t('managedProducts.form.nameEnglish')}
        name="nameEnglish"
        autoComplete="off"
        minLength={2}
        maxLength={120}
        required
        defaultValue={product?.name.en}
      />
      <TextareaField
        label={t('managedProducts.form.descriptionEnglish')}
        name="descriptionEnglish"
        rows={3}
        minLength={5}
        maxLength={500}
        required
        defaultValue={product?.description.en}
      />
    </>
  );
};

const textsOf = (data: FormData) => {
  const text = (field: string) => String(data.get(field)).trim();
  return {
    name: text('name'),
    nameEnglish: text('nameEnglish'),
    description: text('description'),
    descriptionEnglish: text('descriptionEnglish'),
  };
};

interface FormShellProps {
  submitLabel: string;
  isPending: boolean;
  error: string | null;
  onClose: () => void;
  onSubmit: (data: FormData) => void;
  children: ReactNode;
}

const FormShell = ({
  submitLabel,
  isPending,
  error,
  onClose,
  onSubmit,
  children,
}: FormShellProps) => {
  const { t } = useTranslation();
  return (
    <form
      className={panelStyles.form}
      onSubmit={(event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        onSubmit(new FormData(event.currentTarget));
      }}
    >
      {children}
      {error && <Alert variant="error">{error}</Alert>}
      <div className={panelStyles.actions}>
        <Button type="submit" isLoading={isPending}>
          {submitLabel}
        </Button>
        <Button variant="ghost" disabled={isPending} onClick={onClose}>
          {t('managedProducts.cancel')}
        </Button>
      </div>
    </form>
  );
};

/** Un producto nuevo: queda a la venta y en todos los puntos de entrega. */
export const NewProductForm = ({
  onClose,
  onSaved,
}: {
  onClose: () => void;
  onSaved: (name: string) => void;
}) => {
  const { t } = useTranslation();
  const create = useCreateProduct();
  const [priceError, setPriceError] = useState<string>();

  return (
    <FormShell
      submitLabel={t('managedProducts.form.create')}
      isPending={create.isPending}
      error={create.isError ? t('managedProducts.saveError') : null}
      onClose={onClose}
      onSubmit={(data) => {
        const price = parsePrice(String(data.get('price')));
        setPriceError(price === null ? t('managedProducts.invalidPrice') : undefined);
        if (price !== null) {
          const texts = textsOf(data);
          const type = String(data.get('type')) as Schemas['ProductType'];
          create.mutate({ ...texts, type, price }, { onSuccess: () => onSaved(texts.name) });
        }
      }}
    >
      <SelectField
        label={t('managedProducts.form.type')}
        hint={t('managedProducts.form.typeHint')}
        name="type"
        options={TYPES.map((value) => ({ value, label: t(`managedProducts.types.${value}`) }))}
      />
      <ProductFields />
      <TextField
        label={t('managedProducts.form.price', { currency: 'USD' })}
        name="price"
        inputMode="decimal"
        autoComplete="off"
        required
        error={priceError}
      />
    </FormShell>
  );
};

/** Corrige el nombre y la descripción. */
export const EditProductForm = ({
  product,
  onClose,
  onSaved,
}: {
  product: ManagedProduct;
  onClose: () => void;
  onSaved: () => void;
}) => {
  const { t } = useTranslation();
  const update = useUpdateProductTexts(product.productId);
  // La de cuando se abrió: si otra persona lo cambia después, la API avisa.
  const [rowVersion] = useState(product.rowVersion);
  const isConflict = ApiError.from(update.error).status === 409;

  return (
    <FormShell
      submitLabel={t('people.save')}
      isPending={update.isPending}
      error={update.isError ? t(`managedProducts.${isConflict ? 'conflict' : 'saveError'}`) : null}
      onClose={onClose}
      onSubmit={(data) => update.mutate({ ...textsOf(data), rowVersion }, { onSuccess: onSaved })}
    >
      <ProductFields product={product} />
    </FormShell>
  );
};
