import { Component } from '@angular/core';
import { AtmDashboard } from './dashboard/dashboard';

@Component({
  imports: [AtmDashboard],
  selector: 'app-root',
  template: '<app-atm-dashboard />',
})
export class App {}
