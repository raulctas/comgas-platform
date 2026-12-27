import styles from './safety.module.css';

interface SafetyImageProps {
  src: string;
  alt: string;
}

/** Ilustración de la guía; todas miden 640 × 360. */
export const SafetyImage = ({ src, alt }: SafetyImageProps) => (
  <img className={styles.image} src={src} width={640} height={360} loading="lazy" alt={alt} />
);
