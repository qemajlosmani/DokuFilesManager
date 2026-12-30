import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { DashboardComponent } from './dashboard/dashboard.component';
import { FilesListComponent } from './files/pages/files-list/files-list.component';
import { UsersManagementComponent } from './users/pages/users-management/users-management.component';
import { GroupsManagementComponent } from './users/pages/groups-management/groups-management.component';
import { DocumentScanComponent } from './scanner/document-scan/document-scan.component';

const routes: Routes = [
  { path: '', component: DashboardComponent },
  { path: 'files', component: FilesListComponent },
  { path: 'files/category/:categoryId', component: FilesListComponent },
  {
    path: 'scan',
    component: DocumentScanComponent,
    canDeactivate: [(scan: DocumentScanComponent) => scan.canLeave()],
  },
  { path: 'users', component: UsersManagementComponent },
  { path: 'groups', component: GroupsManagementComponent },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class FeaturesRoutingModule { }
