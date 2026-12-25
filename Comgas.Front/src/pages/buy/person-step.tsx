import { ArrowRight, MapPin, User, UserPlus } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import type { PurchaseOptions } from 'interfaces/catalog';
import { ApiError } from 'libs/api/api-error';
import { type AccountContract, personName } from 'queries/account-contracts';
import type { CurrentUser } from 'queries/accounts';

import styles from './buy.module.css';
import { PersonForm } from './person-form';

interface PersonStepProps {
  user: CurrentUser;
  /** Los contratos de la cuenta (GET ~/accounts/me/contracts): cada uno, una persona o un negocio. */
  contracts: AccountContract[];
  contractNumber?: string;
  options?: PurchaseOptions;
  isLoading: boolean;
  error: unknown;
  onSelect: (contractNumber: string) => void;
  /** Alguien nuevo, ya guardado en la cuenta. */
  onCreated: (contractNumber: string) => void;
  onConfirm: () => void;
}

/**
 * Paso 1: para quién es el gas. Se elige a alguien de la cuenta o se dan los datos de alguien nuevo. El cliente ve
 * personas y negocios; su contrato va por detrás. Uno suspendido avisa y no deja seguir.
 */
export const PersonStep = ({
  user,
  contracts,
  contractNumber,
  options,
  isLoading,
  error,
  onSelect,
  onCreated,
  onConfirm,
}: PersonStepProps) => {
  const { t } = useTranslation();
  const [isAdding, setIsAdding] = useState(false);
  const apiError = error instanceof ApiError ? error : null;
  const isNotActive = apiError?.code === 'ContractNotActive';

  if (contracts.length === 0) {
    return (
      <>
        <p className={styles.muted}>{t('buyPage.person.first')}</p>
        <PersonForm user={user} onCreated={onCreated} />
        <p className={styles.muted}>
          <Link to={routes.accountContracts}>{t('buyPage.person.addExisting')}</Link>
        </p>
      </>
    );
  }

  const selected = contracts.find((contract) => contract.contractNumber === contractNumber);
  const isRepeated = (contract: AccountContract) =>
    contracts.filter(
      (other) =>
        personName(other) === personName(contract) &&
        other.municipalityName === contract.municipalityName,
    ).length > 1;

  return (
    <>
      <fieldset className={styles.points}>
        <legend className={styles.muted}>{t('buyPage.person.choose')}</legend>
        {contracts.map((contract) => (
          <label key={contract.contractNumber} className={styles.point}>
            <input
              type="radio"
              name="person"
              value={contract.contractNumber}
              checked={!isAdding && contract.contractNumber === contractNumber}
              onChange={() => {
                setIsAdding(false);
                onSelect(contract.contractNumber);
              }}
            />
            <span className={styles.pointBody}>
              <span className={styles.pointName}>
                {personName(contract)}
                {contract.status !== 'Active' && (
                  <span className={styles.badge}>
                    {t(`accountContracts.status.${contract.status}`)}
                  </span>
                )}
              </span>
              {contract.businessName && (
                <span className={styles.pointLine}>
                  <User aria-hidden="true" size={16} />
                  {contract.holderFullName}
                </span>
              )}
              <span className={styles.pointLine}>
                <MapPin aria-hidden="true" size={16} />
                {contract.municipalityName}, {contract.provinceName}
              </span>
              {/* Dos iguales solo se distinguen por su número. */}
              {isRepeated(contract) && (
                <span className={styles.pointLine}>{contract.contractNumber}</span>
              )}
            </span>
          </label>
        ))}
        <label className={styles.point}>
          <input
            type="radio"
            name="person"
            value="new"
            checked={isAdding}
            onChange={() => setIsAdding(true)}
          />
          <span className={styles.pointBody}>
            <span className={styles.pointName}>
              <UserPlus aria-hidden="true" size={18} />
              {t('buyPage.person.other')}
            </span>
            <span className={styles.pointLine}>{t('buyPage.person.otherText')}</span>
          </span>
        </label>
      </fieldset>

      {isAdding ? (
        <PersonForm user={user} onCreated={onCreated} />
      ) : (
        <div aria-live="polite">
          {isLoading && <Spinner label={t('buyPage.person.loading')} />}

          {apiError && (
            <Alert
              variant={isNotActive ? 'warning' : 'error'}
              title={t(isNotActive ? 'buyPage.person.notActiveTitle' : 'buyPage.person.errorTitle')}
            >
              {t(isNotActive ? 'buyPage.person.notActiveText' : 'buyPage.person.errorText')}{' '}
              <Link to={routes.contact}>{t('pickupPointsPage.contactLink')}</Link>
            </Alert>
          )}

          {options && selected && !isLoading && (
            <div className={styles.personCard}>
              <User aria-hidden="true" size={24} />
              <div>
                <p className={styles.personName}>{personName(selected)}</p>
                <p className={styles.muted}>
                  {t(`buyPage.person.segment.${options.segment}`)} ·{' '}
                  {t('buyPage.person.held', { count: options.heldCylinders })}
                </p>
              </div>
              <Button onClick={onConfirm} iconEnd={<ArrowRight aria-hidden="true" size={18} />}>
                {t('buyPage.continue')}
              </Button>
            </div>
          )}
        </div>
      )}
    </>
  );
};
