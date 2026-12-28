import { httpResource } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { AttributionReport, ClientSummary, Explanation, PriceInfo } from './portfolio.models';

export interface ReportSelection {
  clientId: string;
  month: string;
}

/** Each method returns a resource that reloads when the selection changes, so call them from an injection context. */
@Injectable({ providedIn: 'root' })
export class PortfolioApi {
  clients() {
    return httpResource<ClientSummary[]>(() => '/api/clients');
  }

  months() {
    return httpResource<string[]>(() => '/api/months');
  }

  prices() {
    return httpResource<PriceInfo>(() => '/api/prices');
  }

  attribution(selection: () => ReportSelection | undefined) {
    return httpResource<AttributionReport>(() => request('attribution', selection()));
  }

  explanation(selection: () => ReportSelection | undefined) {
    return httpResource<Explanation>(() => request('explanation', selection()));
  }
}

function request(kind: string, selection: ReportSelection | undefined) {
  return (
    selection && {
      url: `/api/clients/${encodeURIComponent(selection.clientId)}/${kind}`,
      params: { month: selection.month },
    }
  );
}
