import { Component } from '@angular/core';
import { AccountActionsService } from '../account-actions.service';

/** Top bar of the mobile layout. On large screens the sidebar takes its place. */
@Component({
  selector: 'app-header',
  standalone: false,
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss'
})
export class HeaderComponent {
  constructor(public readonly actions: AccountActionsService) {}
}
