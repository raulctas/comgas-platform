import { ArrowRight, FileText, MapPin, User } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import type { PurchaseOptions } from 'interfaces/catalog';
import { ApiError } from 'libs/api/api-error';
import type { AccountContract } from 'queries/account-contracts';

import styles from './buy.module.css';

interface ContractStepProps {
  /** Los contratos de la cuenta (GET ~/accounts/me/contracts). */
  contracts: AccountContract[];
  /** Servicio que se venía a comprar (?product=): se conserva al contratar. */
  product?: string | null;
  contractNumber?: string;
  options?: PurchaseOptions;
  isLoading: boolean;
  error: unknown;
  onSelect: (contractNumber: string) => void;
  onConfirm: () => void;
}

/**
 * Paso 1: uno de los contratos de la cuenta. Al elegirlo se comprueba qué puede comprar;
 * un contrato suspendido avisa y no deja seguir.
 */
export const ContractStep = ({
  contracts,
  product,
  contractNumber,
  options,
  isLoading,
  error,
  onSelect,
  onConfirm,
}: ContractStepProps) => {
  const { t } = useTranslation();
  const apiError = error instanceof ApiError ? error : null;

  const contractPath = product
    ? `${routes.contract}?product=${encodeURIComponent(product)}`
    : routes.contract;

  if (contracts.length === 0) {
    return (
      <Alert variant="info" title={t('buyPage.contract.noneTitle')}>
        <p>{t('buyPage.contract.noneText')}</p>
        <div className={styles.accountActions}>
          <ButtonLink to={contractPath} iconEnd={<ArrowRight aria-hidden="true" size={18} />}>
            {t('accountContracts.contractNew')}
          </ButtonLink>
          <ButtonLink to={routes.accountContracts} variant="secondary">
            {t('buyPage.contract.addExisting')}
          </ButtonLink>
        </div>
      </Alert>
    );
  }

  return (
    <>
      <fieldset className={styles.points}>
        <legend className={styles.muted}>{t('buyPage.contract.choose')}</legend>
        {contracts.map((contract) => (
          <label key={contract.contractNumber} className={styles.point}>
            <input
              type="radio"
              name="contract"
              value={contract.contractNumber}
              checked={contract.contractNumber === contractNumber}
              onChange={() => onSelect(contract.contractNumber)}
            />
            <span className={styles.pointBody}>
              <span className={styles.pointName}>
                {contract.contractNumber}
                {contract.status !== 'Active' && (
                  <span className={styles.badge}>
                    {t(`accountContracts.status.${contract.status}`)}
                  </span>
                )}
              </span>
              <span className={styles.pointLine}>
                <User aria-hidden="true" size={16} />
                {contract.businessName
                  ? `${contract.businessName} · ${contract.holderFullName}`
                  : contract.holderFullName}
              </span>
              <span className={styles.pointLine}>
                <MapPin aria-hidden="true" size={16} />
                {contract.municipalityName}, {contract.provinceName}
              </span>
            </span>
          </label>
        ))}
      </fieldset>

      <div aria-live="polite">
        {isLoading && <Spinner label={t('buyPage.contract.loading')} />}

        {apiError && (
          <Alert
            variant={apiError.code === 'ContractNotActive' ? 'warning' : 'error'}
            title={t(
              apiError.code === 'ContractNotActive'
                ? 'buyPage.contract.notActiveTitle'
                : 'buyPage.contract.errorTitle',
            )}
          >
            {t(
              apiError.code === 'ContractNotActive'
                ? 'buyPage.contract.notActiveText'
                : 'buyPage.contract.errorText',
            )}{' '}
            <Link to={routes.contact}>{t('pickupPointsPage.contactLink')}</Link>
          </Alert>
        )}

        {options && !isLoading && (
          <div className={styles.contractCard}>
            <FileText aria-hidden="true" size={24} />
            <div>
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
        {t('buyPage.contract.missing')}{' '}
        <Link to={routes.accountContracts}>{t('buyPage.contract.addExisting')}</Link> ·{' '}
        <Link to={contractPath}>{t('accountContracts.contractNew')}</Link>
      </p>
    </>
  );
};
