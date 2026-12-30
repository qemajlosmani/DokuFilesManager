import { AfterViewInit, ChangeDetectorRef, Component, ElementRef, Input, ViewChild } from '@angular/core';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';
import { CategoryListItem } from '../../../core/models/categories.model';
import { PermissionsService } from '../../../core/services/permissions.service';
import { CategoryService } from '../../../core/services/categories.service';

interface CategoryForm {
  name: string;
  parentId: number | null;
  description: string;
}

@Component({
  selector: 'app-addedit-category',
  standalone: false,
  templateUrl: './addedit-category.component.html',
  styleUrl: './addedit-category.component.scss',
})
export class AddeditCategoryComponent implements AfterViewInit {

  @Input() categoryId?: number;
  @Input() presetParentId?: number;

  @ViewChild('nameInput') nameInputRef?: ElementRef<HTMLInputElement>;

  form: CategoryForm = { name: '', parentId: null, description: '' };

  // Full flat list from the API
  parentOptions: CategoryListItem[] = [];

  // Without the category itself and everything below it.
  // Computed once after both the flat list and the category data are loaded.
  filteredParentOptions: CategoryListItem[] = [];

  isLoading = false;
  saving = false;
  submitted = false;
  confirmingDelete = false;
  errorMessage = '';

  constructor(
    private activeModal: NgbActiveModal,
    private categoryService: CategoryService,
    private cdr: ChangeDetectorRef,
    private perms: PermissionsService,
  ) {}

  ngOnInit(): void {
    this.categoryService.getFlatList().subscribe({
      next: (list) => {
        this.parentOptions = list;
        if (!this.categoryId && this.presetParentId != null) {
          this.form.parentId = this.presetParentId;
        }
        this.rebuildFilteredOptions();
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Could not load the categories.';
        this.cdr.detectChanges();
      },
    });

    if (this.categoryId) {
      this.isLoading = true;

      this.categoryService.getById(this.categoryId).subscribe({
        next: (cat) => {
          this.form = {
            name: cat.name ?? '',
            parentId: cat.parentId ?? null,
            description: cat.description ?? '',
          };

          this.isLoading = false;
          this.rebuildFilteredOptions();
          this.cdr.detectChanges();
          this.focusNameInput();
        },
        error: () => {
          this.isLoading = false;
          this.errorMessage = 'Could not load category data.';
          this.cdr.detectChanges();
        },
      });
    }
  }

  ngAfterViewInit(): void {
    // New-category form renders straight away; edit mode focuses once the
    // loading spinner is replaced by the form (see getById's next handler
    // and the isLoading toggle above - both call focusNameInput()).
    if (!this.categoryId) {
      this.focusNameInput();
    }
  }

  /** Puts the cursor in the Name field as soon as it's actually in the DOM. */
  private focusNameInput(): void {
    setTimeout(() => this.nameInputRef?.nativeElement?.focus(), 0);
  }

  /** Enter in the Name field saves the category, same as clicking Save. */
  onNameEnter(event: Event): void {
    event.preventDefault();
    this.save();
  }

  save(): void {
    this.submitted = true;
    this.errorMessage = '';

    if (!this.form.name?.trim()) return;

    this.saving = true;

    const payload = {
      name: this.form.name.trim(),
      // ng-select sets the value to undefined when cleared — normalise to null
      parentId: this.form.parentId ?? null,
      // An empty text clears the description, leaving it out would keep the old one
      description: this.form.description?.trim() ?? '',
    };

    const request$ = this.categoryId
      ? this.categoryService.update(this.categoryId, { ...payload, changeParent: true })
      : this.categoryService.create(payload);

    request$.subscribe({
      next: (result) => this.activeModal.close(result),
      error: (err) => {
        this.saving = false;
        this.errorMessage = err?.error?.message ?? 'An error occurred. Please try again.';
        this.cdr.detectChanges();
      },
    });
  }

  get canDelete(): boolean {
    return !!this.categoryId && this.perms.policy('categories.Delete');
  }

  /** The first press asks, the second one deletes. */
  delete(): void {
    if (!this.confirmingDelete) {
      this.confirmingDelete = true;
      return;
    }

    this.saving = true;
    this.categoryService.delete(this.categoryId!).subscribe({
      next: () => this.activeModal.close('deleted'),
      error: (err) => {
        this.saving = false;
        this.confirmingDelete = false;
        this.errorMessage = err?.error?.message ?? 'Could not delete category. Make sure it is empty.';
        this.cdr.detectChanges();
      },
    });
  }

  dismiss(): void {
    this.activeModal.dismiss();
  }

  // -------------------------------------------------------------------------
  // Helpers
  // -------------------------------------------------------------------------

  private rebuildFilteredOptions(): void {
    // A category cannot be moved into itself or into one of its own subcategories.
    const blocked = new Set<number>(this.categoryId ? [this.categoryId] : []);
    // The list is in tree order, so a parent always comes before its children.
    for (const c of this.parentOptions) {
      if (c.parentId !== null && blocked.has(c.parentId)) blocked.add(c.categoryId);
    }
    this.filteredParentOptions = this.parentOptions.filter(c => !blocked.has(c.categoryId));
  }
}
