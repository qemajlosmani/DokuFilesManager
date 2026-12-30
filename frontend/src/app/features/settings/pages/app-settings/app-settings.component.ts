import { ChangeDetectorRef, Component } from '@angular/core';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';
import { AppSettingResponse, UpdateAppSettingRequest } from '../../models/appsettings.model';
import { PermissionsService } from '../../../../core/services/permissions.service';
import { CategoryService } from '../../../../core/services/categories.service';
import { AdminSettingsService, StorageSyncResult } from '../../service/admin-settings.service';

interface SettingGroup {
  label: string;
  icon: string;
  prefix: string;
  settings: AppSettingResponse[];
}

@Component({
  selector: 'app-app-settings',
  standalone: false,
  templateUrl: './app-settings.component.html',
  styleUrl: './app-settings.component.scss',
})
export class AppSettingsComponent {

  isLoading = true;
  isSaving = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  // ── Maintenance / sync state ───────────────────────────────────────────────
  isSyncing   = false;
  syncResult: StorageSyncResult | null = null;
  syncError:  string | null = null;

  // Flat list of all settings fetched from the API
  allSettings: AppSettingResponse[] = [];

  // Editable values — key → current string value
  formValues: Record<string, string | null> = {};

  // Which group tab is active
  activeGroup = 'scanner';

  readonly groups: Omit<SettingGroup, 'settings'>[] = [
    { label: 'Scanner',     icon: 'scan',         prefix: 'scanner'     },
    { label: 'Storage',     icon: 'hard-drive',   prefix: 'storage'     },
    { label: 'OCR',         icon: 'scan-text',    prefix: 'ocr'         },
    { label: 'Email',       icon: 'mail',         prefix: 'email'       },
    { label: 'Maintenance', icon: 'wrench',       prefix: 'maintenance' },
  ];

  /** Storage sync has its own right. */
  get visibleGroups() {
    return this.groups.filter(g => g.prefix !== 'maintenance' || this.perms.policy('categories.sync.Update'));
  }

  get canUpdate(): boolean {
    return this.perms.policy('settings.Update');
  }

  constructor(
    public activeModal: NgbActiveModal,
    private settingsService: AdminSettingsService,
    private perms: PermissionsService,
    private categories: CategoryService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.isLoading = true;
    this.errorMessage = null;
    this.cdr.markForCheck();

    this.settingsService.getAll().subscribe({
      next: (data) => {
        this.allSettings = data;
        // Pre-populate the form values map
        this.formValues = {};
        for (const s of data) {
          this.formValues[s.key] = s.value;
        }
        this.isLoading = false;
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.errorMessage = 'Failed to load settings. Please try again.';
        this.isLoading = false;
        this.cdr.markForCheck();
      }
    });
  }

  getGroupSettings(prefix: string): AppSettingResponse[] {
    return this.allSettings.filter(s => s.key.startsWith(prefix + '.'));
  }

  getLabel(key: string): string {
    // "scanner.serviceUrl" → "Service URL"
    const part = key.split('.').slice(1).join('.');
    return part
      .replace(/([A-Z])/g, ' $1')
      .replace(/^./, c => c.toUpperCase())
      .trim();
  }

  isBoolean(key: string): boolean {
    // By the loaded value: typing "true" in a text field must not turn it into a switch.
    const val = this.allSettings.find(s => s.key === key)?.value;
    return val === 'true' || val === 'false';
  }

  getBoolValue(key: string): boolean {
    return this.formValues[key] === 'true';
  }

  setBoolValue(key: string, value: boolean): void {
    this.formValues[key] = value ? 'true' : 'false';
  }

  setActiveGroup(prefix: string): void {
    this.activeGroup = prefix;
    this.errorMessage = null;
    this.successMessage = null;
    if (prefix !== 'maintenance') {
      this.syncResult = null;
      this.syncError  = null;
    }
    this.cdr.markForCheck();
  }

  save(): void {
    this.isSaving = true;
    this.errorMessage = null;
    this.successMessage = null;
    this.cdr.markForCheck();

    const requests: UpdateAppSettingRequest[] = this.allSettings
      .filter(s => s.isEditable)
      .map(s => ({
        key: s.key,
        value: this.formValues[s.key] ?? null
      }));

    this.settingsService.bulkUpdate(requests).subscribe({
      next: () => {
        this.isSaving = false;
        this.successMessage = 'Settings saved successfully.';
        this.cdr.markForCheck();

        // Auto-dismiss the success message after 3 seconds
        setTimeout(() => {
          this.successMessage = null;
          this.cdr.markForCheck();
        }, 3000);
      },
      error: (err) => {
        this.isSaving = false;
        this.errorMessage = err?.error?.message ?? 'Failed to save settings. Please try again.';
        this.cdr.markForCheck();
      }
    });
  }

  syncStorage(): void {
    this.isSyncing  = true;
    this.syncResult = null;
    this.syncError  = null;
    this.cdr.markForCheck();

    this.settingsService.syncStorage().subscribe({
      next: (result) => {
        this.isSyncing  = false;
        this.syncResult = result;
        this.categories.notifyCategoriesChanged();
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.isSyncing = false;
        this.syncError = err?.error?.message ?? 'Sync failed. Please try again.';
        this.cdr.markForCheck();
      }
    });
  }

  dismiss(): void {
    this.activeModal.dismiss();
  }
}
