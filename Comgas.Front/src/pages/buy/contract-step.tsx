import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowRight, FileText, Search } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { Spinner } from 'components/spinner';
import { TextField } from 'components/text-field';
import { routes } from 'constants/routes';
import { CONTRACTS, UNKNOWN_CONTRACT_NUMBER } from 'data/contracts';
import type { PurchaseOptions } from 'interfaces/catalog';
import { ApiError } from 'libs/api/api-error';
import { ContractNumberForm, contractNumberSchema, translateError } from 'libs/validation';

import styles from './buy.module.css';

/** Contratos de ejemplo de la demostración, uno por cada caso de la compra. */
const SAMPLES = [
  { id: 'empty', contractNumber: CONTRACTS[0].contractNumber },
  { id: 'twoCylinders', contractNumber: CONTRACTS[1].contractNumber },
  { id: 'business', contractNumber: CONTRACTS[2].contractNumber },
  { id: 'suspended', contractNumber: CONTRACTS[3].contractNumber },
  { id: 'unknown', contractNumber: UNKNOWN_CONTRACT_NUMBER },
] as const;

interface ContractStepProps {
  contractNumber?: string;
  options?: PurchaseOptions;
  isLoading: boolean;
  error: unknown;
  onSearch: (contractNumber: string) => void;
  onConfirm: () => void;
}

/** Paso 1: número de contrato, comprobación (nombre enmascarado y municipio) y confirmación. */
export const ContractStep = ({
  contractNumber,
  options,
  isLoading,
  error,
  onSearch,
  onConfirm,
}: ContractStepProps) => {
  const { t } = useTranslation();
  const {
    register,
    handleSubmit,
    setValue,
    formState: { errors },
  } = useForm<ContractNumberForm>({
    resolver: zodResolver(contractNumberSchema),
    defaultValues: { contractNumber: contractNumber ?? '' },
  });

  const search = handleSubmit((values) =>
    onSearch(contractNumberSchema.parse(values).contractNumber),
  );
  const apiError = error instanceof ApiError ? error : null;

  return (
    <>
      <form className={styles.contractForm} noValidate onSubmit={(event) => void search(event)}>
        <TextField
          label={t('buyPage.contract.number')}
          hint={t('buyPage.contract.numberHint')}
          placeholder="CG-2027-000123-7"
          autoCapitalize="characters"
          spellCheck={false}
          required
          error={translateError(t, errors.contractNumber)}
          {...register('contractNumber')}
        />
        <Button
          type="submit"
          variant="secondary"
          iconStart={<Search aria-hidden="true" size={18} />}
        >
          {t('buyPage.contract.search')}
        </Button>
      </form>

      <div aria-live="polite">
        {isLoading && <Spinner label={t('buyPage.contract.loading')} />}

        {apiError && (
          <Alert
            variant={apiError.code === 'ContractNotActive' ? 'warning' : 'error'}
            title={t(
              apiError.code === 'ContractNotActive'
                ? 'buyPage.contract.notActiveTitle'
                : apiError.isNotFound
                  ? 'buyPage.contract.notFoundTitle'
                  : 'buyPage.contract.errorTitle',
            )}
          >
            {t(
              apiError.code === 'ContractNotActive'
                ? 'buyPage.contract.notActiveText'
                : apiError.isNotFound
                  ? 'buyPage.contract.notFoundText'
                  : 'buyPage.contract.errorText',
            )}{' '}
            <Link to={routes.contact}>{t('pickupPointsPage.contactLink')}</Link>
          </Alert>
        )}

        {options && !isLoading && (
          <div className={styles.contractCard}>
            <FileText aria-hidden="true" size={24} />
            <div>
              <p className={styles.contractQuestion}>{t('buyPage.contract.isThisIt')}</p>
              <p className={styles.contractNumber}>{options.contractNumber}</p>
              <p>
                {options.holderMaskedName} · {options.municipalityName}, {options.provinceName}
              </p>
              <p className={styles.muted}>
                {t(`buyPage.contract.segment.${options.segment}`)} ·{' '}
                {t('buyPage.contract.held', { count: options.heldCylinders })}
              </p>
            </div>
            <Button onClick={onConfirm} iconEnd={<ArrowRight aria-hidden="true" size={18} />}>
              {t('buyPage.contract.confirm')}
            </Button>
          </div>
        )}
      </div>

      <p className={styles.muted}>
        {t('buyPage.contract.noContract')}{' '}
        <Link to={routes.contract}>{t('contractPage.title')}</Link>
      </p>

      <aside className={styles.samples} aria-labelledby="buy-samples">
        <h3 id="buy-samples">{t('buyPage.samples.title')}</h3>
        <p>{t('buyPage.samples.text')}</p>
        <ul>
          {SAMPLES.map(({ id, contractNumber: sample }) => (
            <li key={id}>
              <button
                type="button"
                onClick={() => {
                  setValue('contractNumber', sample, { shouldValidate: true });
                  onSearch(sample);
                }}
              >
                <span className={styles.sampleNumber}>{sample}</span>
                <span>{t(`buyPage.samples.${id}`)}</span>
              </button>
            </li>
          ))}
        </ul>
      </aside>
    </>
  );
};
