import { createTestI18n } from 'test/test-utils';

import { syncDocumentLanguage } from './i18n';

describe('syncDocumentLanguage', () => {
  it('pone el idioma activo en <html lang> y lo cambia con él', async () => {
    const instance = createTestI18n('es');
    syncDocumentLanguage(instance);
    expect(document.documentElement.lang).toBe('es');

    await instance.changeLanguage('en');
    expect(document.documentElement.lang).toBe('en');
  });

  it('usa el idioma base, no la variante regional', async () => {
    const instance = createTestI18n('es');
    syncDocumentLanguage(instance);

    await instance.changeLanguage('en-US');
    expect(document.documentElement.lang).toBe('en');
  });
});
