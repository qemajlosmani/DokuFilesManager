import { Component, ElementRef, Input, ViewChild } from '@angular/core';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';

@Component({
  selector: 'app-mfaloginconfirm',
  standalone: false,
  templateUrl: './mfaloginconfirm.component.html',
  styleUrl: './mfaloginconfirm.component.scss',
})
export class MfaloginconfirmComponent {

  @Input() email = '';
  @Input() prefillError: string | null = null;
  @ViewChild('codeInput') codeInputRef!: ElementRef<HTMLInputElement>;

  mfaCode = '';
  error: string | null = null;

  constructor(public activeModal: NgbActiveModal) {}

  ngAfterViewInit(): void {
    setTimeout(() => this.codeInputRef?.nativeElement?.focus(), 80);
  }

  onCodeInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const clean = input.value.replace(/\D/g, '').slice(0, 6);
    this.mfaCode   = clean;
    input.value    = clean;
    this.error     = null;
    this.prefillError = null;
    if (clean.length === 6) {
      this.submit();
    }
  }

  submit(): void {
    const code = this.mfaCode.trim();
    if (code.length < 6) {
      this.error = 'Please enter the complete 6-digit code.';
      return;
    }
    this.activeModal.close({ code });
  }

  cancel(): void {
    this.activeModal.dismiss('cancel');
  }

  get maskedEmail(): string {
    if (!this.email) return '';
    const at = this.email.indexOf('@');
    if (at <= 1) return this.email;
    return `${this.email[0]}${'*'.repeat(Math.min(at - 1, 4))}${this.email.slice(at)}`;
  }
}
