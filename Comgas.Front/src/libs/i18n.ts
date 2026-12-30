import i18n, { i18n as I18n } from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';
import Backend from 'i18next-http-backend';

import { DEFAULT_LANGUAGE, LANGUAGE_QUERY_PARAM, SUPPORTED_LANGUAGES } from 'constants/languages';

/** Mantiene <html lang> igual al idioma activo (lectores de pantalla, traductores, buscadores). */
export const syncDocumentLanguage = (instance: I18n) => {
  const apply = () => {
    const language = instance.resolvedLanguage ?? instance.language;
    if (language) {
      document.documentElement.lang = language;
    }
  };
  instance.on('languageChanged', apply);
  apply();
};

/** Si ha llegado algún idioma. Con el español basta: es el de reserva. */
export const hasTexts = (instance: I18n = i18n) =>
  SUPPORTED_LANGUAGES.some(({ code }) => instance.hasResourceBundle(code, 'translation'));

/**
 * Inicializa i18next. Los textos se cargan desde `/locales/{{lng}}/translation.json`.
 * Orden de elección del idioma (Diseño de la web, Idiomas): `?lng=` en la URL,
 * la elección guardada en el navegador, el idioma del navegador y, si no, español.
 */
export const i18nextInit = () => {
  syncDocumentLanguage(i18n);

  return i18n
    .use(Backend)
    .use(LanguageDetector)
    .use(initReactI18next)
    .init({
      debug: false,
      fallbackLng: DEFAULT_LANGUAGE,
      supportedLngs: SUPPORTED_LANGUAGES.map((language) => language.code),
      nonExplicitSupportedLngs: true,
      load: 'languageOnly',
      ns: ['translation'],
      defaultNS: 'translation',
      detection: {
        order: ['querystring', 'localStorage', 'navigator'],
        lookupQuerystring: LANGUAGE_QUERY_PARAM,
        caches: ['localStorage'],
        // «en-US» o «es-CU» del navegador se quedan en «en» y «es».
        convertDetectedLanguage: (language: string) => language.split('-')[0],
      },
      interpolation: {
        escapeValue: false,
      },
      backend: {
        // La versión (una por build) evita que la caché sirva textos de otra versión.
        loadPath: `/locales/{{lng}}/{{ns}}.json?v=${__LOCALES_VERSION__}`,
      },
    });
};
