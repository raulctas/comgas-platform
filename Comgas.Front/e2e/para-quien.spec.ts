import { expect, Page, test } from '@playwright/test';

import { loginAsCustomer, signIn } from './sesion';

const fillPerson = async (page: Page, name: string, province: string, municipality: string) => {
  await page.getByRole('textbox', { name: /Nombre y apellidos/ }).fill(name);
  await page.getByRole('textbox', { name: /Carné de identidad/ }).fill('85010112345');
  await page.getByRole('textbox', { name: /Teléfono/ }).fill('+53 5 123 4567');
  await page.getByRole('textbox', { name: /Correo electrónico/ }).fill('elena@example.com');
  await page.getByRole('combobox', { name: /Provincia/ }).selectOption({ label: province });
  await page.getByRole('combobox', { name: /Municipio/ }).selectOption({ label: municipality });
  await page.getByRole('textbox', { name: /Dirección/ }).fill('Calle Martí 12');
  await page.getByRole('checkbox', { name: /condiciones del contrato/ }).check();
  await page.getByRole('checkbox', { name: /política de privacidad/ }).check();
};

test.describe('comprar para alguien nuevo', () => {
  test('una familia: sus datos se dan dentro de la compra', async ({ page }) => {
    await page.goto('/');
    const main = page.getByRole('main');
    await main.getByRole('link', { name: 'Comprar gas' }).first().click();
    await expect(page).toHaveURL(/\/buy$/);
    await main.getByRole('link', { name: 'Iniciar sesión' }).click();
    await signIn(page);
    await expect(page).toHaveURL(/\/buy$/);

    await main.getByRole('radio', { name: /Otra persona o negocio/ }).check();
    await fillPerson(page, 'Elena Suárez Mora', 'Cienfuegos', 'Cruces');
    await expect(main.getByText(/En Cruces hay 2 puntos de entrega/)).toBeVisible();
    await main.getByRole('button', { name: 'Continuar' }).click();

    // Sigue la compra para esa persona, sin hablar de contratos.
    await expect(main.getByRole('region', { name: /Para quién es/ })).toContainText(
      'Elena Suárez Mora · Cruces',
    );
    await main.getByRole('button', { name: 'Añadir uno de Cilindro nuevo con gas' }).click();
    await main.getByRole('button', { name: 'Continuar' }).click();
    await expect(main.getByRole('radio', { name: /COMGAS Cruces/ })).toBeVisible();
  });

  test('un negocio, con sus datos obligatorios; el enlace antiguo a contratar sirve', async ({
    page,
  }) => {
    await loginAsCustomer(page);
    await page.goto('/contract?product=cilindro-nuevo-10kg');
    await expect(page).toHaveURL(/\/buy\?product=cilindro-nuevo-10kg$/);
    const main = page.getByRole('main');
    await main.getByRole('radio', { name: /Otra persona o negocio/ }).check();
    await main.getByText('Negocio', { exact: true }).click();
    await fillPerson(page, 'Elena Suárez Mora', 'La Habana', 'Boyeros');
    await main.getByRole('button', { name: 'Continuar' }).click();

    // Sin tipo, nombre ni NIT no se guarda.
    await expect(main.getByText('Este campo es obligatorio.')).toHaveCount(3);
    await main.getByRole('combobox', { name: /Tipo de negocio/ }).selectOption({ label: 'Hostal' });
    await main.getByRole('textbox', { name: /Nombre del negocio/ }).fill('Hostal El Faro');
    await main.getByRole('textbox', { name: /NIT/ }).fill('01234567890');
    await main.getByRole('button', { name: 'Continuar' }).click();

    await expect(main.getByRole('region', { name: /Para quién es/ })).toContainText(
      'Hostal El Faro · Boyeros',
    );
    await expect(main.getByRole('group', { name: 'Cilindro nuevo con gas' })).toContainText('1');
  });
});
