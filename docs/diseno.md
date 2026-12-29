# Diseño de Energy Comgas

Resumen de la definición de diseño aprobada el 25 de diciembre de 2026. Los colores, tamaños y
espacios están en `Comgas.Front/src/styles/design-tokens.css`.

## Nombre

- **Visible:** Energy Comgas, sin «&».
- **Razón social:** ENERGY & COMGAS SRL. Solo en facturas, textos legales y el pie de los correos.
- **Corto:** Comgas, solo donde el completo no cabe (bajo el icono del teléfono).

## Logo

| Archivo                                                               | Uso                                            |
| --------------------------------------------------------------------- | ---------------------------------------------- |
| `Comgas.Front/src/assets/brand/logo-header.svg`                       | Cabecera y pie, sobre azul                     |
| `Comgas.Front/src/assets/brand/logo-symbol.svg`                       | Solo símbolo, sobre azul: cabecera en el móvil |
| `Comgas.Front/src/assets/brand/logo-color.svg`                        | Fondos claros                                  |
| `Comgas.Front/public/logo-email.png`                                  | Correos, sobre blanco                          |
| `Comgas.Front/public/favicon.*`, `apple-touch-icon.png`, `icon-*.png` | Pestaña y teléfono                             |
| `Comgas.Front/public/og-image.png`                                    | Vista previa al compartir un enlace            |

- Alrededor, libre al menos un cuarto de la altura del símbolo. Mínimo: 32 px de alto; el símbolo, 24 px.
- No se estira, gira ni cambia de color, ni lleva sombras, degradados o lemas pegados.
- El nombre no se escribe con otra letra para imitarlo: se usa siempre el archivo.
- La llama del logo es naranja. En las guías de seguridad, la del fogón se dibuja azul.

## Estilo

- El azul manda y el naranja señala lo importante. Nunca texto blanco sobre naranja ni naranja sobre blanco.
- Una sola acción principal por pantalla: botón naranja con texto azul. Las demás, con borde; sin borde, solo
  «Cancelar» y volver; rojo, confirmar lo que no se puede deshacer (eliminar, cancelar un pedido).
- Los botones se llaman igual en todas partes: Editar, Guardar, Cancelar, Confirmar, Eliminar, Añadir…
- El color de un estado va siempre con un texto o un icono.
- Títulos en Space Grotesk y lo demás en Inter. Nada de menos de 12 px.
- Iconos de Lucide con trazo de 2 px. Ilustraciones planas, sin degradados ni brillos.

## Páginas de la cuenta y del panel

Las del cliente, el gestor, la gerencia comercial y el administrador se montan con las mismas piezas, que
están en `Comgas.Front/src/components/panel`. Lo que cambia entre roles es qué ven y qué pueden hacer.

- **Página** (`PanelPage`): volver, si es una ficha; título con su estado; botón principal a la derecha;
  explicación de una o dos frases.
- **Filtros** (`PanelFilters`): primero el buscador y después las listas, en este orden: estado, punto o
  provincia y fechas (`DateRangeFields`, de inicio y de fin). Se guardan en la dirección de la página, para poder volver atrás.
- **Listado** (`PanelCount` y `PanelItem`): cuántos hay y una tarjeta por elemento, con el nombre, los datos,
  el estado a la derecha y debajo los botones. Todos con borde, salvo el principal si lo hay.
- **Pedidos** (`OrderCard`): la misma tarjeta para el cliente y el equipo. Arriba, una franja con sus datos, siempre
  en el mismo orden; debajo, el estado, los productos y las acciones. La ficha lleva lo principal a la izquierda y
  el punto y los datos, a la derecha.
- **Sin resultados** (`PanelEmpty`): si es por los filtros, con el botón «Quitar los filtros».
- **Estado** (`Badge`): verde, en marcha o terminado bien; azul, en curso; amarillo, falta algo; rojo,
  problema; gris, cerrado; borde discontinuo, de prueba.
- **Bloque** (`PanelSection`), **cifras** (`PanelStats`), **historial** (`PanelLog`) y **tablas**
  (`panelStyles.table`): los mismos en las fichas, el inicio y las estadísticas.

## Cómo hablamos

- La misma acción se llama igual en todas partes: «Añadir», «Editar», «Guardar», «Cancelar», «Eliminar».
- Un error dice qué ha fallado y qué hacer: «No hemos podido guardar. Inténtalo de nuevo.».
- De tú, con frases cortas y palabras de todos los días.
- El precio, claro y con su moneda: «39 US$».
- Decimos qué pasa después: «Está listo en un máximo de 72 horas desde el pago».
- «Gas licuado» mejor que «GLP» con los clientes.

## Imágenes de los productos

En `Comgas.Front/src/assets/products`: 1200 × 900 px y 600 × 450 px, WebP con fondo transparente. Son
imágenes creadas en 3D, hasta tener fotos reales.

## Ilustraciones de seguridad

En `Comgas.Front/src/assets/safety`: SVG de 640 × 360 px. Una por tarjeta del resumen y otra para la
prueba del agua con jabón. Lo que muestran se describe en el texto alternativo, en los dos idiomas.
