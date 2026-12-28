export interface ClientSummary {
  id: string;
  name: string;
}

export interface HoldingInput {
  instrumentId: string;
  quantity: number;
}

export interface ClientInput {
  name: string;
  holdings: HoldingInput[];
}

export interface ClientDetails extends ClientInput {
  id: string;
}

export interface Template {
  id: string;
  name: string;
}
