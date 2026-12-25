import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { Alert } from 'components/alert';
import { OrderSummary, OrderSummaryLine } from 'components/order-summary';
import { PurchaseStep, PurchaseStepStatus } from 'components/purchase-step';
import { Spinner } from 'components/spinner';
import { formatMoney } from 'libs/format';
import { loadPurchase, savePurchase } from 'libs/purchase-storage';
import { AccountContract, personName, useAccountContracts } from 'queries/account-contracts';
import { CurrentUser } from 'queries/accounts';
import { usePurchaseOptions } from 'queries/contracts';
import { CustomerOrder, useCustomerOrder } from 'queries/customer-orders';

import { AccountGate } from '../account-gate';
import styles from './buy.module.css';
import { PayerStep } from './payer-step';
import { PersonStep } from './person-step';
import { PickupStep } from './pickup-step';
import { ServicesStep } from './services-step';

type Step = 1 | 2 | 3 | 4;

interface PurchaseProps {
  user: CurrentUser;
  contracts: AccountContract[];
  /** El pedido que se repite, si se viene de «Repetir pedido». */
  repeated?: CustomerOrder;
}

/**
 * La compra exige la cuenta de un cliente: sin sesión, invita a entrar o a crear la
 * cuenta y vuelve aquí después; con la de un gestor, avisa. Se carga bajo demanda desde
 * BuyPage.
 */
export const BuyFlow = () => {
  const { t } = useTranslation();

  return (
    <AccountGate title={t('buyPage.account.title')} text={t('buyPage.account.text')}>
      {(user) => <PurchaseLoader user={user} />}
    </AccountGate>
  );
};

/** Espera a las personas de la cuenta (sus contratos): con una sola, la compra empieza ya en los servicios. */
const PurchaseLoader = ({ user }: { user: CurrentUser }) => {
  const { t } = useTranslation();
  const contracts = useAccountContracts();
  // El pedido que se repite (?repeat=). Si no se puede leer, se compra desde cero.
  const [searchParams] = useSearchParams();
  const [repeatCode] = useState(searchParams.get('repeat'));
  const repeated = useCustomerOrder(repeatCode ?? '', repeatCode !== null);

  if (contracts.isPending || (repeatCode !== null && repeated.isPending)) {
    return <Spinner label={t('common.loading')} />;
  }
  // Con datos se sigue aunque falle al volver a pedirlos: no se pierde la compra.
  if (!contracts.data) {
    return <Alert variant="error">{t('accountContracts.loadErrorTitle')}</Alert>;
  }
  return <Purchase user={user} contracts={contracts.data} repeated={repeated.data} />;
};

/**
 * Los cuatro pasos de la compra y la caja de resumen. La compra en curso sobrevive a
 * una recarga (sessionStorage); los datos del pagador, no. Pagar crea el pedido y
 * lleva a la pasarela.
 */
const Purchase = ({ user, contracts, repeated }: PurchaseProps) => {
  const { t, i18n } = useTranslation();
  const [searchParams, setSearchParams] = useSearchParams();
  // Al repetir un pedido, lo que hubiera a medias no cuenta.
  const saved = useMemo(() => (repeated ? null : loadPurchase()), [repeated]);

  // Se parte del contrato del pedido que se repite, del de la compra en curso o del único que puede
  // comprar: así no hay que elegirlo. Un único contrato suspendido explica por qué no sirve.
  const initial = useMemo(() => {
    const active = contracts.filter(({ status }) => status === 'Active');
    const wanted = [repeated?.contractNumber, saved?.contractNumber];
    const ready =
      wanted.map((number) => active.find((item) => item.contractNumber === number)).find(Boolean) ??
      // Un pedido se repite con su contrato: si ya no puede comprar, se elige otro a mano.
      (active.length === 1 && !repeated ? active[0] : undefined);
    return {
      contractNumber: (ready ?? (contracts.length === 1 ? contracts[0] : undefined))
        ?.contractNumber,
      step: (ready ? 2 : 1) as Step,
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- solo al empezar
  }, []);
  // Lo elegido antes solo vale para el mismo contrato.
  const stored = saved?.contractNumber === initial.contractNumber ? saved : null;

  const [contractNumber, setContractNumber] = useState(initial.contractNumber);
  const [step, setStep] = useState<Step>(initial.step);
  const [lines, setLines] = useState<Record<string, number>>(stored?.lines ?? {});
  const [pickupPoint, setPickupPoint] = useState<{ id: string; name: string } | undefined>(
    stored?.pickupPointId ? { id: stored.pickupPointId, name: '' } : undefined,
  );
  const options = usePurchaseOptions(contractNumber);
  const preselected = useRef(false);
  const [isPartialRepeat, setIsPartialRepeat] = useState(false);

  // Si el contrato guardado ya no se puede usar (suspendido, por ejemplo), se vuelve al paso 1.
  useEffect(() => {
    if (step > 1 && options.isError) {
      setStep(1);
    }
  }, [options.isError, step]);

  // Al repetir, lo mismo de entonces, hasta lo que hoy puede comprar el contrato, y el mismo punto.
  useEffect(() => {
    if (!options.data || !repeated || preselected.current) {
      return;
    }
    preselected.current = true;
    if (options.data.contractNumber === repeated.contractNumber) {
      const wanted = repeated.lines.map(({ slug, quantity }) => {
        const option = options.data.options.find((item) => item.slug === slug);
        return { id: option?.productId, quantity, allowed: option?.maxQuantity ?? 0 };
      });
      setLines(
        Object.fromEntries(
          wanted.flatMap(({ id, quantity, allowed }) =>
            id && allowed > 0 ? [[id, Math.min(quantity, allowed)]] : [],
          ),
        ),
      );
      setIsPartialRepeat(wanted.some(({ quantity, allowed }) => quantity > allowed));
      if (repeated.pickupPoint) {
        setPickupPoint({ id: repeated.pickupPoint.id, name: '' });
      }
    }
    // Sin ?repeat=, una recarga conserva lo que se cambie desde aquí.
    setSearchParams({}, { replace: true });
  }, [options.data, repeated, setSearchParams]);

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

  const person = contracts.find((contract) => contract.contractNumber === contractNumber);
  const selectPerson = (number: string) => {
    if (number === contractNumber) {
      void options.refetch();
      return;
    }
    // Otra persona: lo elegido antes ya no vale.
    setIsPartialRepeat(false);
    setLines({});
    setPickupPoint(undefined);
    preselected.current = false;
    setContractNumber(number);
  };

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
            title={t('buyPage.steps.person')}
            status={statusOf(1)}
            summary={
              person && (
                <>
                  <strong>{personName(person)}</strong> · {person.municipalityName}
                </>
              )
            }
            onChange={() => setStep(1)}
          >
            <PersonStep
              user={user}
              contracts={contracts}
              contractNumber={contractNumber}
              options={options.data}
              isLoading={options.isFetching}
              error={options.error}
              onSelect={selectPerson}
              onCreated={(number) => {
                selectPerson(number);
                setStep(2);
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
            {options.isPending && <Spinner label={t('buyPage.person.loading')} />}
            {isPartialRepeat && <Alert variant="info">{t('buyPage.services.partialRepeat')}</Alert>}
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
                options={options.data}
                lines={summaryLines.map(({ id, quantity }) => ({
                  productId: id,
                  itemsQuantity: quantity,
                }))}
                pickupPointId={pickupPoint?.id ?? ''}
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
