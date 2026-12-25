const SIZE = 720;
const MARGIN = 40;

/** El QR (SVG en una URL data:) como imagen PNG: WhatsApp no admite SVG. */
export const toPngFile = async (svgUrl: string, fileName: string): Promise<File> => {
  const image = new Image();
  image.src = svgUrl;
  await image.decode();
  const canvas = document.createElement('canvas');
  canvas.width = SIZE;
  canvas.height = SIZE;
  const context = canvas.getContext('2d')!;
  context.fillStyle = '#fff';
  context.fillRect(0, 0, SIZE, SIZE);
  context.imageSmoothingEnabled = false;
  context.drawImage(image, MARGIN, MARGIN, SIZE - 2 * MARGIN, SIZE - 2 * MARGIN);
  const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/png'));
  if (!blob) {
    throw new Error('No se ha podido crear la imagen del QR.');
  }
  return new File([blob], fileName, { type: 'image/png' });
};
