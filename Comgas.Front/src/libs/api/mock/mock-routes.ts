import {
  CONTRACTS,
  contractLocation,
  CYLINDER_LIMITS,
  MAX_ITEMS_PER_LINE,
  type MockContract,
} from 'data/contracts';
import type { AccountContract } from 'queries/account-contracts';
import { DELIVERY_STATISTICS } from 'data/delivery-statistics';
import {
  DEMO_CUSTOMER,
  DEMO_CUSTOMER_CONTRACTS,
  DEMO_CUSTOMER_EMAIL,
  DEMO_CUSTOMER_PASSWORD,
} from 'data/demo-customer';
import { MUNICIPALITIES, PROVINCES } from 'data/coverage';
import { DEMO_ORDER, DEMO_PICKUP_CODE, toOrderSummary } from 'data/demo-orders';
import { MockPickupPoint, PICKUP_POINTS } from 'data/pickup-points';
import { PRODUCTS } from 'data/products';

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

/** Las personas añadidas al comprar en el modo simulado: sobreviven a una recarga, como en la API. */
const MOCK_CONTRACTS_KEY = 'comgas.mock-contracts';
const addedContracts = () =>
  JSON.parse(sessionStorage.getItem(MOCK_CONTRACTS_KEY) ?? '[]') as (MockContract &
    AccountContract)[];
const findContract = (contractNumber: string) =>
  [...addedContracts(), ...CONTRACTS].find((item) => item.contractNumber === contractNumber);

/**
 * GET ~/contracts/{contractNumber}/purchase-options: lo que puede comprar el contrato
 * ahora (cilindros nuevos hasta su límite, recargas hasta los cilindros que tiene).
 */
const purchaseOptions = (contractNumber: string) => {
  const contract = findContract(contractNumber);
  if (!contract) {
    return problem(404, 'ContractNotFound');
  }
  if (contract.status !== 'Active') {
    return problem(409, 'ContractNotActive');
  }
  const { municipality, province, suggestedPickupPointId } = contractLocation(contract);
  const held = contract.heldCylindersQuantity;
  const maxFor = (type: Schemas['ProductType']) => {
    const max =
      type === 'NewCylinderWithGas'
        ? CYLINDER_LIMITS[contract.segment] - held
        : type === 'Refill'
          ? held
          : MAX_ITEMS_PER_LINE;
    return Math.max(0, Math.min(max, MAX_ITEMS_PER_LINE));
  };
  const options: Schemas['ContractPurchaseOptionsDto'] = {
    contractNumber: contract.contractNumber,
    segment: contract.segment,
    holderMaskedName: contract.holderMaskedName,
    municipalityId: municipality.municipalityId,
    municipalityName: municipality.name,
    provinceId: province.provinceId,
    provinceName: province.name,
    suggestedPickupPointId,
    heldCylindersQuantity: held,
    options: PRODUCTS.map(({ productId, slug, type, price }) => ({
      productId,
      slug,
      type,
      price,
      maxItemsQuantity: maxFor(type),
    })),
    isPaymentAvailable: true,
  };
  return ok(options);
};

/** Dígito de control Luhn sobre año y correlativo, como ContractNumber en la API. */
export const contractCheckDigit = (digits: string) => {
  const sum = [...digits].reverse().reduce((total, char, position) => {
    const digit = Number(char) * (position % 2 === 0 ? 2 : 1);
    return total + (digit > 9 ? digit - 9 : digit);
  }, 0);
  return (10 - (sum % 10)) % 10;
};

/** POST ~/contracts simulado: devuelve un número nuevo con su dígito de control. */
const createMockContract = (body: unknown): MockResponse => {
  const command = body as Partial<Schemas['CreateContractCommand']>;
  const municipality = MUNICIPALITIES.find(
    ({ municipalityId }) => municipalityId === command.municipalityId,
  );
  if (!municipality) {
    return problem(404, 'NotFound');
  }
  if (!municipality.hasCoverage) {
    return problem(400, 'MunicipalityNotActive');
  }
  const year = new Date().getFullYear();
  const sequence = String(501 + addedContracts().length).padStart(6, '0');
  const words = (command.holderFullName ?? '').trim().split(/\s+/).filter(Boolean);
  const initial = (word: string) => `${word[0]?.toUpperCase() ?? ''}.`;
  const masked =
    words.length <= 1
      ? words.map(initial).join('')
      : words.length === 2
        ? `${initial(words[0])} ${words[1]}`
        : [
            ...words.slice(0, -2).map(initial),
            words[words.length - 2],
            initial(words[words.length - 1]),
          ].join(' ');
  const created: Schemas['ContractCreatedDto'] = {
    contractNumber: `CG-${year}-${sequence}-${contractCheckDigit(`${year}${sequence}`)}`,
    holderMaskedName: masked,
    municipalityName: municipality.name,
    createdAt: new Date().toISOString(),
  };
  const added: MockContract & AccountContract = {
    ...created,
    segment: command.segment ?? 'Family',
    status: 'Active',
    businessName: command.businessName ?? null,
    holderFullName: command.holderFullName ?? '',
    provinceName: PROVINCES.find(({ provinceId }) => provinceId === municipality.provinceId)!.name,
    heldCylindersQuantity: 0,
  };
  sessionStorage.setItem(MOCK_CONTRACTS_KEY, JSON.stringify([added, ...addedContracts()]));
  return { status: 201, data: created };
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

const inOneDay = () => new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();

/** POST ~/orders simulado: el pedido queda pendiente de pago. */
const placeMockOrder = (body: unknown): MockResponse => {
  const command = body as Schemas['PlaceOrderCommand'];
  const contract = findContract(command.contractNumber);
  const point = PICKUP_POINTS.find((item) => item.pickupPointId === command.pickupPointId);
  if (!contract || !point) {
    return problem(404, contract ? 'PickupPointNotFound' : 'ContractNotFound');
  }
  const { municipality, province } = contractLocation(contract);
  const lines = command.lines.map(({ productId, itemsQuantity }) => {
    const { slug, type, price } = PRODUCTS.find((item) => item.productId === productId)!;
    return {
      productId,
      slug,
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
    contract: {
      contractNumber: contract.contractNumber,
      holderMaskedName: contract.holderMaskedName,
      municipalityName: municipality.name,
      provinceName: province.name,
    },
    pickupPoint: toPickupPointDto(point),
    pickupPerson: command.pickup
      ? { fullName: command.pickup.fullName, nationalIdMasked: '*******0000', isHolder: false }
      : { ...DEMO_ORDER.pickupPerson, fullName: contract.holderMaskedName },
    lines,
    subtotal: total,
    total,
    expectedReturnedCylindersQuantity: lines
      .filter(({ type }) => type === 'Refill')
      .reduce((sum, { itemsQuantity }) => sum + itemsQuantity, 0),
    timeline: [statusEvent('Placed')],
    canRetryPayment: true,
    paymentDueAt: inOneDay(),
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
      pickupAvailableFrom: inOneDay(),
      hasPickupCode: true,
    });
  }
  return { status: 204, data: undefined };
};

/** Una ruta que exige la sesión del cliente de ejemplo. */
const withSession = (handle: () => MockResponse) => () =>
  hasMockSession() ? handle() : problem(401);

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
    pattern: /^\/accounts\/me\/contracts$/,
    handle: withSession(() => ok([...addedContracts(), ...DEMO_CUSTOMER_CONTRACTS])),
  },
  {
    method: 'GET',
    pattern: /^\/orders$/,
    handle: withSession(() => {
      const items = mockOrders().map(toOrderSummary);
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
    method: 'POST',
    pattern: /^\/contracts$/,
    handle: ({ body }) => (hasMockSession() ? createMockContract(body) : problem(401)),
  },
  {
    method: 'GET',
    pattern: /^\/contracts\/(?<contractNumber>[\w-]+)\/purchase-options$/,
    handle: ({ params }) =>
      hasMockSession() ? purchaseOptions(params.contractNumber) : problem(401),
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
    method: 'GET',
    pattern: /^\/pickup-points$/,
    handle: ({ query }) => {
      const provinceId = query.get('provinceId');
      const municipalityId = query.get('municipalityId');
      const productId = query.get('productId');
      if (!provinceId && !municipalityId) {
        return problem(400, 'Validation');
      }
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
  {
    method: 'GET',
    pattern: /^\/delivery-statistics$/,
    handle: () => ok(DELIVERY_STATISTICS),
  },
];
