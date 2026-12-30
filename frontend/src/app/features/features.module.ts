import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FeaturesRoutingModule } from './features-routing.module';
import { DashboardComponent } from './dashboard/dashboard.component';
import { LucideAngularModule, icons } from 'lucide-angular';
import { AddeditCategoryComponent } from './categories/addedit-category/addedit-category.component';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { NgSelectModule } from '@ng-select/ng-select';
import { FilesListComponent } from './files/pages/files-list/files-list.component';
import { FaIconLibrary, FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import { far } from '@fortawesome/free-regular-svg-icons';
import { fab } from '@fortawesome/free-brands-svg-icons';
import { FilePreviewModalComponent } from './files/pages/file-preview-modal/file-preview-modal.component';
import { PdfViewerModule } from 'ng2-pdf-viewer';
import { UploadFileModalComponent } from './files/pages/upload-file-modal/upload-file-modal.component';
import { ScanDialogComponent } from './scanner/scan-dialog/scan-dialog.component';
import { AppSettingsComponent } from './settings/pages/app-settings/app-settings.component';
import { SendFileEmailComponent } from './files/pages/send-file-email/send-file-email.component';
import { UsersManagementComponent } from './users/pages/users-management/users-management.component';
import { GroupsManagementComponent } from './users/pages/groups-management/groups-management.component';
import { SharedModule } from '../shared/shared.module';
import { CropEditorComponent } from './scanner/document-scan/crop-editor.component';
import { DocumentScanComponent } from './scanner/document-scan/document-scan.component';

@NgModule({
  declarations: [
    DashboardComponent,
    AddeditCategoryComponent,
    FilesListComponent,
    FilePreviewModalComponent,
    UploadFileModalComponent,
    ScanDialogComponent,
    DocumentScanComponent,
    CropEditorComponent,
    SendFileEmailComponent,
    UsersManagementComponent,
    GroupsManagementComponent,
    //AppSettingsComponent
  ],
  imports: [
    CommonModule,
    SharedModule,
    FeaturesRoutingModule,
    LucideAngularModule.pick(icons),
    FormsModule,
    ReactiveFormsModule,
    NgSelectModule,
    FontAwesomeModule,
    PdfViewerModule
  ]
})
export class FeaturesModule {
  constructor(library: FaIconLibrary) {
    library.addIconPacks(far, fab);
  }
}
