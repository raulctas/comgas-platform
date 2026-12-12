/**
 * Claves de caché de React Query. Cada dominio tiene su raíz para poder invalidar
 * todo lo suyo de una vez (`queryClient.invalidateQueries({ queryKey: queryKeys.catalog.all })`).
 */
export const queryKeys = {
  catalog: {
    all: ['catalog'] as const,
    products: () => [...queryKeys.catalog.all, 'products'] as const,
    product: (slug: string) => [...queryKeys.catalog.all, 'products', slug] as const,
  },
  contracts: {
    all: ['contract'] as const,
    purchaseOptions: (contractNumber: string) =>
      [...queryKeys.contracts.all, contractNumber, 'purchase-options'] as const,
  },
  coverage: {
    all: ['coverage'] as const,
    provinces: () => [...queryKeys.coverage.all, 'provinces'] as const,
    municipalities: (provinceId: string) =>
      [...queryKeys.coverage.all, 'provinces', provinceId, 'municipalities'] as const,
  },
  statistics: {
    all: ['statistics'] as const,
    deliveries: () => [...queryKeys.statistics.all, 'deliveries'] as const,
  },
  pickupPoints: {
    all: ['pickup-points'] as const,
    list: (filters: { provinceId?: string; municipalityId?: string; productId?: string }) =>
      [...queryKeys.pickupPoints.all, filters] as const,
  },
} as const;
