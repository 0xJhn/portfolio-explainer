import { httpResource } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { AttributionReport, BookOverview, Explanation, MonthResult } from '../models/report.models';
import { clientUrl } from './clients-api';

type Read = () => string | undefined;

/** Call the reads from an injection context. Nothing loads until every input is known. */
@Injectable({ providedIn: 'root' })
export class ReportsApi {
  private readonly revision = signal(0);

  /** Loads every report on the screen again, because a client changed. */
  refresh(): void {
    this.revision.update((n) => n + 1);
  }

  overview(month: Read) {
    return httpResource<BookOverview>(() => this.forMonth('/api/overview', month()));
  }

  attribution(clientId: Read, month: Read) {
    return httpResource<AttributionReport>(() =>
      this.forMonth(reportUrl(clientId(), 'attribution'), month()),
    );
  }

  explanation(clientId: Read, month: Read) {
    return httpResource<Explanation>(() =>
      this.forMonth(reportUrl(clientId(), 'explanation'), month()),
    );
  }

  history(clientId: Read) {
    return httpResource<MonthResult[]>(() => {
      this.revision();
      const url = reportUrl(clientId(), 'history');
      return url ? { url } : undefined;
    });
  }

  private forMonth(url: string | undefined, month: string | undefined) {
    this.revision();
    return url && month ? { url, params: { month } } : undefined;
  }
}

function reportUrl(clientId: string | undefined, report: string): string | undefined {
  return clientId && `${clientUrl(clientId)}/${report}`;
}
