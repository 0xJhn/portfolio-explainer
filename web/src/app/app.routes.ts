import { Routes } from '@angular/router';

const portfolio = () => import('./features/portfolio/portfolio-page').then((m) => m.PortfolioPage);

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'portfolio' },
  { path: 'portfolio', title: 'Portfolio | Portfolio Explainer', loadComponent: portfolio },
  {
    path: 'portfolio/:clientId',
    title: 'Portfolio | Portfolio Explainer',
    loadComponent: portfolio,
  },
  {
    path: 'clients',
    title: 'Clients | Portfolio Explainer',
    loadComponent: () => import('./features/clients/clients-page').then((m) => m.ClientsPage),
  },
  {
    path: 'market',
    title: 'Market | Portfolio Explainer',
    loadComponent: () => import('./features/market/market-page').then((m) => m.MarketPage),
  },
  { path: '**', redirectTo: 'portfolio' },
];
