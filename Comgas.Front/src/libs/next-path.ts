/** Solo rutas de la propia web (/buy), nunca otra dirección (//otro.sitio, /\otro.sitio o https://…). */
export const safeNext = (next: string | null) =>
  next && /^\/(?![/\\])[^\s\\]*$/.test(next) ? next : null;

/** La ruta con ?next=: a dónde volver después de entrar o de crear la cuenta. */
export const withNext = (path: string, next: string | null) =>
  next ? `${path}?next=${encodeURIComponent(next)}` : path;
