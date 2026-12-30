import { ChangeDetectorRef, Component, ElementRef, HostListener, ViewChild } from '@angular/core';
import { CursorPagedResult, FileFilterPreset, FileFilterRequest, FileListItemResponse } from '../../models/file.models';
import { FormGroup, FormControl, NonNullableFormBuilder } from '@angular/forms';
import { ActivatedRoute, Params, Router } from '@angular/router';
import { Subject, catchError, combineLatest, debounceTime, distinctUntilChanged, EMPTY, merge, Observable, switchMap, takeUntil } from 'rxjs';
import { CategoryService } from '../../../../core/services/categories.service';
import { CategoryListItem } from '../../../../core/models/categories.model';
import { FilesService } from '../../services/files.service';
import { LayoutService } from '../../../../core/services/layout.service';
import { PermissionsService } from '../../../../core/services/permissions.service';
import { saveBlob } from '../../../../core/helpers/save-blob';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { ScanDialogComponent } from '../../../scanner/scan-dialog/scan-dialog.component';
import { AddeditCategoryComponent } from '../../../categories/addedit-category/addedit-category.component';
import { FileItem } from '../send-file-email/send-file-email.component';
import { AlertService } from '../../../../shared/alert/alert.service';

const PREVIEWABLE = ['.pdf', '.jpg', '.jpeg', '.png', '.gif', '.webp', '.txt'];

export interface CategoryTreeNode {
  categoryId: number;
  name: string;
  parentId: number | null;
  fileCount?: number;
  fullLabel?: string;
  children: CategoryTreeNode[];
}

@Component({
  selector: 'app-files-list',
  standalone: false,
  templateUrl: './files-list.component.html',
  styleUrl: './files-list.component.scss',
})
export class FilesListComponent {
  @HostListener('document:click')
closeSidebarCtx(): void {
  this.sidebarCtxVisible = false;
}

@HostListener('document:keydown.escape')
closeSidebarCtxEsc(): void {
  this.sidebarCtxVisible = false;
}

  files: FileListItemResponse[] = [];
  categories: CategoryListItem[] = [];
  categoryTree: CategoryTreeNode[] = [];

  sidebarCtxVisible = false;
  sidebarCtxX = 0;
  sidebarCtxY = 0;
  sidebarCtxNode: CategoryTreeNode | null = null;

  sendEmailFile: FileItem | null = null;

  expandedFolders: Set<number> = new Set<number>();
  previewFile: FileListItemResponse | null = null;

  isLoading = false;
  errorMessage: string | null = null;

  nextCursor: string | null = null;
  previousCursor: string | null = null;
  totalCount = 0;
  pageSize = 20;

  activeCategoryId: number | null = null;

  activeCategoryName = '';
  activePreset: FileFilterPreset = 'None';

  accessDenied = false;

  private readonly loadTrigger$ = new Subject<{ cursor: string | null; direction: 'Next' | 'Previous' }>();

  showUploadModal = false;

  fileToMove: FileListItemResponse | null = null;
  moveTargetCategoryId: number | null = null;
  moveCategorySearch = '';
  isMoving = false;
  private bsMoveModal: any;

  filterForm!: FormGroup<{
    search: FormControl<string>;
    extension: FormControl<string>;
    sortBy: FormControl<string>;
    dateFilter: FormControl<string>;
    tags: FormControl<string[]>;
  }>;

  // ── Rename state ───────────────────────────────────────────────────────────
  renamingFileId: number | null = null;
  renameValue = '';
  isRenaming = false;

  @ViewChild('renameInput') renameInputRef?: ElementRef<HTMLInputElement>;

  // ── Mobile sheets ──────────────────────────────────────────────────────────
  /** Which bottom sheet is open on a phone. */
  sheet: 'folders' | 'filters' | 'actions' | null = null;
  sheetFile: FileListItemResponse | null = null;
  /** On a phone the checkboxes only show after choosing "Select". */
  selectMode = false;

  // ── Multi-select state ─────────────────────────────────────────────────────
  selectedFileIds: Set<number> = new Set<number>();
  isZipping = false;

  // ── Detail panel state ─────────────────────────────────────────────────────
  detailFile: FileListItemResponse | null = null;
  isEditingDetail = false;
  isSavingDetail = false;

  editDescription = '';
  editTags: string[] = [];
  newTagInput = '';

  // ── Delete modal state ─────────────────────────────────────────────────────
  fileToDelete: FileListItemResponse | null = null;
  isDeleting = false;
  private bsDeleteModal: any;

  // ── View / filter options ──────────────────────────────────────────────────
  dateOptions = [
    { label: 'Any Date',     value: 'any'    },
    { label: 'Today',        value: 'today'  },
    { label: 'This Week',    value: 'week'   },
    { label: 'This Month',   value: 'month'  },
    { label: 'This Year',    value: 'year'   }
  ];

  sortOptions = [
    { label: 'Sort By',        value: 'default'  },
    { label: 'Newest First',   value: 'newest'   },
    { label: 'Oldest First',   value: 'oldest'   },
    { label: 'Name A-Z',       value: 'name_asc' },
    { label: 'Largest First',  value: 'largest'  },
    { label: 'Smallest First', value: 'smallest' },
  ];
  selectedView: 'grid' | 'list' = 'list';

  readonly extensionOptions = [
    { label: 'All Types',  value: '' },
    { label: 'PDF',        value: '.pdf' },
    { label: 'Word',       value: '.doc,.docx' },
    { label: 'Excel, CSV', value: '.xls,.xlsx,.csv' },
    { label: 'Images',     value: '.jpg,.jpeg,.png,.gif,.webp,.tif,.tiff' },
    { label: 'Text',       value: '.txt' },
  ];

  private readonly destroy$ = new Subject<void>();
  private routeKey = '';

  constructor(
    private readonly filesService: FilesService,
    private readonly categoriesService: CategoryService,
    private readonly route: ActivatedRoute,
    public readonly router: Router,
    private readonly fb: NonNullableFormBuilder,
    private readonly cdr: ChangeDetectorRef,
    private modalService: NgbModal,
    private alert: AlertService,
    private readonly perms: PermissionsService,
    public readonly layout: LayoutService,
  ) {}

  // ── Lifecycle ──────────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.buildForm();
    this.loadCategories();

    this.categoriesService.categoriesChanged$
      .pipe(takeUntil(this.destroy$))
      .subscribe(() => this.loadCategories());

    // Rights and screen size change what the page shows.
    merge(this.perms.isReady(), this.layout.isMobile$)
      .pipe(takeUntil(this.destroy$))
      .subscribe(() => {
        this.sheet = null;
        this.cdr.markForCheck();
      });

    // Single pipeline: switchMap cancels any in-flight request on each new emission.
    // Errors are caught per request, otherwise the first one would end the pipeline.
    this.loadTrigger$
      .pipe(
        switchMap(page => this.buildRequest(page.cursor, page.direction).pipe(
          catchError(err => {
            this.handleError(err);
            return EMPTY;
          })
        )),
        takeUntil(this.destroy$),
      )
      .subscribe(result => this.handleResult(result));

    // Path and query change together, so they lead to one load.
    combineLatest([this.route.params, this.route.queryParams])
      .pipe(debounceTime(0), takeUntil(this.destroy$))
      .subscribe(([params, query]) => this.onRoute(params, query));

    const controls = this.filterForm.controls;
    merge(
      controls.search.valueChanges.pipe(debounceTime(400), distinctUntilChanged()),
      controls.extension.valueChanges,
      controls.sortBy.valueChanges,
      controls.dateFilter.valueChanges,
      controls.tags.valueChanges,
    )
      .pipe(debounceTime(0), takeUntil(this.destroy$))
      .subscribe(() => this.reload());
  }

  private onRoute(params: Params, query: Params): void {
    if (query['action'] === 'upload') {
      this.openUpload();
      // Remove it from the address, so a reload or "back" does not open the dialog again.
      this.router.navigate([], {
        relativeTo: this.route, queryParams: { action: null }, queryParamsHandling: 'merge', replaceUrl: true,
      });
    }

    const categoryId = params['categoryId'] ? +params['categoryId'] : null;
    const preset = (query['preset'] as FileFilterPreset) ?? 'None';
    const search = (query['search'] as string) ?? '';
    const key = JSON.stringify([categoryId, preset, search]);
    if (key === this.routeKey) return;
    this.routeKey = key;

    this.activeCategoryId = categoryId;
    this.activePreset = preset;
    this.filterForm.controls.search.setValue(search, { emitEvent: false });
    this.updateActiveCategoryName();
    if (categoryId) this.expandToCategory(categoryId);
    this.closeDetail();
    this.sheet = null;
    this.reload();
  }

  ngOnDestroy(): void {
    this.bsMoveModal?.hide();
    this.bsDeleteModal?.hide();
    this.destroy$.next();
    this.destroy$.complete();
  }


  can(policy: string): boolean {
    return this.perms.policy(policy);
  }

  /** Load the first page with the current filters. */
  reload(): void {
    this.triggerLoad(null, 'Next');
  }

  private triggerLoad(cursor: string | null, direction: 'Next' | 'Previous'): void {
    this.isLoading = true;
    this.errorMessage = null;
    this.accessDenied = false;
    // Selected files that are no longer on screen would end up in the ZIP unnoticed.
    this.clearSelection();
    this.loadTrigger$.next({ cursor, direction });
  }

  private buildRequest(
    cursor: string | null, direction: 'Next' | 'Previous'
  ): Observable<CursorPagedResult<FileListItemResponse>> {
    const value = this.filterForm.getRawValue();
    const filter: FileFilterRequest = {
      search:     value.search.trim() || undefined,
      extension:  value.extension || undefined,
      sortBy:     value.sortBy !== 'default' ? value.sortBy : undefined,
      dateFilter: value.dateFilter !== 'any' ? value.dateFilter : undefined,
      tags:       value.tags.length ? value.tags : undefined,
      preset:     this.activePreset,
      pageSize:   this.pageSize,
      cursor:     cursor ?? undefined,
      direction,
    };

    return this.activeCategoryId
      ? this.filesService.getByCategory(this.activeCategoryId, filter)
      : this.filesService.search(filter);
  }

private buildForm(): void {
  this.filterForm = this.fb.group({
    search:          new FormControl('',        { nonNullable: true }),
    extension:       new FormControl('',        { nonNullable: true }),
    sortBy:          new FormControl('default', { nonNullable: true }),
    dateFilter:      new FormControl('any',     { nonNullable: true }),
    tags:            new FormControl<string[]>([], { nonNullable: true }),
  });
}

  // ── Data loading ───────────────────────────────────────────────────────────
  private loadCategories(): void {
    this.categoriesService.getFlatList().pipe(takeUntil(this.destroy$)).subscribe({
      next: (cats) => {
        this.categories = cats;
        this.updateActiveCategoryName();
        if (this.activeCategoryId) this.expandToCategory(this.activeCategoryId);
        this.cdr.markForCheck();
      },
      error: () => {},
    });

    this.categoriesService.getTree().pipe(takeUntil(this.destroy$)).subscribe({
      next: (tree) => {
        this.categoryTree = tree;
        this.cdr.markForCheck();
      },
      error: () => {
        this.errorMessage = 'Failed to load folder tree.';
        this.cdr.markForCheck();
      },
    });
  }



  // ── Star ───────────────────────────────────────────────────────────────────

  toggleStar(file: FileListItemResponse): void {

    const newValue = !file.starred;

    // Optimistic update — UI reacts instantly without waiting for the server
    file.starred = newValue;
    if (this.detailFile?.fileId === file.fileId) {
      this.detailFile.starred = newValue;
    }
    this.cdr.markForCheck();

    this.filesService.setStarred(file.fileId, newValue)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        error: () => {
          // Roll back on failure
          file.starred = !newValue;
          if (this.detailFile?.fileId === file.fileId) {
            this.detailFile.starred = !newValue;
          }
          this.showError('Could not update star. Please try again.');
          this.cdr.markForCheck();
        },
      });
  }

  // ── Detail panel ───────────────────────────────────────────────────────────

  openDetail(file: FileListItemResponse): void {
    if (this.detailFile?.fileId === file.fileId) {
      this.closeDetail();
      return;
    }
    this.cancelEditDetail();
    this.detailFile = file;
    this.cdr.markForCheck();
  }

  closeDetail(): void {
    this.detailFile = null;
    this.isEditingDetail = false;
    this.cdr.markForCheck();
  }

  startEditDetail(): void {
    if (!this.detailFile) return;
    this.editDescription = this.detailFile.description ?? '';
    this.editTags = [...(this.detailFile.tags ?? [])];
    this.newTagInput = '';
    this.isEditingDetail = true;
    this.cdr.markForCheck();
  }

  cancelEditDetail(): void {
    this.isEditingDetail = false;
    this.editDescription = '';
    this.editTags = [];
    this.newTagInput = '';
    this.cdr.markForCheck();
  }

  saveDetail(): void {
    if (!this.detailFile) return;
    this.addTag();
    this.isSavingDetail = true;
    this.cdr.markForCheck();

    this.filesService.updateMetadata(this.detailFile.fileId, {
      description: this.editDescription,
      tags: this.editTags,
    }).pipe(takeUntil(this.destroy$)).subscribe({
      next: (updated) => {
        if (this.detailFile) {
          this.detailFile.description = updated.description;
          this.detailFile.tags = updated.tags;
        }
        this.isSavingDetail = false;
        this.isEditingDetail = false;
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.showError(err?.error?.message ?? 'Failed to save metadata.');
        this.isSavingDetail = false;
        this.cdr.markForCheck();
      },
    });
  }

  addTag(): void {
    const tag = this.newTagInput.replace(/,/g, '').trim();
    if (tag && !this.editTags.includes(tag)) {
      this.editTags.push(tag);
    }
    this.newTagInput = '';
    this.cdr.markForCheck();
  }

  removeTag(index: number): void {
    this.editTags.splice(index, 1);
    this.cdr.markForCheck();
  }

  // ── Delete ─────────────────────────────────────────────────────────────────

  confirmDelete(file: FileListItemResponse): void {
    this.fileToDelete = file;
    this.cdr.markForCheck();

    this.bsDeleteModal = this.showBootstrapModal('deleteConfirmModal');
  }

  executeDelete(): void {
    if (!this.fileToDelete) return;
    this.isDeleting = true;
    this.cdr.markForCheck();

    this.filesService.delete(this.fileToDelete.fileId).pipe(takeUntil(this.destroy$)).subscribe({
      next: () => {
        const id = this.fileToDelete!.fileId;
        this.files = this.files.filter((f) => f.fileId !== id);
        this.selectedFileIds.delete(id);
        if (this.detailFile?.fileId === id) this.closeDetail();
        this.totalCount = Math.max(0, this.totalCount - 1);
        this.isDeleting = false;
        this.fileToDelete = null;
        this.bsDeleteModal?.hide();
        if (this.files.length === 0) this.reload();
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.showError(err?.error?.message ?? 'Failed to delete file.');
        this.isDeleting = false;
        this.cdr.markForCheck();
      },
    });
  }

  // ── Rename ─────────────────────────────────────────────────────────────────

  startRename(file: FileListItemResponse): void {
    this.renameValue = file.originalFileName.slice(0, file.originalFileName.length - this.extensionOf(file).length);
    this.renamingFileId = file.fileId;
    this.cdr.markForCheck();

    setTimeout(() => {
      this.renameInputRef?.nativeElement.focus();
      this.renameInputRef?.nativeElement.select();
    }, 0);
  }

  commitRename(file: FileListItemResponse): void {
    // Enter commits and then blurs the field, which would send it a second time.
    if (this.renamingFileId !== file.fileId || this.isRenaming) return;

    const newName = (this.renameValue ?? '').trim();
    if (!newName || newName + this.extensionOf(file) === file.originalFileName) {
      this.cancelRename();
      return;
    }

    this.isRenaming = true;
    this.cdr.markForCheck();

    this.filesService.rename(file.fileId, newName + this.extensionOf(file))
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (updated) => {
          // The server may have adjusted the name ("name (2).pdf").
          file.originalFileName = updated.originalFileName;
          file.relativePath = updated.relativePath;
          this.isRenaming = false;
          this.cancelRename();
        },
        error: (err) => {
          this.showError(err?.error?.message ?? 'Rename failed. Please try again.');
          this.isRenaming = false;
          this.cancelRename();
        },
      });
  }

  extensionOf(file: FileListItemResponse): string {
    const dot = file.originalFileName.lastIndexOf('.');
    return dot > 0 ? file.originalFileName.slice(dot) : '';
  }

  cancelRename(): void {
    this.renamingFileId = null;
    this.renameValue = '';
    this.cdr.markForCheck();
  }

  // Move
  get filteredMoveTree(): CategoryTreeNode[] {
    const term = this.moveCategorySearch.trim().toLowerCase();
    if (!term) return this.categoryTree;
    return this.filterTree(this.categoryTree, term);
  }

  private filterTree(nodes: CategoryTreeNode[], term: string): CategoryTreeNode[] {
    const result: CategoryTreeNode[] = [];
    for (const node of nodes) {
      const nameMatch = node.name.toLowerCase().includes(term);
      const filteredChildren = this.filterTree(node.children ?? [], term);
      if (nameMatch || filteredChildren.length) {
        result.push({ ...node, children: filteredChildren });
      }
    }
    return result;
  }


  // ── Scan ───────────────────────────────────────────────────────────────────

  /** Camera or photo, works on every device. */
  openDocumentScan(): void {
    this.router.navigate(['/scan'], { queryParams: { categoryId: this.activeCategoryId } });
  }

  /** Scanner connected to this PC, through the local scanner agent. */
  openScanDialog(): void {
    const ref = this.modalService.open(ScanDialogComponent, {
      size: 'lg',
      centered: true,
      backdrop: 'static'
    });

    ref.componentInstance.categories = this.categories;
    ref.componentInstance.preSelectedCategoryId = this.activeCategoryId;

    ref.componentInstance.scanSaved
      .pipe(takeUntil(this.destroy$))
      .subscribe((event: { fileId: string; fileName: string; categoryId: number }) => {
        ref.close();
        this.showCategory(event.categoryId);
      });

    ref.result.then(() => {}, () => {});
  }

  /** Go to the category a new file was saved in, or refresh when it is already open. */
  private showCategory(categoryId: number): void {
    if (categoryId && categoryId !== this.activeCategoryId) {
      this.router.navigate(['/files/category', categoryId]);
    } else {
      this.reload();
    }
  }

  // ── Move ───────────────────────────────────────────────────────────────────

  openMoveModal(file: FileListItemResponse): void {
    this.fileToMove = file;
    this.moveTargetCategoryId = null;   // clear previous selection
    this.moveCategorySearch = '';
    this.cdr.markForCheck();

    this.bsMoveModal = this.showBootstrapModal('moveFileModal');
  }

  selectMoveTarget(categoryId: number): void {
    this.moveTargetCategoryId = categoryId;
    this.cdr.markForCheck();
  }

  executeMove(): void {
    if (!this.fileToMove || !this.moveTargetCategoryId) return;
    if (this.moveTargetCategoryId === this.fileToMove.categoryId) return;

    this.isMoving = true;
    this.cdr.markForCheck();

    this.filesService.move(this.fileToMove.fileId, this.moveTargetCategoryId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (updated) => {
          const target = this.categories.find(c => c.categoryId === updated.categoryId);
          for (const file of [this.fileToMove!, this.detailFile]) {
            if (file?.fileId !== updated.fileId) continue;
            file.categoryId       = updated.categoryId;
            file.categoryName     = target?.name ?? updated.categoryName;
            file.relativePath     = updated.relativePath;
            file.originalFileName = updated.originalFileName;
          }

          // A category page also lists its subcategories, so ask the server what stays.
          if (this.activeCategoryId) this.reload();

          this.isMoving = false;
          this.fileToMove = null;
          this.moveTargetCategoryId = null;
          this.bsMoveModal?.hide();
          this.cdr.markForCheck();
        },
        error: (err) => {
          this.showError(err?.error?.message ?? 'Failed to move file. Please try again.');
          this.isMoving = false;
          this.cdr.markForCheck();
        },
      });
  }


onRetryExtraction(file: FileListItemResponse): void {
  this.filesService.retryExtraction(file.fileId).subscribe({
    next: () => {
      file.extractionStatus = 'Pending';
      if (this.detailFile?.fileId === file.fileId) {
        this.detailFile.extractionStatus = 'Pending';
      }
      this.cdr.markForCheck();
      this.alert.success('Extraction queued.', { autoClose: true, keepAfterRouteChange: true });
    },
    error: (err) => {
      this.alert.error(
        err?.error?.message ?? 'Could not queue extraction.',
        { autoClose: true }
      );
    }
  });
}




  // ── Multi-select ───────────────────────────────────────────────────────────

  get allSelected(): boolean {
    return this.files.length > 0 && this.files.every((f) => this.selectedFileIds.has(f.fileId));
  }

  get someSelected(): boolean {
    return this.selectedFileIds.size > 0 && !this.allSelected;
  }

  toggleSelectAll(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    if (checked) {
      this.files.forEach((f) => this.selectedFileIds.add(f.fileId));
    } else {
      this.clearSelection();
    }
    this.cdr.markForCheck();
  }

  toggleSelectFile(fileId: number, event: Event): void {
    event.stopPropagation();
    if (this.selectedFileIds.has(fileId)) {
      this.selectedFileIds.delete(fileId);
    } else {
      this.selectedFileIds.add(fileId);
    }
    this.cdr.markForCheck();
  }

  isSelected(fileId: number): boolean {
    return this.selectedFileIds.has(fileId);
  }

  clearSelection(): void {
    this.selectedFileIds.clear();
    this.selectMode = false;
    this.cdr.markForCheck();
  }

  downloadSelectedAsZip(): void {
    if (this.selectedFileIds.size === 0) return;
    this.isZipping = true;
    this.cdr.markForCheck();

    const ids = Array.from(this.selectedFileIds);
    this.filesService.downloadZip(ids).pipe(takeUntil(this.destroy$)).subscribe({
      next: (blob) => {
        saveBlob(blob, 'files.zip');
        this.isZipping = false;
        this.cdr.markForCheck();
      },
      error: (err) => {
        this.showError(err?.error?.message ?? 'Failed to create ZIP archive. Please try again.');
        this.isZipping = false;
        this.cdr.markForCheck();
      },
    });
  }

  
  openUpload(): void {
    if (!this.can('files.Create')) return;
    this.sheet = null;
    this.showUploadModal = true;
    this.cdr.markForCheck();
  }

  onFileUploaded(categoryId: number): void {
    this.showUploadModal = false;
    this.showCategory(categoryId);
  }

  openNewCategory(parent?: CategoryTreeNode): void {
    this.sidebarCtxVisible = false;
    this.sheet = null;

    const ref = this.modalService.open(AddeditCategoryComponent, {
      size: 'md',
      centered: true,
      backdrop: 'static',
    });

    ref.componentInstance.categoryId = undefined;
    ref.componentInstance.presetParentId = parent?.categoryId;

    ref.result.then(
      () => this.categoriesService.notifyCategoriesChanged(),
      () => { /* dismissed */ },
    );
  }

  editCategory(node: CategoryTreeNode): void {
    this.sheet = null;
    const ref = this.modalService.open(AddeditCategoryComponent, { size: 'md', centered: true, backdrop: 'static' });
    ref.componentInstance.categoryId = node.categoryId;
    ref.result.then(
      (result) => {
        this.categoriesService.notifyCategoriesChanged();
        if (result === 'deleted' && this.activeCategoryId === node.categoryId) this.router.navigate(['/files']);
      },
      () => { /* dismissed */ },
    );
  }

  // ── Navigation ─────────────────────────────────────────────────────────────

  selectCategory(category: CategoryTreeNode): void {
    this.router.navigate(['/files/category', category.categoryId]);
  }

  toggleFolder(categoryId: number, event: Event): void {
    event.stopPropagation();

    const wasExpanded = this.expandedFolders.has(categoryId);

    // Accordion behaviour: collapse every other folder and expand only the
    // one that was just clicked (plus its ancestor chain, so the path to it
    // stays visible). Clicking an already-expanded folder just closes it.
    this.expandedFolders.clear();

    if (!wasExpanded) {
      for (const id of [...this.ancestorsOf(categoryId), categoryId]) {
        this.expandedFolders.add(id);
      }
    }

    this.cdr.markForCheck();
  }

  clearFilters(): void {
    this.filterForm.reset(
      { search: '', extension: '', sortBy: 'default', dateFilter: 'any', tags: [] },
      { emitEvent: false }
    );
    this.reload();
  }

  downloadFile(file: FileListItemResponse): void {
    this.filesService.download(file.fileId).subscribe({
      next: (blob) => saveBlob(blob, file.originalFileName),
      error: (err) => this.showError(err?.error?.message ?? `Failed to download "${file.originalFileName}".`),
    });
  }

goToNextPage(): void {
  if (this.nextCursor) this.triggerLoad(this.nextCursor, 'Next');
}

goToPreviousPage(): void {
  if (this.previousCursor) this.triggerLoad(this.previousCursor, 'Previous');
}

  canPreview(file: FileListItemResponse): boolean {
    return PREVIEWABLE.includes(file.extension?.toLowerCase() ?? '');
  }

  openPreview(file: FileListItemResponse, event?: Event): void {
    event?.stopPropagation();
    if (!this.canPreview(file)) return;
    this.previewFile = file;
    this.cdr.markForCheck();
  }

  /** A tap on a file: select it in select mode, else show it. */
  onFileTap(file: FileListItemResponse, event: MouseEvent): void {
    if (this.renamingFileId === file.fileId) return;
    if (this.selectMode) {
      this.toggleSelectFile(file.fileId, event);
    } else if (this.canPreview(file)) {
      this.openPreview(file, event);
    } else if (this.detailFile?.fileId !== file.fileId) {
      this.openDetail(file);
    }
  }

  openFileSheet(file: FileListItemResponse, event: Event): void {
    event.stopPropagation();
    this.sheetFile = file;
    this.sheet = 'actions';
  }

  startSelect(file?: FileListItemResponse): void {
    this.selectMode = true;
    if (file) this.selectedFileIds.add(file.fileId);
  }

  closePreview(): void {
    this.previewFile = null;
    this.cdr.markForCheck();
  }


  onSidebarContextMenu(event: MouseEvent, node: CategoryTreeNode): void {
  event.preventDefault();
  event.stopPropagation();
  this.sidebarCtxNode = node;
  this.sidebarCtxX = event.clientX;
  this.sidebarCtxY = event.clientY;
  this.sidebarCtxVisible = true;
  // Clamp to viewport after paint
  setTimeout(() => {
    const menu = document.querySelector('.sidebar-ctx-menu') as HTMLElement;
    if (!menu) return;
    const vw = window.innerWidth;
    const vh = window.innerHeight;
    if (this.sidebarCtxX + menu.offsetWidth  > vw) this.sidebarCtxX = vw - menu.offsetWidth  - 8;
    if (this.sidebarCtxY + menu.offsetHeight > vh) this.sidebarCtxY = vh - menu.offsetHeight - 8;
    this.cdr.markForCheck();
  });
}

  // ── Private helpers ────────────────────────────────────────────────────────

  private showError(message: string): void {
    this.alert.error(message, { autoClose: true });
  }

  /** The modals of this page are plain Bootstrap ones, its script is loaded globally. */
  private showBootstrapModal(id: string): any {
    const element = document.getElementById(id);
    const modal = element && (window as any).bootstrap?.Modal.getOrCreateInstance(element);
    modal?.show();
    return modal;
  }

  private updateActiveCategoryName(): void {
    const cat = this.categories.find((c) => c.categoryId === this.activeCategoryId);
    this.activeCategoryName = cat?.fullLabel ?? '';
  }

  private handleResult(result: CursorPagedResult<FileListItemResponse>): void {
    this.files = result.data;
    this.nextCursor = result.nextCursor ?? null;
    this.previousCursor = result.previousCursor ?? null;
    this.totalCount = result.totalCount;
    this.isLoading = false;
    this.cdr.markForCheck();
  }

private handleError(err: any): void {
  if (err?.status === 403) {
    this.accessDenied = true;
    this.errorMessage = null;
  } else {
    this.accessDenied = false;
    this.errorMessage = err?.error?.message ?? 'Failed to load files. Please try again.';
  }
  this.isLoading = false;
  this.cdr.markForCheck();
}

  /** Shortcuts above the list on a phone: the subcategories of where you are. */
  get folderChips(): CategoryTreeNode[] {
    if (!this.activeCategoryId) return this.categoryTree;
    return this.findNode(this.categoryTree, this.activeCategoryId)?.children ?? [];
  }

  get parentCategoryId(): number | null {
    return this.categories.find(c => c.categoryId === this.activeCategoryId)?.parentId ?? null;
  }

  private findNode(nodes: CategoryTreeNode[], id: number): CategoryTreeNode | null {
    for (const node of nodes) {
      const found = node.categoryId === id ? node : this.findNode(node.children ?? [], id);
      if (found) return found;
    }
    return null;
  }

  trackByCategoryId(_: number, category: CategoryTreeNode): number { return category.categoryId; }
  trackByFileId(_: number, file: FileListItemResponse): number { return file.fileId; }

  getFileIcon(extension: string): string {
    const map: Record<string, string> = {
      '.pdf':  'file-pdf',
      '.docx': 'file-word',
      '.doc':  'file-word',
      '.xlsx': 'file-excel',
      '.xls':  'file-excel',
      '.png':  'file-image',
      '.jpg':  'file-image',
      '.jpeg': 'file-image',
    };
    return map[extension?.toLowerCase()] ?? 'file';
  }

  getFileIconBg(extension: string): string {
    const map: Record<string, string> = {
      '.pdf':  'text-white bg-danger bg-opacity-75',
      '.docx': 'text-white bg-primary bg-opacity-75',
      '.doc':  'text-white bg-primary bg-opacity-75',
      '.xlsx': 'text-white bg-success bg-opacity-75',
      '.xls':  'text-white bg-success bg-opacity-75',
      '.png':  'text-white bg-info bg-opacity-75',
      '.jpg':  'text-white bg-info bg-opacity-75',
      '.jpeg': 'text-white bg-info bg-opacity-75',
    };
    return map[extension?.toLowerCase()] ?? 'text-white bg-secondary bg-opacity-75';
  }

  getExtensionBadge(extension: string): string {
    const map: Record<string, string> = {
      '.pdf':  'bg-danger-subtle text-danger',
      '.docx': 'bg-primary-subtle text-primary',
      '.doc':  'bg-primary-subtle text-primary',
      '.xlsx': 'bg-success-subtle text-success',
      '.xls':  'bg-success-subtle text-success',
      '.png':  'bg-info-subtle text-info',
      '.jpg':  'bg-info-subtle text-info',
      '.jpeg': 'bg-info-subtle text-info',
    };
    return map[extension?.toLowerCase()] ?? 'bg-light text-secondary';
  }

  formatBytes(bytes: number): string {
    if (bytes === 0) return '0 B';
    const k = 1024;
    const sizes = ['B', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return `${parseFloat((bytes / Math.pow(k, i)).toFixed(1))} ${sizes[i]}`;
  }

  /** Number of filters behind the filter button; the search field is always visible. */
  get activeFilterCount(): number {
    const v = this.filterForm.getRawValue();
    return [v.extension, v.tags.length, v.dateFilter !== 'any', v.sortBy !== 'default'].filter(Boolean).length;
  }

  get hasActiveFilters(): boolean {
    return this.activeFilterCount > 0 || !!this.filterForm.controls.search.value.trim();
  }

  // ── Preset helpers ─────────────────────────────────────────────────────────

  get pageTitle(): string {
    switch (this.activePreset) {
      case 'Starred':      return 'Starred Files';
      case 'Spreadsheets': return 'Spreadsheets';
      case 'Images':       return 'Images';
      case 'Scanned':      return 'Searchable Files (OCR)';
      case 'Scanner':      return 'Scanned Files';
      default:             return this.activeCategoryName || 'All Files';
    }
  }

  get pageIcon(): string {
    switch (this.activePreset) {
      case 'Starred':      return 'star';
      case 'Spreadsheets': return 'table-2';
      case 'Images':       return 'image';
      case 'Scanned':      return 'text-search';
      case 'Scanner':      return 'scan-text';
      default:             return 'files';
    }
  }

  // ── Category tree expansion ────────────────────────────────────────────────

  private expandToCategory(categoryId: number): void {
    for (const id of [...this.ancestorsOf(categoryId), categoryId]) {
      this.expandedFolders.add(id);
    }
    this.cdr.markForCheck();
  }

  private ancestorsOf(categoryId: number): number[] {
    const ancestors: number[] = [];
    let node = this.categories.find(c => c.categoryId === categoryId);
    while (node?.parentId != null) {
      ancestors.push(node.parentId);
      const parentId: number = node.parentId;
      node = this.categories.find(c => c.categoryId === parentId);
    }
    return ancestors;
  }
}
