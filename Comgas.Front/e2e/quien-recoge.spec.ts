import { expect, test } from '@playwright/test';

import { loginAsCustomer, signIn } from './sesion';

/** Once dígitos distintos en cada ejecución: contra la API, la lista se conserva. */
const newNationalId = () => `${Date.now()}`.slice(-11);

test.describe('quién recoge', () => {
  test('se empieza sin cuenta y se pide al decir quién recoge, sin hablar de contratos', async ({
    page,
  }) => {
    await page.goto('/');
    const main = page.getByRole('main');
    await main.getByRole('link', { name: 'Comprar gas' }).first().click();
    await expect(page).toHaveURL(/\/buy$/);
    await main.getByRole('button', { name: 'Añadir uno de Módulo de instalación' }).click();
    await main.getByRole('button', { name: 'Continuar' }).click();
    await main
      .getByRole('combobox', { name: /En qué municipio/ })
      .selectOption({ label: 'Cruces (Cienfuegos)' });
    await expect(main.getByRole('radio', { name: /COMGAS Cruces/ })).toBeChecked();

    // Con la cuenta sigue en el mismo paso, con lo que había elegido.
    await main.getByRole('link', { name: 'Iniciar sesión' }).click();
    await signIn(page);
    await expect(page).toHaveURL(/\/buy$/);
    await expect(main.getByRole('region', { name: /Qué necesitas/ })).toContainText(
      'Módulo de instalación × 1',
    );
    await expect(main.getByRole('radio', { name: /COMGAS Cruces/ })).toBeChecked();
    await main.getByRole('radio', { name: /Otra persona/ }).check();
    await main.getByRole('textbox', { name: /Nombre y apellidos/ }).fill('Elena Suárez Mora');
    await main.getByRole('textbox', { name: /Carné de identidad/ }).fill(newNationalId());
    await main.getByRole('textbox', { name: /Teléfono/ }).fill('+53 5 123 4567');
    await main.getByRole('button', { name: 'Continuar' }).click();

    await expect(main.getByRole('region', { name: /Dónde y quién/ })).toContainText(
      'COMGAS Cruces · Recoge Elena Suárez Mora',
    );
    await expect(main.getByRole('button', { name: /Pagar 20/ })).toBeVisible();
    await expect(main).not.toContainText(/CG-\d{4}/);
  });

  test('la lista de la cuenta: añadir, editar y borrar', async ({ page }) => {
    await loginAsCustomer(page, '/account/contacts');
    const main = page.getByRole('main');
    const name = `Pedro Prueba ${newNationalId().replace(/\d/g, (digit) => 'abcdefghij'[+digit])}`;

    await main.getByRole('button', { name: 'Añadir a una persona' }).click();
    await main.getByRole('textbox', { name: /Nombre y apellidos/ }).fill(name);
    await main.getByRole('textbox', { name: /Carné de identidad/ }).fill(newNationalId());
    await main.getByRole('textbox', { name: /Teléfono/ }).fill('+53 5 123 4567');
    await main.getByRole('button', { name: 'Guardar' }).click();

    const card = main.getByRole('listitem').filter({ hasText: name });
    await expect(card).toContainText('+5351234567');
    await card.getByRole('button', { name: /Editar/ }).click();
    await card.getByRole('textbox', { name: /Teléfono/ }).fill('+53 5 765 4321');
    await card.getByRole('button', { name: 'Guardar' }).click();
    await expect(card).toContainText('+5357654321');

    await card.getByRole('button', { name: /Borrar/ }).click();
    await card.getByRole('button', { name: 'Sí, borrar' }).click();
    await expect(card).toHaveCount(0);
  });

  test('los enlaces antiguos siguen sirviendo', async ({ page }) => {
    await loginAsCustomer(page, '/account/contacts');
    await page.goto('/account/contracts');
    await expect(page).toHaveURL(/\/account\/contacts$/);
    await page.goto('/contract?product=recarga-10kg');
    await expect(page).toHaveURL(/\/buy\?product=recarga-10kg$/);
    await expect(
      page.getByRole('main').getByRole('group', { name: 'Recarga de 10 kg' }),
    ).toContainText('1');
  });
});
