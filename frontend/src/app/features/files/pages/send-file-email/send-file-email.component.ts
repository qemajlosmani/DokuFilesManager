import { HttpClient } from '@angular/common/http';
import { Component, ElementRef, EventEmitter, Input, OnInit, Output, ViewChild } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { ApiHttp } from '../../../../core/services/api-http.service';
import { FilesService } from '../../services/files.service';
import { AlertService } from '../../../../shared/alert/alert.service';

export interface FileItem {
  fileId: number;
  originalFileName: string;
  extension: string;
}

function emailListValidator(control: AbstractControl): ValidationErrors | null {
  const raw = (control.value ?? '').trim();
  if (!raw) return null;
  const addresses = raw.split(',').map((s: string) => s.trim()).filter(Boolean);
  const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
  const invalid = addresses.filter((a: string) => !emailRegex.test(a));
  return invalid.length > 0 ? { invalidEmails: invalid } : null;
}

@Component({
  selector: 'app-send-file-email',
  standalone: false,
  templateUrl: './send-file-email.component.html',
  styleUrl: './send-file-email.component.scss',
})
export class SendFileEmailComponent implements OnInit {

  @Input() file!: FileItem;
  @Output() close = new EventEmitter<void>();
  @Output() sent = new EventEmitter<void>();

  @ViewChild('toInput') toInputRef!: ElementRef<HTMLInputElement>;

  showCc = false;
  showBcc = false;
  isSending = false;
  errorMessage: string | null = null;

  form = this.fb.nonNullable.group({
    to:      ['', [Validators.required, emailListValidator]],
    cc:      ['', emailListValidator],
    bcc:     ['', emailListValidator],
    subject: ['', Validators.required],
    message: ['']
  });

  constructor(
    private fb: FormBuilder,
    private http: HttpClient,
    private api: ApiHttp,
    private fileService: FilesService,
      private alertService: AlertService

  ) {}

  ngOnInit(): void {
    this.form.patchValue({
      subject: `Shared file: ${this.file.originalFileName}`
    });
  }

  toggleCc(): void  { this.showCc  = !this.showCc;  if (!this.showCc)  this.form.controls.cc.reset('');  }
  toggleBcc(): void { this.showBcc = !this.showBcc; if (!this.showBcc) this.form.controls.bcc.reset(''); }

  get toErrors(): string[] {
    return this.form.controls.to.errors?.['invalidEmails'] ?? [];
  }
  get ccErrors(): string[]  { return this.form.controls.cc.errors?.['invalidEmails']  ?? []; }
  get bccErrors(): string[] { return this.form.controls.bcc.errors?.['invalidEmails'] ?? []; }

  private parseAddresses(raw: string): string[] {
    return raw.split(',').map(s => s.trim()).filter(Boolean);
  }
send(): void {
  this.form.markAllAsTouched();

  if (this.form.invalid || this.isSending) return;

  const v = this.form.getRawValue();

  this.isSending = true;

  this.fileService.sendByEmail(this.file.fileId, {
    to:      this.parseAddresses(v.to),
    cc:      v.cc  ? this.parseAddresses(v.cc)  : [],
    bcc:     v.bcc ? this.parseAddresses(v.bcc) : [],
    subject: v.subject,
    message: v.message || undefined
  }).subscribe({
    next: () => {
      this.isSending = false;
      this.alertService.success('Email sent successfully.', { autoClose: true });
      this.sent.emit();
      this.close.emit();
    },
    error: (err) => {
      this.isSending = false;
      this.alertService.error(
        err?.error?.message ?? 'Failed to send email. Please try again.',
        { autoClose: true }
      );
    }
  });
}

  onOverlayClick(e: MouseEvent): void {
    if ((e.target as HTMLElement).classList.contains('sem-overlay')) {
      this.close.emit();
    }
  }



}
