import { PAYER_COUNTRIES } from './countries';

/** Un país fuera de la lista: el número se escribe con su prefijo. */
export const OTHER_COUNTRY = 'OTHER';

const CODES: Record<'CU' | (typeof PAYER_COUNTRIES)[number], string> = {
  CU: '53',
  US: '1',
  ES: '34',
  MX: '52',
  CA: '1',
  IT: '39',
  DE: '49',
  FR: '33',
  GB: '44',
  PT: '351',
  CH: '41',
  NL: '31',
  BE: '32',
  SE: '46',
  NO: '47',
  DK: '45',
  AT: '43',
  IE: '353',
  PA: '507',
  DO: '1',
  CR: '506',
  VE: '58',
  CO: '57',
  EC: '593',
  PE: '51',
  CL: '56',
  AR: '54',
  UY: '598',
  BR: '55',
  PR: '1',
  RU: '7',
  CN: '86',
};
export type DialingCountry = keyof typeof CODES | typeof OTHER_COUNTRY;

/** Los países que comparten el +1 y se distinguen por el código de zona. */
const AREA_CODES: Partial<Record<DialingCountry, RegExp>> = {
  DO: /^\+1(809|829|849)/,
  PR: /^\+1(787|939)/,
};

export const dialingCode = (country: DialingCountry) =>
  country === OTHER_COUNTRY ? '' : CODES[country];

export const isDialingCountry = (code: string | null | undefined): code is keyof typeof CODES =>
  !!code && code in CODES;

/** El país de un número con prefijo (+5351234567). */
export const countryOfPhone = (phone: string): DialingCountry => {
  const countries = Object.keys(CODES).filter(isDialingCountry);
  return (
    countries.find((country) => AREA_CODES[country]?.test(phone)) ??
    countries.find((country) => phone.startsWith(`+${CODES[country]}`)) ??
    OTHER_COUNTRY
  );
};

/** Un número guardado sin prefijo toma el del país de la cuenta. */
export const withDialingCode = (phone: string | null, countryId: string | null) => {
  const number = (phone ?? '').trim();
  return !number || number.startsWith('+') || !isDialingCountry(countryId)
    ? number
    : `+${CODES[countryId]}${number.replace(/\D/g, '')}`;
};

/** Cuba la primera y el resto por orden alfabético: «España (+34)». */
export const dialingOptions = (language: string, otherLabel: string) => {
  const names = new Intl.DisplayNames([language], { type: 'region' });
  const label = (code: keyof typeof CODES) => `${names.of(code) ?? code} (+${CODES[code]})`;
  const rest = PAYER_COUNTRIES.map((code) => ({ value: code as string, label: label(code) })).sort(
    (a, b) => a.label.localeCompare(b.label, language),
  );
  return [
    { value: 'CU', label: label('CU') },
    ...rest,
    { value: OTHER_COUNTRY, label: otherLabel },
  ];
};
