import { Injectable, signal } from '@angular/core';
import { ClientSummary } from '../../core/models/client.models';

export type ClientDialog =
  | { kind: 'add' }
  | { kind: 'edit'; client: ClientSummary }
  | { kind: 'delete'; client: ClientSummary };

/** Lets every screen open the client dialogs, which the shell shows. */
@Injectable({ providedIn: 'root' })
export class ClientDialogState {
  readonly current = signal<ClientDialog | undefined>(undefined);

  add(): void {
    this.current.set({ kind: 'add' });
  }

  edit(client: ClientSummary): void {
    this.current.set({ kind: 'edit', client });
  }

  delete(client: ClientSummary): void {
    this.current.set({ kind: 'delete', client });
  }

  close(): void {
    this.current.set(undefined);
  }
}
