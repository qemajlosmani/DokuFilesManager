import { ChangeDetectorRef, Component } from '@angular/core';
import { CategoryListItem } from '../../core/models/categories.model';
import { CategoryService } from '../../core/services/categories.service';
import { DashboardResponse, DashboardService, RecentFile } from './dashboard.service';
import { FilesService } from '../files/services/files.service';
import { AddeditCategoryComponent } from '../categories/addedit-category/addedit-category.component';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { saveBlob } from '../../core/helpers/save-blob';
import { PermissionsService } from '../../core/services/permissions.service';
import { AlertService } from '../../shared/alert/alert.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-dashboard',
  standalone: false,
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent {
  data: DashboardResponse | null = null;
  isLoading = true;
  errorMessage: string | null = null;

  showUploadModal = false;
  droppedFiles: File[] = [];
  isDragging = false;
  noAccess = false;
  categories: CategoryListItem[] = [];

  searchQuery = '';

  constructor(
    private readonly dashboardService: DashboardService,
    private readonly categoryService: CategoryService,
    private readonly fileService: FilesService,
    private readonly modalService: NgbModal,
    private readonly router: Router,
    private readonly cdr: ChangeDetectorRef,
    private readonly perms: PermissionsService,
    private readonly alert: AlertService
  ) {}

  ngOnInit(): void {
    this.loadDashboard();
    this.loadCategories();
  }

  loadDashboard(): void {
    this.isLoading = true;
    this.errorMessage = null;

    this.dashboardService.get().subscribe({
      next: (res) => {
        this.data = res;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.isLoading = false;
        // Without the right to see the figures the page still offers search and upload.
        this.noAccess = err?.status === 403;
        if (!this.noAccess) this.errorMessage = err?.error?.message ?? 'Failed to load dashboard data.';
        this.cdr.detectChanges();
      }
    });
  }

  loadCategories(): void {
    this.categoryService.getFlatList().subscribe({
      next: (cats) => {
        this.categories = cats;
        this.cdr.detectChanges();
      },
      error: () => {}
    });
  }

  can(policy: string): boolean {
    return this.perms.policy(policy);
  }

  openUploadModal(files: File[] = []): void {
    this.droppedFiles = files;
    this.showUploadModal = true;
  }

  closeUploadModal(): void {
    this.showUploadModal = false;
  }

  onFileUploaded(): void {
    this.showUploadModal = false;
    this.loadDashboard();
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.isDragging = true;
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.isDragging = false;
    const files = Array.from(event.dataTransfer?.files ?? []);
    if (files.length) this.openUploadModal(files);
  }

  downloadFile(file: RecentFile): void {
    this.fileService.download(file.fileId).subscribe({
      next: (blob) => saveBlob(blob, file.originalFileName),
      error: (err) => this.alert.error(err?.error?.message ?? `Failed to download "${file.originalFileName}".`, { autoClose: true }),
    });
  }

  navigateToSearch(): void {
  const q = this.searchQuery.trim();
  if (!q) return;
  this.router.navigate(['/files'], { queryParams: { search: q } });
}

  goToScan(): void {
    this.router.navigate(['/scan']);
  }

  openNewCategoryModal(): void {
  const ref = this.modalService.open(AddeditCategoryComponent, {
    size: 'md',
    centered: true,
    backdrop: 'static'
  });

  ref.componentInstance.categoryId = undefined;

  ref.result.then(
    () => {
      this.categoryService.notifyCategoriesChanged();
      this.loadDashboard();
      this.loadCategories();
    },
    () => {}
  );
}


  formatBytes(bytes: number): string {
    if (bytes === 0) return '0 B';
    const k = 1024;
    const sizes = ['B', 'KB', 'MB', 'GB', 'TB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return `${parseFloat((bytes / Math.pow(k, i)).toFixed(1))} ${sizes[i]}`;
  }

  getOcrPercentage(): number {
    if (!this.data || this.data.stats.totalFiles === 0) return 0;
    return Math.round(this.data.stats.ocrIndexedFiles / this.data.stats.totalFiles * 100);
  }

  getFileIcon(extension: string): string {
    const map: Record<string, string> = {
      '.pdf': 'file-text',
      '.docx': 'file-text',
      '.doc': 'file-text',
      '.xlsx': 'table',
      '.xls': 'table',
      '.jpg': 'image',
      '.jpeg': 'image',
      '.png': 'image',
      '.gif': 'image',
      '.webp': 'image',
    };

    return map[extension.toLowerCase()] ?? 'file';
  }

  getFileColorClass(extension: string): string {
    const map: Record<string, string> = {
      '.pdf': 'danger',
      '.docx': 'primary',
      '.doc': 'primary',
      '.xlsx': 'success',
      '.xls': 'success',
      '.jpg': 'warning',
      '.jpeg': 'warning',
      '.png': 'warning',
    };

    return map[extension.toLowerCase()] ?? 'secondary';
  }

  getCategoryBarColor(index: number): string {
    return ['primary', 'success', 'warning', 'info'][index] ?? 'secondary';
  }

  getRelativeTime(dateStr: string): string {
    const diff = Date.now() - new Date(dateStr).getTime();
    const mins = Math.floor(diff / 60000);
    const hours = Math.floor(diff / 3600000);
    const days = Math.floor(diff / 86400000);

    if (mins < 1) return 'Just now';
    if (mins < 60) return `${mins}m ago`;
    if (hours < 24) return `${hours}h ago`;
    if (days === 1) return 'Yesterday';

    return `${days} days ago`;
  }
}
