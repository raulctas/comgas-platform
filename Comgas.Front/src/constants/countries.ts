/**
 * Países más habituales de quien paga o tiene cuenta (ISO 3166-1 alfa-2). El nombre lo da Intl en el
 * idioma activo; la API acepta cualquier código de dos letras.
 */
export const PAYER_COUNTRIES = [
  'US',
  'ES',
  'MX',
  'CA',
  'IT',
  'DE',
  'FR',
  'GB',
  'PT',
  'CH',
  'NL',
  'BE',
  'SE',
  'NO',
  'DK',
  'AT',
  'IE',
  'PA',
  'DO',
  'CR',
  'VE',
  'CO',
  'EC',
  'PE',
  'CL',
  'AR',
  'UY',
  'BR',
  'PR',
  'RU',
  'CN',
] as const;

const toOptions = (codes: readonly string[], language: string) => {
  const names = new Intl.DisplayNames([language], { type: 'region' });
  return codes
    .map((code) => ({ value: code, label: names.of(code) ?? code }))
    .sort((a, b) => a.label.localeCompare(b.label, language));
};

/** Desde dónde se paga: sin Cuba, porque la tarjeta tiene que estar emitida fuera. */
export const countryOptions = (language: string) => toOptions(PAYER_COUNTRIES, language);

/** Dónde vive quien crea la cuenta: también en Cuba. */
export const residenceOptions = (language: string) =>
  toOptions(['CU', ...PAYER_COUNTRIES], language);

/** El país de la cuenta, si desde él se puede pagar; si no, se elige. */
export const payerCountry = (countryId: string | null | undefined) =>
  PAYER_COUNTRIES.find((code) => code === countryId) ?? '';
