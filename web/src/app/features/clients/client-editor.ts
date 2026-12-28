import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ClientsApi } from '../../core/api/clients-api';
import { MarketApi } from '../../core/api/market-api';
import { longDate, money } from '../../core/format/format';
import { ClientDetails, ClientInput } from '../../core/models/client.models';
import { Month } from '../../core/models/market.models';
import { Icon } from '../../shared/icon';

interface Row {
  key: number;
  instrumentId: string;
  quantity: number;
  /** What the input starts with. Writing changes back would erase a half-typed number such as "0.". */
  startQuantity: number;
}

const NEW_HOLDING_VALUE = 10_000;
/** Lets the API choose the template. */
const ANY_TEMPLATE = 'random';

/** Adds a client that starts with random holdings, or changes an existing one. */
@Component({
  imports: [Icon],
  selector: 'app-client-editor',
  templateUrl: './client-editor.html',
  styleUrl: './client-editor.css',
})
export class ClientEditor implements OnInit {
  private readonly api = inject(ClientsApi);
  private nextKey = 0;

  /** Leave out to add a client. */
  readonly clientId = input<string>();
  /** Amounts are shown at the prices from the start of this month. */
  readonly month = input.required<Month>();

  readonly saved = output<ClientDetails>();
  readonly cancelled = output<void>();

  protected readonly templates = this.api.templates();
  protected readonly instruments = inject(MarketApi).instruments(() => this.month().id);

  protected readonly templateId = signal('');
  protected readonly name = signal('');
  protected readonly rows = signal<Row[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  private readonly instrumentsById = computed(
    () =>
      new Map(this.instruments.hasValue() ? this.instruments.value().map((i) => [i.id, i]) : []),
  );
  private readonly unused = computed(() => {
    const used = new Set(this.rows().map((r) => r.instrumentId));
    return [...this.instrumentsById().values()].filter((i) => !used.has(i.id));
  });

  protected readonly canAdd = computed(() => this.unused().length > 0);
  protected readonly total = computed(() =>
    this.rows().reduce((sum, row) => sum + this.value(row), 0),
  );

  protected readonly longDate = longDate;

  ngOnInit(): void {
    const id = this.clientId();
    if (id === undefined) {
      void this.pickRandom();
    } else {
      void this.run('The client could not be loaded.', async () =>
        this.show(await firstValueFrom(this.api.get(id))),
      );
    }
  }

  /** Fills the form with a new draw from the chosen template, or from any template. */
  protected pickRandom(): Promise<void> {
    return this.run('No random holdings could be picked.', async () => {
      const draft = await firstValueFrom(
        this.api.draft(this.templateId() || ANY_TEMPLATE, this.month().id),
      );
      // Keep a name that is already there, because only the holdings are being picked again.
      this.show({ ...draft, name: this.name() || draft.name });
    });
  }

  protected addHolding(): void {
    const instrument = pick(this.unused());
    const units = NEW_HOLDING_VALUE / instrument.startPrice;
    const quantity = units >= 1 ? Math.round(units) : Number(units.toPrecision(2));
    this.rows.update((rows) => [...rows, this.row(instrument.id, quantity)]);
  }

  protected removeHolding(key: number): void {
    this.rows.update((rows) => rows.filter((r) => r.key !== key));
  }

  protected change(key: number, change: Partial<Row>): void {
    this.rows.update((rows) => rows.map((r) => (r.key === key ? { ...r, ...change } : r)));
  }

  /** An investment can be used once, so a row offers its own and the unused ones. */
  protected choices(row: Row) {
    const own = this.instrumentsById().get(row.instrumentId);
    return own ? [own, ...this.unused()] : this.unused();
  }

  protected euros(row: Row): string {
    return money(this.value(row));
  }

  protected totalEuros(): string {
    return money(this.total());
  }

  protected text(event: Event): string {
    return (event.target as HTMLInputElement | HTMLSelectElement).value;
  }

  protected number(event: Event): number {
    return (event.target as HTMLInputElement).valueAsNumber;
  }

  protected save(event: Event): Promise<void> {
    event.preventDefault();
    const client: ClientInput = {
      name: this.name(),
      holdings: this.rows().map(({ instrumentId, quantity }) => ({ instrumentId, quantity })),
    };
    return this.run('The client could not be saved.', async () => {
      this.saved.emit(await firstValueFrom(this.api.save(client, this.clientId())));
    });
  }

  private show(client: ClientInput): void {
    this.name.set(client.name);
    this.rows.set(client.holdings.map((h) => this.row(h.instrumentId, h.quantity)));
  }

  private row(instrumentId: string, quantity: number): Row {
    return { key: this.nextKey++, instrumentId, quantity, startQuantity: quantity };
  }

  private value(row: Row): number {
    return (row.quantity || 0) * (this.instrumentsById().get(row.instrumentId)?.startPrice ?? 0);
  }

  private async run(failure: string, action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
    } catch (error) {
      this.error.set(validationMessage(error) ?? `${failure} Try again.`);
    } finally {
      this.busy.set(false);
    }
  }
}

function pick<T>(options: T[]): T {
  return options[Math.floor(Math.random() * options.length)];
}

function validationMessage(error: unknown): string | undefined {
  const errors: Record<string, string[]> | undefined =
    error instanceof HttpErrorResponse ? error.error?.errors : undefined;
  return errors && Object.values(errors).flat().join(' ');
}
