import { expect, test } from '@playwright/test';

import { loginAsCustomer, signIn } from './sesion';

test.describe('compra', () => {
  test('portada → producto → comprar, pagar y ver el pedido', async ({ page }) => {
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

    // Sin sesión pide entrar, y después vuelve a la compra con la recarga marcada.
    await expect(main.getByText('Crea tu cuenta o inicia sesión para comprar')).toBeVisible();
    await main.getByRole('link', { name: 'Iniciar sesión' }).click();
    await signIn(page);
    await expect(page).toHaveURL(/\/buy\?product=recarga-10kg$/);

    // 1. Una persona de la cuenta con 2 cilindros.
    await main.getByRole('radio', { name: /Yamila Rodríguez López/ }).check();
    await expect(main.getByText('Familia · 2 cilindros propios')).toBeVisible();
    await main.getByRole('button', { name: 'Continuar' }).click();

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

    // 4. Pagador (con los datos de la cuenta), quién recoge y Pagar.
    await expect(main.getByRole('textbox', { name: /Correo/ })).toHaveValue('cliente@example.com');
    await expect(main.getByRole('radio', { name: /Quien recibe el gas/ })).toBeChecked();
    await expect(main.getByRole('combobox', { name: /País/ })).toHaveValue('ES');
    await main.getByRole('checkbox', { name: /condiciones de venta/ }).check();

    // Un pago rechazado deja el pedido guardado: se reintenta desde él.
    await main.getByRole('button', { name: /Pagar 59/ }).click();
    await page.getByRole('button', { name: 'Rechazar el pago' }).click();
    await expect(main.getByText('El pago no se completó')).toBeVisible();
    await main.getByRole('button', { name: /Pagar 59/ }).click();
    await page.getByRole('button', { name: 'Aprobar el pago' }).click();

    await expect(main.getByText('Pago recibido')).toBeVisible();
    await expect(main.getByRole('img', { name: /Código QR para recoger/ })).toBeVisible();
    await expect(main.getByRole('button', { name: /Pagar/ })).toHaveCount(0);
  });

  test('para quien tiene el servicio suspendido no se puede comprar', async ({ page }) => {
    await loginAsCustomer(page);
    await page.getByRole('radio', { name: /Rosa Gómez Pérez/ }).check();

    await expect(page.getByText('Ahora no se puede comprar para esta persona')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Continuar' })).toHaveCount(0);
  });

  test('mis pedidos → repetir un pedido', async ({ page }) => {
    await loginAsCustomer(page, '/account/my-orders');
    const main = page.getByRole('main');
    // Simulado, uno entregado; contra la API, el que está listo para recoger.
    await main
      .getByRole('listitem')
      .filter({ hasText: /Entregado|Listo para recoger/ })
      .getByRole('link')
      .first()
      .click();
    const cells = main.getByRole('row').nth(1).getByRole('cell');
    const product = await cells.nth(0).innerText();
    const quantity = await cells.nth(1).innerText();
    await main.getByRole('link', { name: /Repetir pedido/ }).click();

    await expect(main.getByRole('group', { name: product })).toContainText(quantity);
    await expect(main.getByRole('button', { name: 'Continuar' })).toBeEnabled();
  });
});
