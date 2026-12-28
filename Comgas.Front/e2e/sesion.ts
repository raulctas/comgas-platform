import { expect, type Page } from '@playwright/test';

/** Cliente de ejemplo: existe en los datos simulados y en la base de datos de desarrollo. */
export const DEMO_CUSTOMER = { email: 'cliente@example.com', password: 'Comgas-demo-2027' };

/** Entra con el cliente de ejemplo desde la página de acceso y vuelve a `next`. */
export const loginAsCustomer = async (page: Page, next = '/buy') => {
  await page.goto(`/login?next=${encodeURIComponent(next)}`);
  await signIn(page);
  await expect(page).toHaveURL(new RegExp(`${next.replace(/[?]/g, '\\?')}$`));
};

/** Rellena el formulario de acceso con el cliente de ejemplo. */
export const signIn = async (page: Page) => {
  const main = page.getByRole('main');
  await main.getByRole('textbox', { name: 'Correo electrónico' }).fill(DEMO_CUSTOMER.email);
  await main.getByRole('textbox', { name: 'Contraseña', exact: true }).fill(DEMO_CUSTOMER.password);
  await main.getByRole('button', { name: 'Iniciar sesión' }).click();
};
