import { HttpEventType } from '@angular/common/http';
import { ChangeDetectorRef, Component, EventEmitter, Input, OnInit, Output } from '@angular/core';
import { CategoryListItem } from '../../../../core/models/categories.model';
import { FilesService } from '../../services/files.service';

interface FileEntry {
  file: File;
  progress: number;
  status: 'pending' | 'uploading' | 'done' | 'error';
  errorMessage: string | null;
}

@Component({
  selector: 'app-upload-file-modal',
  standalone: false,
  templateUrl: './upload-file-modal.component.html',
  styleUrl: './upload-file-modal.component.scss',
})
export class UploadFileModalComponent implements OnInit {
  @Input() categoryId: number | null = null;
  @Input() categories: CategoryListItem[] = [];
  /** Files dropped on the page before the dialog opened. */
  @Input() initialFiles: File[] = [];
  @Output() close = new EventEmitter<void>();
  /** Emits the category the files were saved in. */
  @Output() uploaded = new EventEmitter<number>();

  fileEntries: FileEntry[] = [];
  description = '';
  tags: string[] = [];
  tagInput = '';

  isUploading = false;
  globalError: string | null = null;
  isDragging = false;
  selectedCategoryId: number | null = null;

  /** By extension, because phones and Windows often report no or a generic MIME type. */
  readonly accept = '.pdf,.doc,.docx,.xls,.xlsx,.csv,.jpg,.jpeg,.png,.gif,.webp,.tif,.tiff,.txt';
  private readonly allowedExtensions = this.accept.split(',');

  constructor(
    private readonly filesService: FilesService,
    private readonly cdr: ChangeDetectorRef,
  ) {}

  ngOnInit(): void {
    this.selectedCategoryId = this.categoryId;
    if (this.initialFiles.length) this.addFiles(this.initialFiles);
  }

  /** Files uploaded before one failed are kept, so the page behind has to refresh. */
  requestClose(): void {
    if (this.isUploading) return;
    if (this.fileEntries.some(e => e.status === 'done')) {
      this.uploaded.emit(this.selectedCategoryId!);
    } else {
      this.close.emit();
    }
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (!input.files) return;
    this.addFiles(Array.from(input.files));
    input.value = '';
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.isDragging = true;
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.isDragging = false;
    const files = event.dataTransfer?.files;
    if (files) this.addFiles(Array.from(files));
  }

  private extensionOf(name: string): string {
    return name.slice(name.lastIndexOf('.')).toLowerCase();
  }

  private addFiles(files: File[]): void {
    this.globalError = null;
    for (const file of files) {
      if (!this.allowedExtensions.includes(this.extensionOf(file.name))) {
        this.globalError = `"${file.name}" has an unsupported file type and was skipped.`;
        continue;
      }
      if (file.size > 100 * 1024 * 1024) {
        this.globalError = `"${file.name}" exceeds the 100 MB limit and was skipped.`;
        continue;
      }
      const duplicate = this.fileEntries.some(e => e.file.name === file.name && e.file.size === file.size);
      if (duplicate) continue;
      this.fileEntries.push({ file, progress: 0, status: 'pending', errorMessage: null });
    }
  }

  removeEntry(index: number): void {
    this.fileEntries.splice(index, 1);
  }

  addTag(): void {
    const tag = this.tagInput.trim().toLowerCase();
    if (tag && !this.tags.includes(tag)) this.tags.push(tag);
    this.tagInput = '';
  }

  removeTag(tag: string): void {
    this.tags = this.tags.filter(t => t !== tag);
  }

  onTagKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' || event.key === ',') {
      event.preventDefault();
      this.addTag();
    }
  }

  async submit(): Promise<void> {
    const catId = this.selectedCategoryId;
    if (!catId || this.fileEntries.length === 0) return;

    this.addTag(); // a tag that was typed but not confirmed
    this.isUploading = true;
    this.globalError = null;

    for (const entry of this.fileEntries) {
      if (entry.status === 'done') continue;

      entry.status = 'uploading';
      entry.progress = 0;
      entry.errorMessage = null;

      await new Promise<void>((resolve) => {
        this.filesService.upload(catId, entry.file, { description: this.description, tags: this.tags }).subscribe({
          next: (event) => {
            if (event.type === HttpEventType.UploadProgress && event.total) {
              entry.progress = Math.round(100 * event.loaded / event.total);
              this.cdr.markForCheck();
            } else if (event.type === HttpEventType.Response) {
              entry.status = 'done';
              entry.progress = 100;
              resolve();
            }
          },
          error: (err) => {
            entry.status = 'error';
            entry.errorMessage = err?.error?.message ?? 'Upload failed.';
            resolve();
          }
        });
      });
    }

    this.isUploading = false;
    this.cdr.markForCheck();

    const allDone = this.fileEntries.every(e => e.status === 'done');
    if (allDone) {
      this.uploaded.emit(catId);
    }
  }

  get canSubmit(): boolean {
    const catId = this.selectedCategoryId;
    return !!catId && this.fileEntries.some(e => e.status === 'pending' || e.status === 'error');
  }

  get allDone(): boolean {
    return this.fileEntries.length > 0 && this.fileEntries.every(e => e.status === 'done');
  }

  formatBytes(bytes: number): string {
    if (bytes === 0) return '0 B';
    const k = 1024;
    const sizes = ['B', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return `${parseFloat((bytes / Math.pow(k, i)).toFixed(1))} ${sizes[i]}`;
  }
}
