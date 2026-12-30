import { Component, Input } from '@angular/core';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';

@Component({
  selector: 'app-confirmcategory-delete',
  standalone: false,
  templateUrl: './confirmcategory-delete.component.html',
  styleUrl: './confirmcategory-delete.component.scss',
})
export class ConfirmcategoryDeleteComponent {

@Input() categoryName = '';
  deleting = false;

  constructor(private activeModal: NgbActiveModal) {}

  confirm(): void {
    this.activeModal.close(true);
  }

  dismiss(): void {
    this.activeModal.dismiss();
  }
}
