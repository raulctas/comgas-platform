import { expect, test } from '@playwright/test';

test.describe('compra', () => {
  test('portada → producto → comprar hasta Pagar', async ({ page }) => {
    await page.goto('/');
    await expect(
      page.getByRole('heading', {
        level: 1,
        name: 'Gas licuado para tu hogar o tu negocio en Cuba',
      }),
    ).toBeVisible();

    // Portada → ficha de la recarga.
    await page.getByRole('link', { name: 'Recarga de 10 kg' }).click();
    await expect(page).toHaveURL(/\/products\/recarga-10kg$/);
    await expect(page.getByRole('heading', { level: 1, name: 'Recarga de 10 kg' })).toBeVisible();

    // Ficha → compra, con la recarga marcada.
    await page.getByRole('main').getByRole('link', { name: 'Comprar', exact: true }).click();
    await expect(page).toHaveURL(/\/buy\?product=recarga-10kg$/);
    // A partir de aquí, todo dentro del contenido (la cabecera también tiene «Buscar» y «Comprar»).
    const main = page.getByRole('main');

    // 1. Contrato con 2 cilindros (de ejemplo).
    await main.getByRole('textbox', { name: /Número de contrato/ }).fill('CG-2027-000102-5');
    await main.getByRole('button', { name: 'Buscar' }).click();
    await expect(main.getByText('Y. Rodríguez L. · Abreus, Cienfuegos')).toBeVisible();
    await main.getByRole('button', { name: 'Sí, continuar' }).click();

    // 2. Servicios: la recarga llega marcada; añade un módulo.
    await expect(main.getByRole('group', { name: 'Recarga de 10 kg' })).toContainText('1');
    await expect(
      main.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' }),
    ).toBeDisabled();
    await main.getByRole('button', { name: 'Añadir uno de Módulo de instalación' }).click();
    await main.getByRole('button', { name: 'Continuar' }).click();

    // 3. Punto: el último elegido viene marcado.
    await expect(main.getByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked();
    await main.getByRole('button', { name: 'Continuar' }).click();

    // 4. Pagador y Pagar: crea el pedido y pasa por la pasarela (falsa con la API; directa en modo simulado).
    await main.getByRole('textbox', { name: /Nombre/ }).fill('Lucía Rodríguez');
    await main.getByRole('textbox', { name: /Correo/ }).fill('lucia@example.com');
    await main.getByRole('combobox', { name: /País/ }).selectOption('ES');
    await main.getByRole('checkbox', { name: /condiciones de venta/ }).check();

    await main.getByRole('button', { name: /Pagar 59/ }).click();
    const approve = page.getByRole('button', { name: 'Aprobar el pago' });
    const paid = page.getByRole('heading', { level: 1, name: 'Pago recibido' });
    await expect(approve.or(paid)).toBeVisible();
    if (await approve.isVisible()) {
      await approve.click();
    }
    await expect(paid).toBeVisible();
  });

  test('un contrato suspendido no puede comprar', async ({ page }) => {
    await page.goto('/buy');
    await page.getByRole('button', { name: /CG-2027-000104-1/ }).click();

    await expect(page.getByText('Este contrato no está activo')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Sí, continuar' })).toHaveCount(0);
  });
});
