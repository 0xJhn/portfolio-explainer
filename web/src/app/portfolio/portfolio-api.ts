import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  AttributionReport,
  ClientDetails,
  ClientInput,
  ClientSummary,
  Explanation,
  Instrument,
  Month,
  PriceInfo,
  Template,
} from './portfolio.models';

export interface ReportSelection {
  clientId: string;
  month: string;
}

/** Methods that return a resource reload when their input changes, so call them from an injection context. */
@Injectable({ providedIn: 'root' })
export class PortfolioApi {
  private readonly http = inject(HttpClient);

  clients() {
    return httpResource<ClientSummary[]>(() => '/api/clients');
  }

  months() {
    return httpResource<Month[]>(() => '/api/months');
  }

  prices() {
    return httpResource<PriceInfo>(() => '/api/prices');
  }

  templates() {
    return httpResource<Template[]>(() => '/api/templates');
  }

  instruments(month: () => string) {
    return httpResource<Instrument[]>(() => ({
      url: '/api/instruments',
      params: { month: month() },
    }));
  }

  attribution(selection: () => ReportSelection | undefined) {
    return httpResource<AttributionReport>(() => request('attribution', selection()));
  }

  explanation(selection: () => ReportSelection | undefined) {
    return httpResource<Explanation>(() => request('explanation', selection()));
  }

  client(id: string) {
    return this.http.get<ClientDetails>(clientUrl(id));
  }

  /** Random holdings that suit a type of investor. Nothing is saved yet. */
  draft(templateId: string, month: string) {
    return this.http.get<ClientInput>(`/api/templates/${encodeURIComponent(templateId)}/draft`, {
      params: { month },
    });
  }

  /** Adds a client, or replaces the one with the given id. */
  save(client: ClientInput, id?: string) {
    return id === undefined
      ? this.http.post<ClientDetails>('/api/clients', client)
      : this.http.put<ClientDetails>(clientUrl(id), client);
  }

  delete(id: string) {
    return this.http.delete<void>(clientUrl(id));
  }
}

function clientUrl(id: string): string {
  return `/api/clients/${encodeURIComponent(id)}`;
}

function request(kind: string, selection: ReportSelection | undefined) {
  return (
    selection && {
      url: `${clientUrl(selection.clientId)}/${kind}`,
      params: { month: selection.month },
    }
  );
}
