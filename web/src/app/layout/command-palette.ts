import { Component, computed, inject, linkedSignal, output, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Theme } from '../core/theme/theme';
import { Workspace } from '../core/workspace/workspace';
import { ClientDialogState } from '../features/clients/client-dialog-state';
import { Dialog } from '../shared/dialog';
import { Icon, IconName } from '../shared/icon';

interface Command {
  name: string;
  /** What kind of thing it is. You can search for this too. */
  kind: string;
  icon: IconName;
  run: () => unknown;
}

const MAX_RESULTS = 8;

/** Reaches every client, instrument and screen from the keyboard. */
@Component({
  imports: [Dialog, Icon],
  selector: 'app-command-palette',
  templateUrl: './command-palette.html',
  styleUrl: './command-palette.css',
})
export class CommandPalette {
  private readonly router = inject(Router);
  private readonly workspace = inject(Workspace);
  private readonly theme = inject(Theme);
  private readonly dialogs = inject(ClientDialogState);

  readonly closed = output<void>();

  protected readonly query = signal('');

  private readonly commands = computed<Command[]>(() => [
    { name: 'Clients', kind: 'Screen', icon: 'clients', run: () => this.go('/clients') },
    { name: 'Market', kind: 'Screen', icon: 'market', run: () => this.go('/market') },
    { name: 'Add a client', kind: 'Action', icon: 'plus', run: () => this.dialogs.add() },
    { name: 'Switch theme', kind: 'Action', icon: 'sun', run: () => this.theme.toggle() },
    ...(this.workspace.clients.hasValue() ? this.workspace.clients.value() : []).map(
      (client): Command => ({
        name: client.name,
        kind: 'Client',
        icon: 'portfolio',
        run: () => this.go(`/portfolio/${client.id}`),
      }),
    ),
    ...(this.workspace.market.hasValue() ? this.workspace.market.value().instruments : []).map(
      (instrument): Command => ({
        name:
          instrument.id === instrument.name
            ? instrument.id
            : `${instrument.name} (${instrument.id})`,
        kind: 'Instrument',
        icon: 'market',
        run: () => this.go('/market', { instrument: instrument.id }),
      }),
    ),
  ]);

  protected readonly results = computed(() => {
    const words = this.query().toLowerCase().split(/\s+/);
    return this.commands()
      .filter((c) => words.every((word) => `${c.name} ${c.kind}`.toLowerCase().includes(word)))
      .slice(0, MAX_RESULTS);
  });

  /** Back to the first result whenever the results change. */
  protected readonly active = linkedSignal({ source: this.results, computation: () => 0 });

  protected onKey(event: KeyboardEvent): void {
    const count = this.results().length;
    if (event.key === 'Enter') {
      event.preventDefault();
      this.run(this.results()[this.active()]);
    } else if (count && (event.key === 'ArrowDown' || event.key === 'ArrowUp')) {
      event.preventDefault();
      const step = event.key === 'ArrowDown' ? 1 : -1;
      this.active.update((i) => (i + step + count) % count);
    }
  }

  protected run(command: Command | undefined): void {
    if (command) {
      this.closed.emit();
      command.run();
    }
  }

  protected text(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  private go(path: string, queryParams: Record<string, string> = {}): Promise<boolean> {
    return this.router.navigate([path], { queryParams, queryParamsHandling: 'merge' });
  }
}
