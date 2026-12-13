export interface Part {
  id: string;
  name: string;
  assembly: string;
  material: string;
  supplier: string;
  region: string;
  unitPrice: number;
  quantity: number;
  shippingCarrier: string;
  shippingCost: number;
  currency: string;
  leadTimeDays: number;
  connectedTo: string[];
  tickets: string[];
}

export type Role = "user" | "assistant";

export interface ChatMessage {
  role: Role;
  content: string;
  toolsUsed?: string[];
}

export interface ChatApiResponse {
  reply: string;
  toolsUsed: string[];
}
