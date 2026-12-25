import { expect, Page, test } from '@playwright/test';

/** El selector de idioma está en la cabecera en escritorio y dentro del menú en móvil. */
const languageSelector = async (page: Page) => {
  const header = page.getByRole('banner');
  // Hasta que se pinta la cabecera, el selector tampoco se ve en escritorio.
  await expect(header.getByRole('button', { name: 'Menú' })).toBeVisible();
  const inHeader = header.getByRole('group', { name: 'Idioma de la web' });
  if (await inHeader.isVisible()) {
    return inHeader;
  }
  await header.getByRole('button', { name: 'Menú' }).click();
  return header.getByRole('group', { name: 'Idioma de la web' });
};

test('cambiar de idioma traduce la web, el título y lang, y se recuerda', async ({ page }) => {
  await page.goto('/products');
  await expect(page.locator('html')).toHaveAttribute('lang', 'es');

  await (await languageSelector(page)).getByRole('button', { name: 'English' }).click();

  await expect(
    page.getByRole('heading', { level: 1, name: 'Products and services' }),
  ).toBeVisible();
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await expect(page).toHaveTitle('Products and services · COMGAS');
  await expect(page.getByText('$105')).toBeVisible();

  await page.reload();
  await expect(
    page.getByRole('heading', { level: 1, name: 'Products and services' }),
  ).toBeVisible();

  await page.goto('/products?lng=es');
  await expect(
    page.getByRole('heading', { level: 1, name: 'Productos y servicios' }),
  ).toBeVisible();
});
