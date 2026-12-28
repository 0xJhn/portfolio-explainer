import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ReportsApi } from '../../core/api/reports-api';
import { ClientDetails, ClientSummary } from '../../core/models/client.models';
import { Workspace } from '../../core/workspace/workspace';
import { Dialog } from '../../shared/dialog';
import { ClientDelete } from './client-delete';
import { ClientDialogState } from './client-dialog-state';
import { ClientEditor } from './client-editor';

/** Adding, editing and deleting clients, and what the rest of the app does afterwards. */
@Component({
  imports: [ClientDelete, ClientEditor, Dialog],
  selector: 'app-client-dialogs',
  template: `
    @if (workspace.month(); as month) {
      @switch (dialogs.current()?.kind) {
        @case ('add') {
          <app-dialog heading="Add client" (closed)="dialogs.close()">
            <app-client-editor
              [month]="month"
              (saved)="onSaved($event)"
              (cancelled)="dialogs.close()"
            />
          </app-dialog>
        }
        @case ('edit') {
          <app-dialog heading="Edit client" (closed)="dialogs.close()">
            <app-client-editor
              [clientId]="client()?.id"
              [month]="month"
              (saved)="onSaved($event)"
              (cancelled)="dialogs.close()"
            />
          </app-dialog>
        }
        @case ('delete') {
          @if (client(); as client) {
            <app-dialog
              kind="confirm"
              [heading]="'Delete ' + client.name + '?'"
              (closed)="dialogs.close()"
            >
              <app-client-delete
                [client]="client"
                (deleted)="onDeleted(client)"
                (cancelled)="dialogs.close()"
              />
            </app-dialog>
          }
        }
      }
    }
  `,
})
export class ClientDialogs {
  private readonly router = inject(Router);
  private readonly reports = inject(ReportsApi);
  protected readonly workspace = inject(Workspace);
  protected readonly dialogs = inject(ClientDialogState);

  protected client(): ClientSummary | undefined {
    const dialog = this.dialogs.current();
    return dialog && 'client' in dialog ? dialog.client : undefined;
  }

  protected onSaved(client: ClientDetails): void {
    this.finish(`Saved ${client.name}`);
    void this.router.navigate(['/portfolio', client.id], { queryParamsHandling: 'merge' });
  }

  protected onDeleted(client: ClientSummary): void {
    // Take it off the list at once, so no screen asks for a client that is gone.
    this.workspace.clients.update((clients) => clients?.filter((c) => c.id !== client.id));
    if (this.router.url.startsWith(`/portfolio/${client.id}`)) {
      void this.router.navigate(['/portfolio'], { queryParamsHandling: 'merge' });
    }
    this.finish(`Deleted ${client.name}`);
  }

  private finish(notice: string): void {
    this.dialogs.close();
    this.workspace.clients.reload();
    this.reports.refresh();
    this.workspace.announce(notice);
  }
}
