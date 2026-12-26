import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';

import { LANGUAGE_QUERY_PARAM, SUPPORTED_LANGUAGES } from 'constants/languages';

import styles from './language-selector.module.css';

interface LanguageSelectorProps {
  /** Variante para fondos oscuros (cabecera marino). */
  tone?: 'light' | 'dark';
}

/**
 * Selector de idioma: un botón por idioma, con su nombre completo para lectores
 * de pantalla. Al elegir, i18next guarda la elección en el navegador; se quita
 * `?lng=` de la URL para que no vuelva a imponer el idioma anterior al recargar.
 */
export const LanguageSelector = ({ tone = 'light' }: LanguageSelectorProps) => {
  const { t, i18n } = useTranslation();
  const [searchParams, setSearchParams] = useSearchParams();
  const current = i18n.resolvedLanguage ?? i18n.language;

  const changeLanguage = (code: string) => {
    if (code === current) return;
    void i18n.changeLanguage(code);
    if (searchParams.has(LANGUAGE_QUERY_PARAM)) {
      const next = new URLSearchParams(searchParams);
      next.delete(LANGUAGE_QUERY_PARAM);
      setSearchParams(next, { replace: true });
    }
  };

  return (
    <div
      className={`${styles.selector} ${styles[tone]}`}
      role="group"
      aria-label={t('common.languageSelector')}
    >
      {SUPPORTED_LANGUAGES.map((language) => {
        const isCurrent = language.code === current;
        return (
          <button
            key={language.code}
            type="button"
            className={styles.option}
            lang={language.code}
            aria-label={`${language.shortLabel}, ${language.label}`}
            aria-pressed={isCurrent}
            onClick={() => changeLanguage(language.code)}
          >
            {language.shortLabel}
          </button>
        );
      })}
    </div>
  );
};
