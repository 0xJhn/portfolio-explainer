import { httpResource } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Instrument, MarketHistory, PriceInfo } from '../models/market.models';

/** Call these from an injection context. A resource reloads when its input changes. */
@Injectable({ providedIn: 'root' })
export class MarketApi {
  history() {
    return httpResource<MarketHistory>(() => '/api/market');
  }

  prices() {
    return httpResource<PriceInfo>(() => '/api/prices');
  }

  instruments(month: () => string) {
    return httpResource<Instrument[]>(() => ({
      url: '/api/instruments',
      params: { month: month() },
    }));
  }
}
