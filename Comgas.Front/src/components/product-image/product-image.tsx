import { useTranslation } from 'react-i18next';

import type { ProductType } from 'interfaces/catalog';

import styles from './product-image.module.css';

const NAVY = '#1B2A4A';
const ORANGE = '#F28C28';
const MUTED = '#5A6880';
/** Rótulo del cilindro: es un dibujo, no un texto de la web, y no se traduce. */
const CYLINDER_LABEL = '10 kg';

/** Cuerpo del cilindro, compartido por el cilindro nuevo y la recarga. */
const CylinderShape = ({ x = 0 }: { x?: number }) => (
  <g transform={`translate(${x} 0)`}>
    <rect x="98" y="46" width="44" height="18" rx="6" fill={NAVY} />
    <rect x="111" y="36" width="18" height="14" rx="4" fill={MUTED} />
    <path
      d="M80 86c0-13 11-24 24-24h32c13 0 24 11 24 24v122c0 9-7 16-16 16h-48c-9 0-16-7-16-16V86Z"
      fill={NAVY}
    />
    <rect x="80" y="112" width="80" height="34" fill={ORANGE} />
    <text
      x="120"
      y="135"
      textAnchor="middle"
      fontFamily="Space Grotesk, sans-serif"
      fontWeight="700"
      fontSize="18"
      fill={NAVY}
    >
      {CYLINDER_LABEL}
    </text>
  </g>
);

const ILLUSTRATIONS: Record<ProductType, () => JSX.Element> = {
  newCylinder: () => (
    <>
      <CylinderShape />
      <g transform="translate(160 54)">
        <circle r="26" fill={ORANGE} />
        <path
          d="M-10 0l7 7 13-14"
          stroke={NAVY}
          strokeWidth="5"
          fill="none"
          strokeLinecap="round"
        />
      </g>
    </>
  ),
  refill: () => (
    <>
      <CylinderShape />
      <g fill="none" stroke={ORANGE} strokeWidth="7" strokeLinecap="round">
        <path d="M186 110a44 44 0 0 1 0 64" />
        <path d="M54 174a44 44 0 0 1 0-64" />
      </g>
      <path
        d="M178 172l8 6 6-9"
        stroke={ORANGE}
        strokeWidth="6"
        fill="none"
        strokeLinecap="round"
      />
      <path
        d="M62 112l-8-6-6 9"
        stroke={ORANGE}
        strokeWidth="6"
        fill="none"
        strokeLinecap="round"
      />
    </>
  ),
  installationModule: () => (
    <>
      <rect x="62" y="96" width="56" height="56" rx="28" fill={NAVY} />
      <circle cx="90" cy="124" r="14" fill="#FFFFFF" />
      <path d="M90 124l8-8" stroke={NAVY} strokeWidth="4" strokeLinecap="round" />
      <rect x="116" y="116" width="26" height="16" rx="4" fill={MUTED} />
      <path
        d="M142 124c40 0 40 70 0 70h-20"
        stroke={ORANGE}
        strokeWidth="10"
        fill="none"
        strokeLinecap="round"
      />
      <rect x="96" y="184" width="28" height="20" rx="5" fill={NAVY} />
    </>
  ),
};

interface ProductImageProps {
  type: ProductType;
}

/**
 * Imagen provisional de cada servicio (ilustración propia) hasta tener las fotos del
 * cliente. Lleva la marca "Imagen ilustrativa" para no confundirla con una foto real.
 */
export const ProductImage = ({ type }: ProductImageProps) => {
  const { t } = useTranslation();
  const Illustration = ILLUSTRATIONS[type];

  return (
    <figure className={styles.figure}>
      <svg viewBox="0 0 240 240" aria-hidden="true" focusable="false" className={styles.svg}>
        <circle cx="120" cy="130" r="104" fill="#E8F4FB" />
        <ellipse cx="120" cy="228" rx="64" ry="8" fill={NAVY} opacity="0.1" />
        <Illustration />
      </svg>
      <figcaption className={styles.caption}>{t('products.illustrativeImage')}</figcaption>
    </figure>
  );
};
