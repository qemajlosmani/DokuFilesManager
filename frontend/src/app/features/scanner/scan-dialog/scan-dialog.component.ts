import { ChangeDetectorRef, Component, EventEmitter, Input, NgZone, Output } from '@angular/core';
import { FormGroup, FormBuilder, Validators } from '@angular/forms';
import { ScannerAgentService } from '../../../core/services/scanneragent.service';
import { AuthService } from '../../../core/services/auth.service';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';
import { ScannerDevice, ScanOnlyRequest, ScanOnlyResult, ConfirmScanRequest, ScanResult } from '../models/scanner.models';

export type ScanStep = 'setup' | 'scanning' | 'preview' | 'saving' | 'done' | 'error';

export interface CategoryOption {
  categoryId: number;
  name: string;
  fullLabel?: string;
  parentName?: string;
}

@Component({
  selector: 'app-scan-dialog',
  standalone: false,
  templateUrl: './scan-dialog.component.html',
  styleUrl: './scan-dialog.component.scss',
})
export class ScanDialogComponent {

  @Input() categories: CategoryOption[] = [];
  @Input() preSelectedCategoryId?: number | null;
  @Output() scanSaved = new EventEmitter<{ fileId: string; fileName: string; categoryId: number }>();

  // --- State machine ---
  step: ScanStep = 'setup';

  // --- Agent detection ---
  agentRunning: boolean | null = null; // null = checking
  agentCheckDone = false;

  tempFileId: string | null = null;
  previewBase64: string | null = null;

  pageCount: number | null = null;

  // --- Devices ---
  devices: ScannerDevice[] = [];
  devicesLoading = false;

  // --- Form ---
  form!: FormGroup;

  // --- Scan result ---
  scannedPreviewUrl: string | null = null;
  scannedFileName: string | null = null;
  uploadedFileId: string | null = null;
  errorMessage: string | null = null;

  // --- Scan settings (shown in setup step) ---
  readonly dpiOptions = [
    { label: '150 DPI', value: 150 },
    { label: '300 DPI', value: 300 },
    { label: '600 DPI', value: 600 },
  ];

  readonly scanSourceOptions = [
    { label: 'Glass (Flatbed)', value: 'Flatbed' },
    { label: 'Feed (ADF)',      value: 'Feeder'  },
  ];

  readonly colorModeOptions = [
    { label: 'Color',         value: 'Color' },
    { label: 'Grayscale',     value: 'Grayscale' },
    { label: 'Black & White', value: 'BlackAndWhite' },
  ];

readonly outputFormatOptions = [
  { label: 'PDF', value: 'PDF' },
  { label: 'PNG', value: 'PNG' },
];
  // --- Scanning animation ---
  scanLinePosition = 0;
  private scanAnimInterval?: ReturnType<typeof setInterval>;

constructor(
  private fb: FormBuilder,
  private scannerService: ScannerAgentService,
  private cdr: ChangeDetectorRef,
  private ngZone: NgZone,
  private auth: AuthService,
  public activeModal: NgbActiveModal
) {}

  ngOnInit(): void {
    this.buildForm();
    this.form.get('scanSource')!.valueChanges.subscribe(source => {
      if (source === 'Feeder') {
        this.form.patchValue({ outputFormat: 'PDF' });
      }
});

    this.checkAgent();
  }

  ngOnDestroy(): void {
    this.stopScanAnimation();
    if (this.scannedPreviewUrl) {
      URL.revokeObjectURL(this.scannedPreviewUrl);
    }
  }

  // ----- Form -----

private buildForm(): void {
  this.form = this.fb.group({
    categoryId:   [this.preSelectedCategoryId ?? null, Validators.required],
    deviceId:     [null, Validators.required],
    dpi:          [300],
    colorMode:    ['Color'],
    outputFormat: ['PDF'],
    scanSource:   ['Flatbed'],
    fileName:     ['']
  });
}


  // ----- Agent detection -----
checkAgent(): void {
  this.agentRunning = null;
  this.agentCheckDone = false;

  this.scannerService.isAgentRunning().subscribe({
    next: (running) => {
      this.agentRunning = running;
      this.agentCheckDone = true;
      this.cdr.markForCheck();
      if (running) this.loadDevices();
    },
    error: () => {
      this.agentRunning = false;
      this.agentCheckDone = true;
      this.cdr.markForCheck();
    }
  });
}

  // ----- Devices -----
loadDevices(): void {
  this.devicesLoading = true;
  this.scannerService.getDevices().subscribe({
    next: (devices) => {
      this.devices = devices;
      this.devicesLoading = false;
      if (devices.length === 1) {
        this.form.patchValue({ deviceId: devices[0].deviceId });
      }
      this.cdr.markForCheck();
    },
    error: () => {
      this.devicesLoading = false;
      this.devices = [];
      this.cdr.markForCheck();
    }
  });
}

  // ----- Scanning -----
startScan(): void {
  if (this.form.invalid) {
    this.form.markAllAsTouched();
    return;
  }

  const v = this.form.value;
const request: ScanOnlyRequest = {
  deviceId:     v.deviceId,
  dpi:          v.dpi,
  colorMode:    v.colorMode,
  outputFormat: v.outputFormat,
  scanSource:   v.scanSource,
};


  this.step = 'scanning';
  this.errorMessage = null;
  this.cdr.markForCheck();
  this.startScanAnimation();

  this.scannerService.scanOnly(request).subscribe({
    next: (result: ScanOnlyResult) => {
      this.stopScanAnimation();
      if (result.success) {
        this.tempFileId    = result.tempFileId ?? null;
        this.previewBase64 = result.previewBase64 ?? null;
        this.scannedFileName = result.fileName ?? 'scanned_document';
        this.pageCount      = result.pageCount ?? null;
        this.step = 'preview';
      } else {
        this.errorMessage = result.errorDetail ?? 'Scan failed.';
        this.step = 'error';
      }
      this.cdr.markForCheck();
    },
    error: (err) => {
      this.stopScanAnimation();
      this.errorMessage = err?.error?.message ?? 'Could not reach the scanner agent.';
      this.step = 'error';
      this.cdr.markForCheck();
    }
  });
}
  // ----- Save actions (post-scan) -----

saveAs(format: 'PDF' | 'PNG'): void {
  if (!this.tempFileId) {
    this.errorMessage = 'No scan found. Please scan again.';
    this.step = 'error';
    this.cdr.markForCheck();
    return;
  }

  const v = this.form.value;
  const request: ConfirmScanRequest = {
    tempFileId:   this.tempFileId,
    outputFormat: format,
    bearerToken:  this.auth.getAccessToken() ?? '',
    categoryId:   v.categoryId ?? undefined,
    fileName:     v.fileName?.trim() || this.scannedFileName || undefined
  };

  this.step = 'saving';
  this.cdr.markForCheck();

  this.scannerService.confirmScan(request).subscribe({
    next: (result: ScanResult) => {
      if (result.success) {
        this.uploadedFileId  = result.uploadedFileId ?? null;
        this.scannedFileName = result.fileName ?? this.scannedFileName;
        this.step = 'done';
this.scanSaved.emit({
  fileId:    result.uploadedFileId ?? '',
  fileName:  result.fileName ?? '',
  categoryId: this.form.value.categoryId
});
      } else {
        this.errorMessage = result.message ?? 'Save failed.';
        this.step = 'error';
      }
      this.cdr.markForCheck();
    },
    error: (err) => {
      this.errorMessage = err?.error?.message ?? 'Failed to save the scanned file.';
      this.step = 'error';
      this.cdr.markForCheck();
    }
  });
}

  // ----- Navigation -----

retry(): void {
  this.step            = 'setup';
  this.errorMessage    = null;
  this.tempFileId      = null;
  this.previewBase64   = null;
  this.scannedFileName = null;
  this.uploadedFileId  = null;
  this.pageCount       = null;
  this.cdr.markForCheck();
}


close(): void {
  this.activeModal.dismiss();
}

  // ----- Scan animation -----
private startScanAnimation(): void {
  this.scanLinePosition = 0;
  let direction = 1;

  this.ngZone.runOutsideAngular(() => {
    this.scanAnimInterval = setInterval(() => {
      this.scanLinePosition += direction * 1.2;
      if (this.scanLinePosition >= 100) direction = -1;
      if (this.scanLinePosition <= 0) direction = 1;
      // This runs outside Angular, so markForCheck alone would never repaint.
      this.cdr.detectChanges();
    }, 16);
  });
}

  private stopScanAnimation(): void {
    if (this.scanAnimInterval) {
      clearInterval(this.scanAnimInterval);
      this.scanAnimInterval = undefined;
    }
  }

  // ----- Helpers -----

  get selectedDevice(): ScannerDevice | undefined {
    const id = this.form.value.deviceId;
    return this.devices.find(d => d.deviceId === id);
  }

  get selectedCategory(): CategoryOption | undefined {
    const id = this.form.value.categoryId;
    return this.categories.find(c => c.categoryId === id);
  }

  isFieldInvalid(field: string): boolean {
    const ctrl = this.form.get(field);
    return !!(ctrl && ctrl.invalid && ctrl.touched);
  }
}
