import { LogIn, UserPlus } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useLocation, useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { ButtonLink } from 'components/button';
import { OrderSummary, OrderSummaryLine } from 'components/order-summary';
import { PurchaseStep, PurchaseStepStatus } from 'components/purchase-step';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import { formatMoney } from 'libs/format';
import { loadPurchase, savePurchase } from 'libs/purchase-storage';
import { AccountContract, useAccountContracts } from 'queries/account-contracts';
import { CurrentUser, useCurrentUser } from 'queries/accounts';
import { usePurchaseOptions } from 'queries/contracts';

import styles from './buy.module.css';
import { ContractStep } from './contract-step';
import { PayerStep } from './payer-step';
import { PickupStep } from './pickup-step';
import { ServicesStep } from './services-step';

type Step = 1 | 2 | 3 | 4;

/**
 * La compra exige la cuenta de un cliente: sin sesión, invita a entrar o a crear la
 * cuenta y vuelve aquí después; con la de un gestor, avisa. Se carga bajo demanda desde
 * BuyPage.
 */
export const BuyFlow = () => {
  const { t } = useTranslation();
  const location = useLocation();
  const user = useCurrentUser();
  const contracts = useAccountContracts(user.data?.role === 'Customer');

  if (user.isPending || (user.data?.role === 'Customer' && contracts.isPending)) {
    return <Spinner label={t('common.loading')} />;
  }

  if (!user.data) {
    const next = encodeURIComponent(`${location.pathname}${location.search}`);
    return (
      <Alert variant="info" title={t('buyPage.account.title')}>
        <p>{t('buyPage.account.text')}</p>
        <div className={styles.accountActions}>
          <ButtonLink
            to={`${routes.login}?next=${next}`}
            iconStart={<LogIn aria-hidden="true" size={18} />}
          >
            {t('buyPage.account.login')}
          </ButtonLink>
          <ButtonLink
            to={routes.signup}
            variant="secondary"
            iconStart={<UserPlus aria-hidden="true" size={18} />}
          >
            {t('buyPage.account.signup')}
          </ButtonLink>
        </div>
      </Alert>
    );
  }

  if (user.data.role !== 'Customer') {
    return <Alert variant="warning">{t('buyPage.account.onlyCustomers')}</Alert>;
  }

  if (contracts.isError) {
    return <Alert variant="error">{t('accountContracts.loadErrorTitle')}</Alert>;
  }

  return <Purchase user={user.data} contracts={contracts.data ?? []} />;
};

/**
 * Los cuatro pasos de la compra y la caja de resumen. La compra en curso sobrevive a
 * una recarga (sessionStorage); los datos del pagador, no. El pago aún no está
 * disponible.
 */
const Purchase = ({ user, contracts }: { user: CurrentUser; contracts: AccountContract[] }) => {
  const { t, i18n } = useTranslation();
  const [searchParams] = useSearchParams();
  const stored = useMemo(loadPurchase, []);

  const [contractNumber, setContractNumber] = useState(stored?.contractNumber);
  const [step, setStep] = useState<Step>(stored ? 2 : 1);
  const [lines, setLines] = useState<Record<string, number>>(stored?.lines ?? {});
  const [pickupPoint, setPickupPoint] = useState<{ id: string; name: string } | undefined>(
    stored?.pickupPointId ? { id: stored.pickupPointId, name: '' } : undefined,
  );
  const options = usePurchaseOptions(contractNumber);
  const preselected = useRef(false);

  // Si el contrato guardado ya no se puede usar (suspendido, por ejemplo), se vuelve al paso 1.
  useEffect(() => {
    if (step > 1 && options.isError) {
      setStep(1);
    }
  }, [options.isError, step]);

  // Desde la ficha de un servicio (?product=slug) llega marcado, si el contrato puede comprarlo.
  useEffect(() => {
    const slug = searchParams.get('product');
    if (!options.data || preselected.current || !slug || Object.keys(lines).length > 0) {
      return;
    }
    preselected.current = true;
    const option = options.data.options.find((item) => item.slug === slug);
    if (option && option.maxQuantity > 0) {
      setLines({ [option.productId]: 1 });
    }
  }, [options.data, searchParams, lines]);

  useEffect(() => {
    savePurchase(
      contractNumber && step > 1 ? { contractNumber, lines, pickupPointId: pickupPoint?.id } : null,
    );
  }, [contractNumber, lines, pickupPoint, step]);

  const summaryLines: OrderSummaryLine[] = (options.data?.options ?? [])
    .filter(({ productId }) => (lines[productId] ?? 0) > 0)
    .map(({ productId, slug, price }) => ({
      id: productId,
      name: t(`products.items.${slug}.name`),
      quantity: lines[productId],
      unitPrice: price,
    }));
  const total = summaryLines.reduce(
    (sum, { quantity, unitPrice }) => sum + quantity * unitPrice.amount,
    0,
  );
  const totalText = formatMoney(
    { amount: total, currency: summaryLines[0]?.unitPrice.currency ?? 'USD' },
    i18n.language,
  );
  const selectedProductIds = summaryLines.map(({ id }) => id);

  const statusOf = (number: Step): PurchaseStepStatus =>
    number < step ? 'done' : number === step ? 'open' : 'locked';

  const summary = (
    <OrderSummary lines={summaryLines} pickupPointName={pickupPoint?.name || undefined} />
  );

  return (
    <>
      <details className={styles.mobileSummary}>
        <summary>
          {t('orderSummary.title')} · {totalText}
        </summary>
        {summary}
      </details>

      <div className={styles.layout}>
        <div className={styles.steps}>
          <PurchaseStep
            number={1}
            title={t('buyPage.steps.contract')}
            status={statusOf(1)}
            summary={
              options.data && (
                <>
                  <strong>{options.data.contractNumber}</strong> · {options.data.holderMaskedName} ·{' '}
                  {options.data.municipalityName}
                </>
              )
            }
            onChange={() => setStep(1)}
          >
            <ContractStep
              contracts={contracts}
              contractNumber={contractNumber}
              options={options.data}
              isLoading={options.isFetching}
              error={options.error}
              onSelect={(number) => {
                if (number === contractNumber) {
                  void options.refetch();
                  return;
                }
                // Otro contrato: lo elegido antes ya no vale.
                setLines({});
                setPickupPoint(undefined);
                preselected.current = false;
                setContractNumber(number);
              }}
              onConfirm={() => setStep(2)}
            />
          </PurchaseStep>

          <PurchaseStep
            number={2}
            title={t('buyPage.steps.services')}
            status={statusOf(2)}
            summary={summaryLines.map(({ name, quantity }) => `${name} × ${quantity}`).join(' · ')}
            onChange={() => setStep(2)}
          >
            {options.data && (
              <ServicesStep
                options={options.data}
                lines={lines}
                onChange={(productId, quantity) =>
                  setLines((current) => ({ ...current, [productId]: quantity }))
                }
                onContinue={() => setStep(3)}
              />
            )}
          </PurchaseStep>

          <PurchaseStep
            number={3}
            title={t('buyPage.steps.pickup')}
            status={statusOf(3)}
            summary={pickupPoint?.name}
            onChange={() => setStep(3)}
          >
            {options.data && (
              <PickupStep
                options={options.data}
                productIds={selectedProductIds}
                pickupPointId={pickupPoint?.id}
                onChange={(point) => setPickupPoint({ id: point.id, name: point.name })}
                onContinue={() => setStep(4)}
              />
            )}
          </PurchaseStep>

          <PurchaseStep number={4} title={t('buyPage.steps.payer')} status={statusOf(4)}>
            {options.data && (
              <PayerStep
                totalText={totalText}
                holderMaskedName={options.data.holderMaskedName}
                user={user}
              />
            )}
          </PurchaseStep>
        </div>

        <aside className={styles.aside} aria-labelledby="buy-summary">
          <h2 id="buy-summary" className={styles.asideTitle}>
            {t('orderSummary.title')}
          </h2>
          {summary}
        </aside>
      </div>
    </>
  );
};
