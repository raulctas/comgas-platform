import { DELIVERY_STATISTICS } from 'data/delivery-statistics';
import { MUNICIPALITIES, PROVINCES } from 'data/coverage';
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

export const MOCK_ROUTES: MockRoute[] = [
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
