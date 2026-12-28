import { readFileSync } from 'node:fs';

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

    // Para recargar hay que tener cilindros: al elegir el punto, pide entrar, y vuelve con la recarga marcada.
    await main
      .getByRole('combobox', { name: /En qué municipio/ })
      .selectOption({ label: 'Abreus (Cienfuegos)' });
    await main.getByRole('link', { name: 'Inicia sesión' }).click();
    await signIn(page);
    await expect(page).toHaveURL(/\/buy\?product=recarga-10kg$/);

    // 1. Dónde se recoge y qué: la recarga llega marcada; añade un módulo.
    await main
      .getByRole('combobox', { name: /En qué municipio/ })
      .selectOption({ label: 'Abreus (Cienfuegos)' });
    await expect(main.getByRole('radio', { name: /COMGAS Abreus/ })).toBeChecked();
    await expect(main.getByRole('group', { name: 'Recarga de 10 kg' })).toContainText('1');
    await main.getByRole('button', { name: 'Añadir uno de Módulo de instalación' }).click();
    await main.getByRole('button', { name: 'Continuar' }).click();

    // 2. Quién lo recoge.
    await main.getByRole('radio', { name: /Yamila Rodríguez López/ }).check();
    await main.getByRole('button', { name: 'Continuar' }).click();

    // 3. Quién paga, con los datos de la cuenta, y una sola casilla.
    await expect(main.getByRole('textbox', { name: /Correo/ })).toHaveValue('cliente@example.com');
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

    // Enviárselo a quien recoge: el mensaje por WhatsApp y la imagen del QR, en PNG.
    await expect(
      main.getByRole('link', { name: /Enviar por WhatsApp a Yamila Rodríguez López/ }),
    ).toHaveAttribute('href', /^https:\/\/wa\.me\/53\d{8}\?text=/);
    const download = page.waitForEvent('download');
    await main.getByRole('button', { name: 'Descargar la imagen del QR' }).click();
    const image = readFileSync(await (await download).path());
    expect(image.subarray(1, 4).toString()).toBe('PNG');
    expect(image.length).toBeGreaterThan(1500);

    await expect(main.getByRole('button', { name: /Pagar/ })).toHaveCount(0);
  });

  test('portada → repetir la última compra', async ({ page }) => {
    await loginAsCustomer(page, '/');
    await page.getByRole('main').getByRole('link', { name: 'Repetir mi última compra' }).click();
    await expect(
      page.getByRole('main').getByRole('button', { name: /^(Continuar|Pagar .*)$/ }),
    ).toBeEnabled();
  });

  test('mis pedidos → repetir un pedido', async ({ page }) => {
    await loginAsCustomer(page, '/account/my-orders');
    const main = page.getByRole('main');
    // Contra la API, el que está listo para recoger; simulado, uno entregado, en el historial.
    await expect(main.getByRole('tab', { name: /Pedidos pendientes/ })).toBeVisible();
    const order = main.getByRole('listitem').filter({ hasText: /Entregado|Listo para recoger/ });
    if ((await order.count()) === 0) {
      await main.getByRole('tab', { name: /Historial de pedidos/ }).click();
    }
    await order.getByRole('link').first().click();
    const cells = main.getByRole('row').nth(1).getByRole('cell');
    const product = await cells.nth(0).innerText();
    await main.getByRole('link', { name: /Repetir el pedido/ }).click();

    // Si todo sigue igual, directo a pagar; si no, empieza por los productos. En los dos casos, ya puestos.
    await expect(main.getByRole('region', { name: /qué necesitas/ })).toContainText(product);
    await expect(main.getByRole('button', { name: /^(Continuar|Pagar .*)$/ })).toBeEnabled();
  });
});
