/** Contact: una consulta de la página de contacto. */
export const COMPLAINT_TYPES = ['Contact', 'Complaint', 'Suggestion'] as const;
export type ComplaintType = (typeof COMPLAINT_TYPES)[number];

export const COMPLAINT_STATUSES = ['Open', 'Answered'] as const;
export type ComplaintStatus = (typeof COMPLAINT_STATUSES)[number];

/** Una consulta, queja o sugerencia, en el panel. */
export interface Complaint {
  id: string;
  trackingCode: string;
  type: ComplaintType;
  status: ComplaintStatus;
  /** null si no es sobre un punto. */
  pointName: string | null;
  /** El que escribió quien la envía; hasOrder, si es de un pedido. */
  reservationCode: string | null;
  hasOrder: boolean;
  message: string;
  senderName: string;
  senderEmail: string;
  createdAt: string;
  answeredAt: string | null;
  answeredByName: string | null;
}

/** Cuántas ha tenido un punto; sin punto, las que no son sobre ninguno. */
export interface PointComplaints {
  pointId: string | null;
  pointName: string | null;
  complaints: number;
  suggestions: number;
  /** Sin responder. */
  open: number;
}
