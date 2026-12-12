import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';
import Backend from 'i18next-http-backend';

import { DEFAULT_LANGUAGE, SUPPORTED_LANGUAGES } from 'constants/languages';

/**
 * Inicializa i18next. Los textos se cargan desde `/locales/{{lng}}/translation.json`.
 * Orden de elección del idioma (Diseño de la web, Idiomas): `?lng=` en la URL,
 * la elección guardada en el navegador, el idioma del navegador y, si no, español.
 * El idioma de la cuenta del cliente se añade en la fase 2.
 */
export const i18nextInit = () => {
  // Mantiene <html lang> sincronizado con el idioma activo.
  i18n.on('languageChanged', (language) => {
    document.documentElement.lang = language;
  });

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
        lookupQuerystring: 'lng',
        caches: ['localStorage'],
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
