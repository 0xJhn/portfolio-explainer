import { Component, inject, input, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ClientsApi } from '../../core/api/clients-api';
import { ClientSummary } from '../../core/models/client.models';

@Component({
  selector: 'app-client-delete',
  template: `
    <p>This also deletes all their holdings and cannot be undone.</p>
    @if (failed()) {
      <p class="error" role="alert">{{ client().name }} could not be deleted. Try again.</p>
    }
    <div>
      <button type="button" (click)="cancelled.emit()">Keep</button>
      <button type="button" class="primary" [disabled]="busy()" (click)="delete()">Delete</button>
    </div>
  `,
  styles: `
    :host {
      display: grid;
      gap: var(--space-3);
      padding: 0 var(--space-5) var(--space-5);
    }

    div {
      display: flex;
      justify-content: flex-end;
      gap: var(--space-2);
      margin-top: var(--space-3);
    }
  `,
})
export class ClientDelete {
  private readonly api = inject(ClientsApi);

  readonly client = input.required<ClientSummary>();
  readonly deleted = output<void>();
  readonly cancelled = output<void>();

  protected readonly busy = signal(false);
  protected readonly failed = signal(false);

  protected async delete(): Promise<void> {
    this.busy.set(true);
    this.failed.set(false);
    try {
      await firstValueFrom(this.api.delete(this.client().id));
      this.deleted.emit();
    } catch {
      this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }
}
