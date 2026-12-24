import { Menu, Search, X } from 'lucide-react';
import { useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useLocation } from 'react-router-dom';

import { AccountMenu } from 'layouts/account-menu';
import { BrandLogo } from 'components/brand-logo';
import { ButtonLink } from 'components/button';
import { LanguageSelector } from 'components/language-selector';
import { routes } from 'constants/routes';

import styles from './site-header.module.css';
import { SiteMenu } from './site-menu';
import { SiteSearch } from './site-search';

type Panel = 'menu' | 'search' | null;

/**
 * Cabecera fija de la zona pública: marca y menú a la izquierda, buscador en el centro y, a la
 * derecha, Contratar, Comprar, el idioma y la cuenta (la última, como en las tiendas en línea). Solo un panel abierto a la vez; se cierra con Escape,
 * al pulsar fuera o al navegar.
 */
export const SiteHeader = () => {
  const { t } = useTranslation();
  const location = useLocation();
  const [openPanel, setOpenPanel] = useState<Panel>(null);
  const headerRef = useRef<HTMLElement>(null);
  const menuButtonRef = useRef<HTMLButtonElement>(null);
  const searchButtonRef = useRef<HTMLButtonElement>(null);
  const searchInputRef = useRef<HTMLInputElement>(null);
  const menuId = useId();
  const searchId = useId();

  // Al navegar se cierra lo que estuviera abierto.
  useEffect(() => {
    setOpenPanel(null);
  }, [location.pathname, location.hash]);

  useEffect(() => {
    if (openPanel === 'search') {
      searchInputRef.current?.focus();
    }
    if (!openPanel) {
      return undefined;
    }

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpenPanel(null);
        (openPanel === 'menu' ? menuButtonRef : searchButtonRef).current?.focus();
      }
    };
    const handlePointerDown = (event: MouseEvent) => {
      if (!headerRef.current?.contains(event.target as Node)) {
        setOpenPanel(null);
      }
    };

    document.addEventListener('keydown', handleKeyDown);
    document.addEventListener('mousedown', handlePointerDown);
    return () => {
      document.removeEventListener('keydown', handleKeyDown);
      document.removeEventListener('mousedown', handlePointerDown);
    };
  }, [openPanel]);

  const toggle = (panel: Exclude<Panel, null>) =>
    setOpenPanel((current) => (current === panel ? null : panel));

  const closeMenu = () => {
    setOpenPanel(null);
    menuButtonRef.current?.focus();
  };

  const isMenuOpen = openPanel === 'menu';
  const isSearchOpen = openPanel === 'search';

  return (
    <header ref={headerRef} className={styles.header}>
      <div className={styles.bar}>
        <BrandLogo tone="dark" compact />

        <button
          ref={menuButtonRef}
          type="button"
          className={styles.menuButton}
          aria-haspopup="dialog"
          aria-expanded={isMenuOpen}
          aria-controls={menuId}
          onClick={() => toggle('menu')}
        >
          <Menu aria-hidden="true" size={22} />
          <span className={styles.menuLabel}>{t('nav.menu')}</span>
        </button>

        <button
          ref={searchButtonRef}
          type="button"
          className={`${styles.searchButton} ${isSearchOpen ? styles.active : ''}`}
          aria-expanded={isSearchOpen}
          aria-controls={searchId}
          aria-label={t('search.open')}
          onClick={() => toggle('search')}
        >
          <span className={styles.searchText} aria-hidden="true">
            {t('search.open')}
          </span>
          {isSearchOpen ? (
            <X aria-hidden="true" size={22} />
          ) : (
            <Search aria-hidden="true" size={22} />
          )}
        </button>

        <div className={styles.actions}>
          <ButtonLink to={routes.contract} variant="outline" className={styles.desktopOnly}>
            {t('nav.contract')}
          </ButtonLink>
          <ButtonLink to={routes.buy}>{t('nav.buy')}</ButtonLink>
          <div className={styles.desktopOnly}>
            <LanguageSelector tone="dark" />
          </div>
          <AccountMenu />
        </div>
      </div>

      {isMenuOpen && <SiteMenu id={menuId} onClose={closeMenu} />}
      {isSearchOpen && <SiteSearch id={searchId} inputRef={searchInputRef} />}
    </header>
  );
};
