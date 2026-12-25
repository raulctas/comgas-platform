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
  contacts: { all: ['contacts'] as const },
  purchaseOptions: {
    all: ['purchase-options'] as const,
    /** Con la cuenta: al entrar no valen las que se pidieron sin sesión. */
    of: (isBusiness: boolean, userId: string | null) =>
      [...queryKeys.purchaseOptions.all, { isBusiness, userId }] as const,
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
    everywhere: () => [...queryKeys.pickupPoints.all, 'everywhere'] as const,
    list: (filters: { provinceId?: string; municipalityId?: string; productId?: string }) =>
      [...queryKeys.pickupPoints.all, filters] as const,
  },
} as const;
