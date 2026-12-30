import { ArrowRight, MapPinOff, ShoppingCart } from 'lucide-react';

import { Alert } from 'components/alert';
import { Button, ButtonLink } from 'components/button';
import { Card } from 'components/card';
import { CheckboxField } from 'components/checkbox-field';
import { EmptyState } from 'components/empty-state';
import { SelectField } from 'components/select-field';
import { Spinner } from 'components/spinner';
import { TextareaField } from 'components/textarea-field';
import { PasswordField } from 'components/password-field';
import { TextField } from 'components/text-field';
import { usePageTitle } from 'hooks/use-page-title';

import styles from './design-system.module.css';

const COLORS = [
  'primary',
  'primary-hover',
  'accent',
  'accent-text',
  'secondary',
  'text-muted',
  'surface-alt',
  'surface-muted',
  'border-control',
  'success',
  'warning',
  'error',
];

const PROVINCES = [
  { value: 'cfg', label: 'Cienfuegos' },
  { value: 'ssp', label: 'Sancti Spíritus' },
  { value: 'hab', label: 'La Habana' },
];

/**
 * Muestra del sistema de diseño (F1-03). Solo existe en desarrollo
 * (`yarn dev` → /design-system); los textos son de ejemplo.
 */
export const DesignSystem = () => {
  usePageTitle('Sistema de diseño');

  return (
    <main className={styles.page}>
      <header className={styles.section}>
        <h1>Sistema de diseño</h1>
        <p className={styles.lead}>
          Tokens y componentes base de Comgas. Paleta provisional tomada del logotipo y de los
          bocetos.
        </p>
      </header>

      <section className={styles.section}>
        <h2>Color</h2>
        <ul className={styles.swatches}>
          {COLORS.map((name) => (
            <li key={name} className={styles.swatch}>
              <span className={styles.chip} style={{ backgroundColor: `var(--color-${name})` }} />
              <code>--color-{name}</code>
            </li>
          ))}
        </ul>
      </section>

      <section className={styles.section}>
        <h2>Tipografía</h2>
        <h1>Título 1 · Gas licuado en Cuba</h1>
        <h2>Título 2 · Nuestros servicios</h2>
        <h3>Título 3 · Recarga de 10 kg</h3>
        <p>
          Texto normal en Inter. Contrátate en línea, elige tu punto de entrega y recoge tu cilindro
          presentando el código QR.
        </p>
        <p className={styles.muted}>Texto secundario para ayudas y fechas.</p>
      </section>

      <section className={styles.section}>
        <h2>Botones</h2>
        <div className={styles.row}>
          <Button iconStart={<ShoppingCart />}>Comprar</Button>
          <Button variant="outline">Ver servicios</Button>
          <Button variant="ghost">Cancelar</Button>
          <Button variant="danger">Cancelar pedido</Button>
        </div>
        <div className={styles.row}>
          <Button size="lg" iconEnd={<ArrowRight />}>
            Continuar
          </Button>
          <Button size="lg" isLoading>
            Enviando
          </Button>
          <Button size="lg" disabled>
            Pagar (próximamente)
          </Button>
          <ButtonLink to="/" variant="outline">
            Enlace con aspecto de botón
          </ButtonLink>
        </div>
      </section>

      <section className={styles.section}>
        <h2>Formularios</h2>
        <form className={styles.form} onSubmit={(event) => event.preventDefault()}>
          <TextField label="Nombre completo" required autoComplete="name" />
          <TextField
            label="Carné de identidad"
            hint="11 dígitos, sin espacios"
            inputMode="numeric"
          />
          <TextField label="Correo electrónico" type="email" error="Escribe un correo válido" />
          <PasswordField label="Contraseña" autoComplete="new-password" />
          <SelectField
            label="Provincia"
            placeholder="Elige una provincia"
            options={PROVINCES}
            required
          />
          <TextareaField label="Mensaje" hint="Máximo 2000 caracteres" />
          <CheckboxField label="He leído y acepto las condiciones del servicio" />
          <CheckboxField
            label="Acepto la política de privacidad"
            error="Tienes que aceptarla para seguir"
          />
          <TextField label="Campo desactivado" disabled defaultValue="No editable" />
        </form>
      </section>

      <section className={styles.section}>
        <h2>Avisos</h2>
        <Alert variant="info" title="Versión de demostración">
          Esta web todavía no vende: el pago en línea estará disponible próximamente.
        </Alert>
        <Alert variant="success" title="Contrato creado" />
        <Alert variant="warning">Tu municipio no tiene puntos de entrega todavía.</Alert>
        <Alert variant="error" title="No se pudo enviar el formulario">
          Revisa los campos marcados.
        </Alert>
      </section>

      <section className={styles.section}>
        <h2>Tarjetas</h2>
        <ul className={styles.cards}>
          <Card as="li" interactive>
            <h3>Cilindro nuevo</h3>
            <p className={styles.muted}>Cilindro de 10 kg lleno, que pasa a ser tuyo.</p>
            <p className={styles.price}>105 USD</p>
          </Card>
          <Card as="li" tone="highlight">
            <h3>Recarga</h3>
            <p className={styles.muted}>Cambias tu cilindro vacío por uno lleno.</p>
            <p className={styles.price}>39 USD</p>
          </Card>
          <Card as="li" tone="muted">
            <h3>Módulo de instalación</h3>
            <p className={styles.muted}>Para conectar tu cilindro de forma segura.</p>
            <p className={styles.price}>20 USD</p>
          </Card>
        </ul>
      </section>

      <section className={styles.section}>
        <h2>Estado vacío y carga</h2>
        <EmptyState
          icon={<MapPinOff />}
          title="Sin puntos de entrega"
          text="Todavía no hay puntos en este municipio. Te mostramos los de tu provincia."
          action={<Button variant="outline">Ver puntos de la provincia</Button>}
        />
        <div className={styles.row}>
          <Spinner size="sm" label="Cargando" />
          <Spinner label="Cargando" />
          <Spinner size="lg" label="Cargando" />
        </div>
      </section>
    </main>
  );
};
