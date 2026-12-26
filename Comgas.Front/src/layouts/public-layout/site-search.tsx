import { ArrowRight } from 'lucide-react';
import { useId, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { SEARCH_SUGGESTIONS } from 'constants/navigation';
import { useProducts } from 'queries/catalog';

import { searchContent, translatedEntries } from './search-content';
import styles from './site-search.module.css';

interface SiteSearchProps {
  id: string;
  inputRef: React.RefObject<HTMLInputElement>;
}

/** Panel del buscador de contenidos, bajo la cabecera. */
export const SiteSearch = ({ id, inputRef }: SiteSearchProps) => {
  const { t, i18n } = useTranslation();
  const { data: products } = useProducts();
  const { language } = i18n;
  const [query, setQuery] = useState('');
  const inputId = useId();
  const listId = useId();

  const hasQuery = query.trim().length > 0;
  const results = useMemo(() => {
    if (hasQuery) {
      return searchContent({ t, language }, query, products);
    }
    const entries = translatedEntries({ t, language }, products);
    // Un producto sugerido puede haber dejado de venderse.
    return SEARCH_SUGGESTIONS.flatMap(
      (suggestion) => entries.find((entry) => entry.id === suggestion) ?? [],
    );
  }, [t, language, products, query, hasQuery]);

  return (
    <div id={id} className={styles.panel}>
      <div className={styles.inner}>
        <form role="search" className={styles.form} onSubmit={(event) => event.preventDefault()}>
          <label htmlFor={inputId} className={styles.label}>
            {t('search.label')}
          </label>
          <input
            ref={inputRef}
            id={inputId}
            type="search"
            className={styles.input}
            value={query}
            placeholder={t('search.placeholder')}
            autoComplete="off"
            aria-describedby={listId}
            onChange={(event) => setQuery(event.target.value)}
          />
        </form>

        <p id={listId} className={styles.status} role="status">
          {hasQuery ? t('search.resultsCount', { count: results.length }) : t('search.suggestions')}
        </p>

        {results.length > 0 ? (
          <ul className={styles.results}>
            {results.map((result) => (
              <li key={result.id}>
                <Link to={result.to} className={styles.result}>
                  <span>
                    <span className={styles.title}>{result.title}</span>
                    <span className={styles.section}>{result.section}</span>
                  </span>
                  <ArrowRight aria-hidden="true" size={18} />
                </Link>
              </li>
            ))}
          </ul>
        ) : (
          <p className={styles.empty}>{t('search.noResults')}</p>
        )}
      </div>
    </div>
  );
};
