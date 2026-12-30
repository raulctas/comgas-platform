import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router-dom';

import { AccountInvite } from 'components/account-invite';
import { Alert } from 'components/alert';
import { OrderSummary, OrderSummaryLine } from 'components/order-summary';
import { PurchaseStep, PurchaseStepStatus } from 'components/purchase-step';
import { Spinner } from 'components/spinner';
import { routes } from 'constants/routes';
import type { PickupPoint, PurchaseOptions } from 'interfaces/catalog';
import { ApiError } from 'libs/api/api-error';
import { formatMoney, localized } from 'libs/format';
import { loadPurchase, savePurchase, type StoredPurchase } from 'libs/purchase-storage';
import { CurrentUser, useCurrentUser } from 'queries/accounts';
import { type Contact, useContacts } from 'queries/contacts';
import { CustomerOrder, useCustomerOrder } from 'queries/customer-orders';
import { useAllPickupPoints } from 'queries/pickup-points';
import { usePurchaseOptions } from 'queries/purchase-options';

import styles from './buy.module.css';
import { CollectorStep } from './collector-step';
import { ConfirmEmailFirst } from './confirm-email-first';
import { PayerStep } from './payer-step';
import { optionsAt } from './point-stock';
import { ServicesStep } from './services-step';

type Step = 1 | 2 | 3;

interface PurchaseProps {
  /** null sin sesión: se puede empezar, y la cuenta se pide al decir quién recoge. */
  user: CurrentUser | null;
  initialOptions: PurchaseOptions;
  points: PickupPoint[];
  contacts: Contact[];
  /** La compra a medias, si la hay. */
  saved: StoredPurchase | null;
  /** El pedido que se repite, si se viene de «Repetir pedido». */
  repeated?: CustomerOrder;
}

/**
 * Se empieza sin cuenta: hace falta al decir quién recoge, y para repetir un pedido. Con la de un
 * gestor o sin confirmar el correo no se puede comprar. Se carga bajo demanda desde BuyPage.
 */
export const BuyFlow = () => {
  const { t } = useTranslation();
  const [searchParams] = useSearchParams();
  const user = useCurrentUser();

  if (user.isPending) {
    return <Spinner label={t('common.loading')} />;
  }
  if (!user.data && searchParams.has('repeat')) {
    return (
      <AccountInvite
        title={t('buyPage.repeatAccount.title')}
        text={t('buyPage.repeatAccount.text')}
        next={`${routes.buy}?${searchParams}`}
      />
    );
  }
  if (user.data && user.data.role !== 'Customer') {
    return <Alert variant="warning">{t('buyPage.onlyCustomers')}</Alert>;
  }
  if (user.data && !user.data.isEmailConfirmed) {
    return <ConfirmEmailFirst email={user.data.email} />;
  }
  // Al entrar o salir de la cuenta se empieza de nuevo, con lo guardado.
  return <PurchaseLoader key={user.data?.userId} user={user.data ?? null} />;
};

/** Reúne lo que puede comprar, los puntos y sus contactos: así la compra empieza ya con todo puesto. */
const PurchaseLoader = ({ user }: { user: CurrentUser | null }) => {
  const { t } = useTranslation();
  const [searchParams] = useSearchParams();
  // El pedido que se repite (?repeat=): lo que hubiera a medias no cuenta. Si no se puede leer, se compra desde cero.
  const [repeatCode] = useState(searchParams.get('repeat'));
  const [saved] = useState(() => (repeatCode ? null : loadPurchase()));
  const repeated = useCustomerOrder(repeatCode ?? '', repeatCode !== null);
  const options = usePurchaseOptions(user?.userId ?? null);
  const contacts = useContacts(user !== null);
  const points = useAllPickupPoints();

  // Con datos se sigue aunque falle al volver a pedirlos: no se pierde la compra.
  const people = user ? contacts.data : [];
  if (options.data && people && points.data && !(repeatCode && repeated.isPending)) {
    return (
      <Purchase
        user={user}
        initialOptions={options.data}
        points={points.data}
        contacts={people}
        saved={saved}
        repeated={repeated.data}
      />
    );
  }
  const error = options.error ?? contacts.error ?? points.error;
  if (!error) {
    return <Spinner label={t('buyPage.loading')} />;
  }
  const isSuspended = ApiError.from(error).code === 'ContractNotActive';
  return (
    <Alert
      variant={isSuspended ? 'warning' : 'error'}
      title={t(isSuspended ? 'buyPage.suspendedTitle' : 'buyPage.errorTitle')}
    >
      {t(isSuspended ? 'buyPage.suspendedText' : 'buyPage.errorText')}{' '}
      <Link to={routes.contact}>{t('pickupPointsPage.contactLink')}</Link>
    </Alert>
  );
};

/** Lo de aquel pedido, hasta lo que hoy se puede comprar, y si algo se ha quedado fuera. */
const repeatLines = (order: CustomerOrder, { options }: PurchaseOptions) => {
  const wanted = order.lines.map(({ slug, quantity }) => {
    const option = options.find((item) => item.slug === slug);
    return { id: option?.productId, quantity, allowed: option?.maxQuantity ?? 0 };
  });
  return {
    lines: Object.fromEntries(
      wanted.flatMap(({ id, quantity, allowed }) =>
        id && allowed > 0 ? [[id, Math.min(quantity, allowed)]] : [],
      ),
    ),
    isPartial: wanted.some(({ quantity, allowed }) => quantity > allowed),
  };
};

/** Con qué empieza la compra: lo que se repite, lo que estaba a medias o lo de la última vez. */
const startOf = (
  { user, initialOptions, points, contacts, saved, repeated }: PurchaseProps,
  productSlug: string | null,
) => {
  const firstOf = <T,>(ids: (string | null | undefined)[], items: T[], idOf: (item: T) => string) =>
    ids.map((id) => items.find((item) => idOf(item) === id)).find(Boolean);
  const point = firstOf(
    [repeated?.pickupPoint?.id, saved?.pickupPointId, initialOptions.suggestedPickupPointId],
    points,
    ({ id }) => id,
  );
  const contact =
    firstOf(
      [repeated?.pickupPerson.contactId, saved?.contactId, initialOptions.suggestedContactId],
      contacts,
      ({ contactId }) => contactId,
    ) ?? (contacts.length === 1 ? contacts[0] : undefined);
  const messengerId = repeated ? repeated.messenger?.contactId : saved?.messengerContactId;
  const messenger = contacts.find(
    ({ contactId }) => contactId === messengerId && contactId !== contact?.contactId,
  );

  if (repeated) {
    const { lines, isPartial } = repeatLines(repeated, optionsAt(initialOptions, point));
    const ids = Object.keys(lines);
    // Todo sigue igual que entonces: solo queda revisarlo y pagar.
    const isReady =
      ids.length > 0 &&
      !isPartial &&
      point !== undefined &&
      point.id === repeated.pickupPoint?.id &&
      contact !== undefined &&
      contact.contactId === repeated.pickupPerson.contactId &&
      (repeated.messenger === null || messenger !== undefined);
    return { lines, isPartial, point, contact, messenger, step: (isReady ? 3 : 1) as Step };
  }
  // Desde la ficha de un servicio (?product=slug) llega marcado, además de lo que hubiera.
  const product = initialOptions.options.find(({ slug }) => slug === productSlug);
  const wanted: Record<string, number> = {
    ...(product && { [product.productId]: 1 }),
    ...saved?.lines,
  };
  // Empezó sin cuenta y ya ha entrado: sigue donde estaba.
  const isBack = Boolean(user && saved?.isGuest);
  // Lo que ahora no se puede comprar no se guarda: sin cuenta, una recarga.
  const lines = Object.fromEntries(
    initialOptions.options.flatMap(({ productId, maxQuantity }) =>
      productId in wanted ? [[productId, Math.min(wanted[productId], maxQuantity)]] : [],
    ),
  );
  return { lines, isPartial: false, point, contact, messenger, step: (isBack ? 2 : 1) as Step };
};

/**
 * Los tres pasos de la compra y la caja de resumen. La compra en curso sobrevive a una
 * recarga (sessionStorage); los datos del pagador, no. Pagar crea el pedido y lleva a la
 * pasarela.
 */
const Purchase = (props: PurchaseProps) => {
  const { user, initialOptions, points, contacts, repeated } = props;
  const { t, i18n } = useTranslation();
  const [searchParams, setSearchParams] = useSearchParams();
  const [start] = useState(() => startOf(props, searchParams.get('product')));

  const [reachedStep, setStep] = useState<Step>(start.step);
  const [chosen, setChosen] = useState<Record<string, number>>(start.lines);
  const [pickupPointId, setPickupPointId] = useState(start.point?.id);
  const [contactId, setContactId] = useState(start.contact?.contactId);
  const [messengerContactId, setMessengerContactId] = useState(start.messenger?.contactId);
  const [isPlaced, setIsPlaced] = useState(false);
  const latest = usePurchaseOptions(user?.userId ?? null).data;
  const options = latest ?? initialOptions;
  const pickupPoint = points.find(({ id }) => id === pickupPointId);

  // Sin ?repeat=, una recarga conserva lo que se cambie desde aquí.
  useEffect(() => {
    if (repeated) {
      setSearchParams({}, { replace: true });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps -- solo al empezar
  }, []);

  useEffect(() => {
    savePurchase(
      Object.values(chosen).some((quantity) => quantity > 0)
        ? { lines: chosen, pickupPointId, contactId, messengerContactId, isGuest: !user }
        : null,
    );
  }, [chosen, pickupPointId, contactId, messengerContactId, user]);

  // Nunca más de lo que se puede comprar ahora en ese punto: cambia al elegir otro o con otra compra.
  const summaryLines: OrderSummaryLine[] = optionsAt(options, pickupPoint).options.flatMap(
    ({ productId, name, price, maxQuantity }) => {
      const quantity = Math.min(chosen[productId] ?? 0, maxQuantity);
      return quantity > 0
        ? [{ id: productId, name: localized(name, i18n.language), quantity, unitPrice: price }]
        : [];
    },
  );
  const lines = Object.fromEntries(summaryLines.map(({ id, quantity }) => [id, quantity]));
  const totalText = formatMoney(
    {
      amount: summaryLines.reduce(
        (sum, { quantity, unitPrice }) => sum + quantity * unitPrice.amount,
        0,
      ),
      currency: summaryLines[0]?.unitPrice.currency ?? 'USD',
    },
    i18n.language,
  );
  const contact = contacts.find((item) => item.contactId === contactId);
  const messenger = contacts.find((item) => item.contactId === messengerContactId);

  const wantedIds = Object.keys(chosen).filter((id) => chosen[id] > 0);
  const isAdjusted =
    pickupPoint !== undefined && wantedIds.some((id) => (lines[id] ?? 0) < chosen[id]);
  // Si el punto o lo elegido dejan de valer a mitad de la compra, se vuelve a revisarlo. Con el pedido ya
  // hecho no: que ahora quede menos es por ese mismo pedido.
  const mustReview = !pickupPoint || isAdjusted || summaryLines.length === 0;
  const step: Step = mustReview && !isPlaced ? 1 : reachedStep;

  const statusOf = (number: Step): PurchaseStepStatus =>
    number < step ? 'done' : number === step ? 'open' : 'locked';

  const summary = <OrderSummary lines={summaryLines} pickupPointName={pickupPoint?.name} />;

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
            title={t('buyPage.steps.services')}
            status={statusOf(1)}
            summary={
              <>
                <strong>{pickupPoint?.name}</strong> ·{' '}
                {summaryLines.map(({ name, quantity }) => `${name} × ${quantity}`).join(' · ')}
              </>
            }
            onChange={() => setStep(1)}
          >
            {start.isPartial && <Alert variant="info">{t('buyPage.services.partialRepeat')}</Alert>}
            {isAdjusted && (
              <Alert variant="warning">
                {reachedStep === 3 && `${t('buyPage.services.notCharged')} `}
                {t('buyPage.services.adjusted', { point: pickupPoint.name })}
              </Alert>
            )}
            <ServicesStep
              isGuest={!user}
              options={options}
              lines={lines}
              points={points}
              pickupPoint={pickupPoint}
              wantedIds={wantedIds}
              onPointChange={(id) => {
                setStep(1);
                setPickupPointId(id);
              }}
              onChange={(productId, quantity) => {
                setStep(1);
                setChosen({ ...chosen, [productId]: quantity });
              }}
              onContinue={() => {
                // Lo que no había en este punto ya no se busca.
                setChosen(lines);
                setStep(2);
              }}
            />
          </PurchaseStep>

          <PurchaseStep
            number={2}
            title={t('buyPage.steps.pickup')}
            status={statusOf(2)}
            summary={
              messenger
                ? t('buyPage.messenger.summary', {
                    name: messenger.fullName,
                    customer: contact?.fullName,
                  })
                : t('buyPage.collector.summary', { name: contact?.fullName })
            }
            onChange={() => setStep(2)}
          >
            <CollectorStep
              contacts={contacts}
              user={user}
              contactId={contactId}
              messengerContactId={messengerContactId}
              onContactChange={setContactId}
              onMessengerChange={setMessengerContactId}
              onContinue={() => setStep(3)}
            />
          </PurchaseStep>

          <PurchaseStep number={3} title={t('buyPage.steps.payer')} status={statusOf(3)}>
            {user && pickupPointId && contactId && (
              <PayerStep
                totalText={totalText}
                isPaymentAvailable={options.isPaymentAvailable}
                purchase={{
                  pickupPointId,
                  contactId,
                  messengerContactId: messengerContactId ?? null,
                  lines: summaryLines.map(({ id, quantity }) => ({
                    productId: id,
                    itemsQuantity: quantity,
                  })),
                }}
                user={user}
                onPlaced={() => setIsPlaced(true)}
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
