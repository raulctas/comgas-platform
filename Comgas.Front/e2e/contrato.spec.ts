import { expect, Page, test } from '@playwright/test';

import { loginAsCustomer, signIn } from './sesion';

const fillHolder = async (page: Page) => {
  await page.getByRole('textbox', { name: /Nombre y apellidos/ }).fill('María Pérez García');
  await page.getByRole('textbox', { name: /Carné de identidad/ }).fill('85010112345');
  await page.getByRole('textbox', { name: /Teléfono/ }).fill('+53 5 123 4567');
  await page.getByRole('textbox', { name: /Correo electrónico/ }).fill('maria@example.com');
};

const fillAddress = async (page: Page, province: string, municipality: string) => {
  await page.getByRole('combobox', { name: /Provincia/ }).selectOption({ label: province });
  await page.getByRole('combobox', { name: /Municipio/ }).selectOption({ label: municipality });
  await page.getByRole('textbox', { name: /Dirección/ }).fill('Calle Martí 12');
};

const acceptAndSubmit = async (page: Page) => {
  await page.getByRole('checkbox', { name: /condiciones del contrato/ }).check();
  await page.getByRole('checkbox', { name: /política de privacidad/ }).check();
  await page.getByRole('button', { name: 'Crear mi contrato' }).click();
};

test.describe('contratar', () => {
  test('como familia', async ({ page }) => {
    await page.goto('/');
    await page.getByRole('link', { name: 'Contratarme' }).first().click();
    await expect(page).toHaveURL(/\/contract$/);

    // Sin sesión pide la cuenta, y después vuelve al contrato.
    await page.getByRole('main').getByRole('link', { name: 'Iniciar sesión' }).click();
    await signIn(page);
    await expect(page).toHaveURL(/\/contract$/);

    await fillHolder(page);
    await fillAddress(page, 'Cienfuegos', 'Cruces');
    await expect(page.getByText(/En Cruces hay 2 puntos de entrega/)).toBeVisible();
    await acceptAndSubmit(page);

    await expect(page).toHaveURL(/\/contract\/created$/);
    await expect(
      page.getByRole('heading', { level: 1, name: 'Tu contrato está listo' }),
    ).toBeVisible();
    await expect(page.getByText(/^CG-\d{4}-\d{6}-\d$/)).toBeVisible();
    await expect(page.getByText('M. Pérez G.')).toBeVisible();
  });

  test('como negocio, con los datos del negocio obligatorios', async ({ page }) => {
    await loginAsCustomer(page, '/contract');
    await page.getByText('Negocio', { exact: true }).click();

    await fillHolder(page);
    await fillAddress(page, 'La Habana', 'Boyeros');
    await expect(page.getByText(/En Boyeros hay 1 punto de entrega/)).toBeVisible();
    await acceptAndSubmit(page);

    // Sin tipo, nombre ni NIT no se crea.
    await expect(page.getByText('Este campo es obligatorio.')).toHaveCount(3);
    await page.getByRole('combobox', { name: /Tipo de negocio/ }).selectOption({ label: 'Hostal' });
    await page.getByRole('textbox', { name: /Nombre del negocio/ }).fill('Hostal La Ceiba');
    await page.getByRole('textbox', { name: /NIT/ }).fill('01234567890');
    await page.getByRole('button', { name: 'Crear mi contrato' }).click();

    await expect(
      page.getByRole('heading', { level: 1, name: 'Tu contrato está listo' }),
    ).toBeVisible();
    await expect(page.getByText('Boyeros', { exact: true })).toBeVisible();
  });
});
