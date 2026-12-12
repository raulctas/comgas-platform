import { expect, test } from '@playwright/test';

test.describe('buscador de puntos de entrega', () => {
  test('en la portada, por provincia y municipio', async ({ page }) => {
    await page.goto('/');
    const finder = page.getByRole('region', { name: '¿Dónde puedo recoger?' });

    await finder.getByRole('combobox', { name: 'Provincia' }).selectOption({ label: 'Cienfuegos' });
    await expect(finder.getByText('9 puntos de entrega')).toBeVisible();

    await finder
      .getByRole('combobox', { name: 'Municipio' })
      .selectOption({ label: 'Abreus (1 punto)' });
    await expect(finder.getByText('1 punto de entrega')).toBeVisible();
    await expect(finder.getByText('Miércoles y viernes, de 08:00 a 16:00')).toBeVisible();

    await finder
      .getByRole('combobox', { name: 'Provincia' })
      .selectOption({ label: 'Holguín (próximamente)' });
    await expect(finder.getByText('Todavía no entregamos en Holguín')).toBeVisible();
  });

  test('en su página: municipio sin puntos y enlace compartible', async ({ page }) => {
    await page.goto('/pickup-points');
    await page.getByRole('button', { name: 'La Habana' }).click();
    await page
      .getByRole('combobox', { name: 'Municipio' })
      .selectOption({ label: 'Playa (sin puntos)' });

    await expect(page.getByText('En Playa todavía no hay puntos de entrega')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'COMGAS Boyeros' })).toBeVisible();
    await expect(page.getByText('Datos provisionales')).toBeVisible();

    // El enlace lleva la elección: al abrirlo de nuevo se ve lo mismo.
    const url = page.url();
    await page.goto(url);
    await expect(page.getByText('En Playa todavía no hay puntos de entrega')).toBeVisible();
  });
});
