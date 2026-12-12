import type { components } from './api-types';

/**
 * Esquemas del contrato de la API (generados de docs/openapi.yaml con `yarn api:types`).
 * Solo los usan libs/api, src/data y las queries; las páginas trabajan con los tipos
 * ya transformados de src/interfaces.
 */
export type Schemas = components['schemas'];
