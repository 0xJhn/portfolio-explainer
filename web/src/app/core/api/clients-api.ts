import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { ClientDetails, ClientInput, ClientSummary, Template } from '../models/client.models';

export function clientUrl(id: string): string {
  return `/api/clients/${encodeURIComponent(id)}`;
}

/** Methods that return a resource must be called from an injection context. */
@Injectable({ providedIn: 'root' })
export class ClientsApi {
  private readonly http = inject(HttpClient);

  all() {
    return httpResource<ClientSummary[]>(() => '/api/clients');
  }

  get(id: string) {
    return this.http.get<ClientDetails>(clientUrl(id));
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

  templates() {
    return httpResource<Template[]>(() => '/api/templates');
  }

  /** Random holdings that suit a type of investor. Nothing is saved yet. */
  draft(templateId: string, month: string) {
    return this.http.get<ClientInput>(`/api/templates/${encodeURIComponent(templateId)}/draft`, {
      params: { month },
    });
  }
}
