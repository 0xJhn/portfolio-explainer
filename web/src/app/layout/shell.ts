import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Theme } from '../core/theme/theme';
import { Workspace } from '../core/workspace/workspace';
import { ClientDialogs } from '../features/clients/client-dialogs';
import { Icon, IconName } from '../shared/icon';
import { CommandPalette } from './command-palette';
import { DataNotice } from './data-notice';
import { Ticker } from './ticker';

@Component({
  imports: [
    ClientDialogs,
    CommandPalette,
    DataNotice,
    Icon,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    Ticker,
  ],
  selector: 'app-shell',
  templateUrl: './shell.html',
  styleUrl: './shell.css',
  host: { '(document:keydown)': 'onKey($event)' },
})
export class Shell {
  protected readonly workspace = inject(Workspace);
  protected readonly theme = inject(Theme);

  protected readonly pages: { path: string; name: string; icon: IconName }[] = [
    { path: '/portfolio', name: 'Portfolio', icon: 'portfolio' },
    { path: '/clients', name: 'Clients', icon: 'clients' },
    { path: '/market', name: 'Market', icon: 'market' },
  ];

  protected readonly searching = signal(false);
  protected readonly nextTheme = computed(() =>
    this.theme.current() === 'dark' ? 'light' : 'dark',
  );

  protected onKey(event: KeyboardEvent): void {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      this.searching.set(true);
    }
  }
}
