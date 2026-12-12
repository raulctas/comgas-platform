/** Huecos de los borradores: `[[RNC]]` en los ficheros de traducción. */
export const PENDING = /\[\[(.+?)\]\]/g;

/** Cuántos huecos pendientes tiene un texto. */
export const countPending = (text: string) => text.match(PENDING)?.length ?? 0;
