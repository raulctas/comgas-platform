import {
  DEMO_CONTACTS,
  DEMO_CONTRACT_NUMBER,
  DEMO_CUSTOMER,
  DEMO_CUSTOMER_EMAIL,
  DEMO_CUSTOMER_PASSWORD,
  DEMO_HELD_CYLINDERS,
} from 'data/demo-customer';
import { MUNICIPALITIES, PROVINCES } from 'data/coverage';
import { DEMO_ORDER, DEMO_PICKUP_CODE, toOrderSummary } from 'data/demo-orders';
import { MockPickupPoint, PICKUP_POINTS } from 'data/pickup-points';
import { PRODUCTS } from 'data/products';
import { ORDER_STATUSES_BY_TAB } from 'interfaces/managed-orders';

import type { Schemas } from '../schemas';

export interface MockResponse {
  status: number;
  data: unknown;
}

interface MockRequest {
  params: Record<string, string>;
  query: URLSearchParams;
  body?: unknown;
}

interface MockRoute {
  method: 'GET' | 'POST' | 'PUT' | 'DELETE';
  pattern: RegExp;
  handle: (request: MockRequest) => MockResponse;
}

const ok = (data: unknown): MockResponse => ({ status: 200, data });

const problem = (status: number, code?: Schemas['ComgasErrorType']): MockResponse => ({
  status,
  data: { status, code, traceId: 'mock-trace-id' },
});

const byName = <T extends { name: string }>(items: T[]) =>
  [...items].sort((a, b) => a.name.localeCompare(b.name, 'es'));

/**
 * Rutas que responde el modo simulado. Siguen los contratos de docs/openapi.yaml
 * (mismas rutas, parámetros, respuestas y errores). Se amplían en cada tarea.
 */
/** Quita los ids internos que la API real no devuelve. */
const toPickupPointDto = (point: MockPickupPoint): Schemas['PickupPointDto'] => {
  const dto: Partial<MockPickupPoint> = { ...point };
  delete dto.provinceId;
  delete dto.municipalityId;
  return dto as Schemas['PickupPointDto'];
};

/** Límite provisional de cilindros por cliente (Definición general, Compra) y unidades por línea. */
const MAX_NEW_CYLINDERS = 2;
const MAX_ITEMS_PER_LINE = 10;

/** Los contactos, con lo que se cambie en el modo simulado: sobreviven a una recarga, como en la API. */
const MOCK_CONTACTS_KEY = 'comgas.mock-contacts';
type ContactDto = Schemas['ContactDto'];
const mockContacts = () =>
  JSON.parse(
    sessionStorage.getItem(MOCK_CONTACTS_KEY) ?? JSON.stringify(DEMO_CONTACTS),
  ) as ContactDto[];
const saveMockContacts = (contacts: ContactDto[]) =>
  sessionStorage.setItem(
    MOCK_CONTACTS_KEY,
    JSON.stringify([...contacts].sort((a, b) => a.fullName.localeCompare(b.fullName, 'es'))),
  );

/** POST y PUT ~/accounts/me/contacts: el mismo carné no puede estar dos veces. */
const saveMockContact = (body: unknown, contactId?: string): MockResponse => {
  const contacts = mockContacts();
  const others = contacts.filter((contact) => contact.contactId !== contactId);
  if (contactId && others.length === contacts.length) {
    return problem(404, 'NotFound');
  }
  const form = body as Schemas['ContactForm'];
  if (others.some(({ nationalId }) => nationalId === form.nationalId)) {
    return problem(409, 'Duplicated');
  }
  const saved = { ...form, contactId: contactId ?? crypto.randomUUID() };
  saveMockContacts([...others, saved]);
  return { status: contactId ? 200 : 201, data: saved };
};

/** GET ~/purchase-options: sin sesión, las de una primera compra. Hasta 2 cilindros nuevos por pedido y recargas hasta los que tiene. */
const purchaseOptions = (): Schemas['PurchaseOptionsDto'] => {
  const hasBought = hasMockSession();
  const held = hasBought ? DEMO_HELD_CYLINDERS : 0;
  const last = hasBought ? mockOrders()[0] : null;
  const maxFor: Record<Schemas['ProductType'], number> = {
    NewCylinderWithGas: MAX_NEW_CYLINDERS,
    Refill: held,
    InstallationModule: MAX_ITEMS_PER_LINE,
  };
  return {
    hasContract: hasBought,
    suggestedPickupPointId: last?.pickupPoint.pickupPointId ?? null,
    suggestedContactId: last?.pickupPerson.contactId ?? null,
    heldCylindersQuantity: held,
    options: PRODUCTS.map(({ productId, slug, name, type, price }) => ({
      productId,
      slug,
      name,
      type,
      price,
      maxItemsQuantity: maxFor[type],
    })),
    isPaymentAvailable: true,
  };
};

/** Sesión del cliente de ejemplo: sobrevive a una recarga, como la cookie de la API. */
const MOCK_SESSION_KEY = 'comgas.mock-session';
const hasMockSession = () => sessionStorage.getItem(MOCK_SESSION_KEY) === DEMO_CUSTOMER.userId;

/** Abre la sesión del cliente de ejemplo sin pasar por el acceso (para las pruebas). */
export const signInMockCustomer = () =>
  sessionStorage.setItem(MOCK_SESSION_KEY, DEMO_CUSTOMER.userId);

/** POST ~/sessions simulado: solo entra el cliente de ejemplo. */
const mockLogin = (body: unknown): MockResponse => {
  const input = body as Partial<{ email: string; password: string }>;
  if (
    input.email?.trim().toLowerCase() !== DEMO_CUSTOMER_EMAIL ||
    input.password !== DEMO_CUSTOMER_PASSWORD
  ) {
    return problem(401, 'InvalidCredentials');
  }
  sessionStorage.setItem(MOCK_SESSION_KEY, DEMO_CUSTOMER.userId);
  return ok(DEMO_CUSTOMER);
};

/** Los pedidos hechos en el modo simulado: sobreviven a una recarga, como en la API. */
const MOCK_ORDERS_KEY = 'comgas.mock-orders';
type OrderDetail = Schemas['OrderDetailDto'];
const mockOrders = (): OrderDetail[] => [
  ...(JSON.parse(sessionStorage.getItem(MOCK_ORDERS_KEY) ?? '[]') as OrderDetail[]),
  DEMO_ORDER,
];
const saveMockOrder = (order: OrderDetail) =>
  sessionStorage.setItem(
    MOCK_ORDERS_KEY,
    JSON.stringify([
      order,
      ...mockOrders().filter(
        ({ reservationCode }) =>
          reservationCode !== order.reservationCode &&
          reservationCode !== DEMO_ORDER.reservationCode,
      ),
    ]),
  );
const statusEvent = (status: Schemas['OrderStatus']) => ({
  occurredAt: new Date().toISOString(),
  type: 'StatusChanged' as const,
  status,
  note: null,
});

const inDays = (days: number) => new Date(Date.now() + days * 24 * 60 * 60 * 1000).toISOString();

const toOrderPerson = (contact: ContactDto): Schemas['OrderPickupPersonDto'] => ({
  contactId: contact.contactId,
  fullName: contact.fullName,
  nationalIdMasked: `*******${contact.nationalId.slice(-4)}`,
  phone: contact.phone,
});

/** POST ~/orders simulado: el pedido queda pendiente de pago. */
const placeMockOrder = (body: unknown): MockResponse => {
  const command = body as Schemas['PlaceOrderCommand'];
  const contact = mockContacts().find(({ contactId }) => contactId === command.contactId);
  const point = PICKUP_POINTS.find((item) => item.pickupPointId === command.pickupPointId);
  const messenger = mockContacts().find(
    ({ contactId }) => contactId === command.messengerContactId,
  );
  if (!contact || !point) {
    return problem(404, contact ? 'PickupPointNotFound' : 'NotFound');
  }
  const lines = command.lines.map(({ productId, itemsQuantity }) => {
    const { slug, name, type, price } = PRODUCTS.find((item) => item.productId === productId)!;
    return {
      productId,
      slug,
      name,
      type,
      unitPrice: price,
      itemsQuantity,
      lineTotal: { ...price, amount: price.amount * itemsQuantity },
    };
  });
  const total = {
    amount: lines.reduce((sum, { lineTotal }) => sum + lineTotal.amount, 0),
    currencyId: lines[0].unitPrice.currencyId,
  };
  const order: OrderDetail = {
    ...DEMO_ORDER,
    reservationCode: `DEMPED${String(mockOrders().length + 1).padStart(4, '2')}`,
    status: 'Placed',
    createdAt: new Date().toISOString(),
    paidAt: null,
    pickupAvailableFrom: null,
    deliveredAt: null,
    contract: { contractNumber: DEMO_CONTRACT_NUMBER },
    pickupPoint: toPickupPointDto(point),
    pickupPerson: toOrderPerson(contact),
    messenger: messenger ? toOrderPerson(messenger) : null,
    lines,
    subtotal: total,
    total,
    expectedReturnedCylindersQuantity: lines
      .filter(({ type }) => type === 'Refill')
      .reduce((sum, { itemsQuantity }) => sum + itemsQuantity, 0),
    timeline: [statusEvent('Placed')],
    canRetryPayment: true,
    paymentDueAt: inDays(1),
  };
  saveMockOrder(order);
  const placed: Schemas['PlacedOrderDto'] = {
    reservationCode: order.reservationCode,
    accessToken: '',
    total,
    order,
  };
  return { status: 201, data: placed };
};

/** Empieza un pago simulado: su id es el código del pedido. */
const startMockPayment = (code: string): MockResponse => {
  const order = mockOrders().find((item) => item.reservationCode === code);
  if (!order?.canRetryPayment) {
    return order ? problem(409, 'OrderInvalidStatusTransition') : problem(404, 'NotFound');
  }
  const { amount, currencyId } = order.total;
  return {
    status: 201,
    data: { url: `/test-payment/${code}?order=${code}&amount=${amount}&currency=${currencyId}` },
  };
};

const completeMockPayment = (code: string, body: unknown): MockResponse => {
  const order = mockOrders().find((item) => item.reservationCode === code);
  if (!order) {
    return problem(404, 'NotFound');
  }
  if (!order.canRetryPayment) {
    return problem(409, 'PaymentAlreadyCompleted');
  }
  if ((body as Schemas['FakePaymentResultForm']).succeeded) {
    saveMockOrder({
      ...order,
      status: 'Paid',
      paidAt: new Date().toISOString(),
      timeline: [...order.timeline, statusEvent('Paid')],
      canRetryPayment: false,
      paymentDueAt: null,
      pickupAvailableFrom: inDays(3),
      hasPickupCode: true,
    });
  }
  return { status: 204, data: undefined };
};

/** Una ruta que exige la sesión del cliente de ejemplo. */
const withSession = (handle: (request: MockRequest) => MockResponse) => (request: MockRequest) =>
  hasMockSession() ? handle(request) : problem(401);

export const MOCK_ROUTES: MockRoute[] = [
  { method: 'POST', pattern: /^\/sessions$/, handle: ({ body }) => mockLogin(body) },
  {
    method: 'DELETE',
    pattern: /^\/sessions\/current$/,
    handle: () => {
      sessionStorage.removeItem(MOCK_SESSION_KEY);
      return { status: 204, data: undefined };
    },
  },
  { method: 'GET', pattern: /^\/accounts\/me$/, handle: withSession(() => ok(DEMO_CUSTOMER)) },
  {
    method: 'GET',
    pattern: /^\/purchase-options$/,
    handle: () => ok(purchaseOptions()),
  },
  {
    method: 'GET',
    pattern: /^\/accounts\/me\/contacts$/,
    handle: withSession(() => ok(mockContacts())),
  },
  {
    method: 'POST',
    pattern: /^\/accounts\/me\/contacts$/,
    handle: ({ body }) => (hasMockSession() ? saveMockContact(body) : problem(401)),
  },
  {
    method: 'PUT',
    pattern: /^\/accounts\/me\/contacts\/(?<contactId>[\w-]+)$/,
    handle: ({ body, params }) =>
      hasMockSession() ? saveMockContact(body, params.contactId) : problem(401),
  },
  {
    method: 'DELETE',
    pattern: /^\/accounts\/me\/contacts\/(?<contactId>[\w-]+)$/,
    handle: ({ params }) => {
      if (!hasMockSession()) return problem(401);
      saveMockContacts(mockContacts().filter(({ contactId }) => contactId !== params.contactId));
      return { status: 204, data: undefined };
    },
  },
  {
    method: 'GET',
    pattern: /^\/orders$/,
    handle: withSession(({ query }) => {
      const isClosed = query.get('isClosed');
      const items = mockOrders()
        .map(toOrderSummary)
        .filter(
          ({ status }) =>
            isClosed === null ||
            ORDER_STATUSES_BY_TAB.history.includes(status) === (isClosed === 'true'),
        )
        .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
      if (query.get('oldestFirst') === 'true') items.reverse();
      return ok({ pageIndex: 0, totalCount: items.length, totalPages: 1, items });
    }),
  },
  {
    method: 'POST',
    pattern: /^\/orders$/,
    handle: ({ body }) => (hasMockSession() ? placeMockOrder(body) : problem(401)),
  },
  {
    method: 'POST',
    pattern: /^\/orders\/(?<reservationCode>[\w-]+)\/payments$/,
    handle: ({ params }) => startMockPayment(params.reservationCode),
  },
  {
    method: 'PUT',
    pattern: /^\/fake-payments\/(?<paymentId>[\w-]+)\/result$/,
    handle: ({ params, body }) => completeMockPayment(params.paymentId, body),
  },
  {
    method: 'GET',
    pattern: /^\/orders\/(?<reservationCode>[\w-]+)\/pickup-code$/,
    handle: ({ params }) => {
      if (!hasMockSession()) return problem(401);
      const order = mockOrders().find((item) => item.reservationCode === params.reservationCode);
      const { pickupPoint, pickupAvailableFrom } = order ?? {};
      return order?.hasPickupCode
        ? ok({ ...DEMO_PICKUP_CODE, pickupPoint, pickupAvailableFrom })
        : problem(404, 'NotFound');
    },
  },
  {
    method: 'GET',
    pattern: /^\/orders\/(?<reservationCode>[\w-]+)$/,
    handle: ({ params }) => {
      if (!hasMockSession()) return problem(401);
      const order = mockOrders().find((item) => item.reservationCode === params.reservationCode);
      return order ? ok(order) : problem(404, 'NotFound');
    },
  },
  {
    method: 'PUT',
    pattern: /^\/accounts\/me\/profile$/,
    handle: ({ body }) =>
      hasMockSession() ? ok({ ...DEMO_CUSTOMER, ...(body as object) }) : problem(401),
  },
  {
    method: 'GET',
    pattern: /^\/products$/,
    handle: () => ok(PRODUCTS),
  },
  {
    method: 'GET',
    pattern: /^\/products\/(?<slug>[\w-]+)$/,
    handle: ({ params }) => {
      const product = PRODUCTS.find(({ slug }) => slug === params.slug);
      return product ? ok(product) : problem(404, 'NotFound');
    },
  },
  {
    method: 'GET',
    pattern: /^\/provinces$/,
    handle: () =>
      ok(
        byName(
          PROVINCES.map(({ provinceId, name }) => ({
            provinceId,
            name,
            hasCoverage: MUNICIPALITIES.some(
              (municipality) => municipality.provinceId === provinceId && municipality.hasCoverage,
            ),
          })),
        ),
      ),
  },
  {
    method: 'GET',
    pattern: /^\/provinces\/(?<provinceId>[\w-]+)\/municipalities$/,
    handle: ({ params }) => {
      if (!PROVINCES.some(({ provinceId }) => provinceId === params.provinceId)) {
        return problem(404, 'NotFound');
      }
      return ok(
        byName(
          MUNICIPALITIES.filter(({ provinceId }) => provinceId === params.provinceId).map(
            ({ municipalityId, name, hasCoverage }) => ({
              municipalityId,
              name,
              hasCoverage,
              pickupPointsQuantity: PICKUP_POINTS.filter(
                (point) => point.municipalityId === municipalityId,
              ).length,
            }),
          ),
        ),
      );
    },
  },
  {
    method: 'POST',
    pattern: /^\/complaints$/,
    handle: () => ({ status: 201, data: { trackingCode: 'K7M2P9QX' } }),
  },
  {
    method: 'GET',
    pattern: /^\/pickup-points$/,
    handle: ({ query }) => {
      const provinceId = query.get('provinceId');
      const municipalityId = query.get('municipalityId');
      const productId = query.get('productId');
      return ok(
        byName(
          PICKUP_POINTS.filter(
            (point) =>
              (!provinceId || point.provinceId === provinceId) &&
              (!municipalityId || point.municipalityId === municipalityId) &&
              (!productId || point.availableProductIds.includes(productId)),
          ).map(toPickupPointDto),
        ),
      );
    },
  },
];
