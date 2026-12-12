import es from '../../public/locales/es/translation.json';
import en from '../../public/locales/en/translation.json';

import { SUPPORTED_LANGUAGES } from 'constants/languages';

/**
 * Valor de un fichero de traducción. Las listas (por ejemplo, `includes` o las
 * preguntas frecuentes) se aplanan por posición: `includes.0`, `includes.1`.
 */
type TranslationValue = string | TranslationValue[] | { [key: string]: TranslationValue };
type Translations = { [key: string]: TranslationValue };

/** Aplana el JSON de traducciones en claves con puntos: `home.title`. */
const flatten = (translations: Translations, prefix = ''): Record<string, string> =>
  Object.entries(translations).reduce<Record<string, string>>((keys, [key, value]) => {
    const path = prefix ? `${prefix}.${key}` : key;
    return typeof value === 'string'
      ? { ...keys, [path]: value }
      : { ...keys, ...flatten(value as Translations, path) };
  }, {});

const LOCALES: Record<string, Record<string, string>> = {
  es: flatten(es as unknown as Translations),
  en: flatten(en as unknown as Translations),
};

describe('ficheros de traducción', () => {
  it('hay un fichero por cada idioma de la web', () => {
    expect(Object.keys(LOCALES).sort()).toEqual(SUPPORTED_LANGUAGES.map(({ code }) => code).sort());
  });

  it('el inglés tiene todas las claves del español', () => {
    const missing = Object.keys(LOCALES.es).filter((key) => !(key in LOCALES.en));
    expect(missing, `Faltan en en/translation.json: ${missing.join(', ')}`).toEqual([]);
  });

  it('el inglés no tiene claves que no estén en español', () => {
    const extra = Object.keys(LOCALES.en).filter((key) => !(key in LOCALES.es));
    expect(extra, `Sobran en en/translation.json: ${extra.join(', ')}`).toEqual([]);
  });

  it.each(Object.keys(LOCALES))('ningún texto está vacío en %s', (language) => {
    const empty = Object.entries(LOCALES[language])
      .filter(([, value]) => value.trim() === '')
      .map(([key]) => key);
    expect(empty).toEqual([]);
  });

  it.each(Object.keys(LOCALES))(
    'las variables {{...}} coinciden entre idiomas (%s)',
    (language) => {
      const variables = (text: string) =>
        [...text.matchAll(/{{\s*(\w+)\s*}}/g)].map(([, name]) => name).sort();
      const mismatched = Object.keys(LOCALES.es).filter(
        (key) =>
          key in LOCALES[language] &&
          variables(LOCALES.es[key]).join() !== variables(LOCALES[language][key]).join(),
      );
      expect(mismatched).toEqual([]);
    },
  );
});
