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

export const countryOptions = (language: string) => {
  const names = new Intl.DisplayNames([language], { type: 'region' });
  return PAYER_COUNTRIES.map((code) => ({ value: code, label: names.of(code) ?? code })).sort(
    (a, b) => a.label.localeCompare(b.label, language),
  );
};
