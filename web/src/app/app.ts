import { Component } from '@angular/core';
import { PortfolioPage } from './portfolio/portfolio-page';

@Component({
  imports: [PortfolioPage],
  selector: 'app-root',
  template: '<app-portfolio-page />',
})
export class App {}
