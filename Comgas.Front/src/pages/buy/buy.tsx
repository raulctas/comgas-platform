import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Breadcrumbs } from 'components/breadcrumbs';
import { OrderSummary, OrderSummaryLine } from 'components/order-summary';
import { PurchaseStep, PurchaseStepStatus } from 'components/purchase-step';
import { routes } from 'constants/routes';
import { usePageTitle } from 'hooks/use-page-title';
import { formatMoney } from 'libs/format';
import { loadPurchase, savePurchase } from 'libs/purchase-storage';
import { usePurchaseOptions } from 'queries/contracts';

import styles from './buy.module.css';
import { ContractStep } from './contract-step';
import { PayerStep } from './payer-step';
import { PickupStep } from './pickup-step';
import { ServicesStep } from './services-step';

type Step = 1 | 2 | 3 | 4;

/**
 * Comprar con número de contrato (Pantallas y rutas, Comprar): cuatro pasos y la
 * caja de resumen. La compra en curso sobrevive a una recarga (sessionStorage); los
 * datos del pagador, no. En la fase 1 el pago no está disponible.
 */
export const Buy = () => {
  const { t, i18n } = useTranslation();
  usePageTitle(t('buyPage.title'));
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
    <div className={styles.page}>
      <Breadcrumbs
        items={[{ label: t('common.home'), to: routes.home }, { label: t('buyPage.title') }]}
      />
      <header className={styles.header}>
        <h1>{t('buyPage.title')}</h1>
        <p className={styles.lead}>{t('buyPage.lead')}</p>
      </header>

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
              contractNumber={contractNumber}
              options={options.data}
              isLoading={options.isFetching}
              error={options.error}
              onSearch={(number) => {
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
            <PayerStep totalText={totalText} />
          </PurchaseStep>
        </div>

        <aside className={styles.aside} aria-labelledby="buy-summary">
          <h2 id="buy-summary" className={styles.asideTitle}>
            {t('orderSummary.title')}
          </h2>
          {summary}
        </aside>
      </div>
    </div>
  );
};
