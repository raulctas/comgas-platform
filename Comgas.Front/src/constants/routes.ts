/**
 * Mapa central de rutas. Toda navegación (Link, NavLink) usa estas constantes,
 * nunca textos sueltos. Se completa en cada tarea de la fase 1.
 */
export const routes = {
  home: '/',
  /** Muestra del sistema de diseño; solo existe en desarrollo. */
  designSystem: '/design-system',
} as const;
