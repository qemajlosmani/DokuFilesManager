import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ThemeComponent } from './theme.component';
import { FooterComponent } from './footer/footer.component';
import { HeaderComponent } from './header/header.component';
import { SidebarComponent } from './sidebar/sidebar.component';
import { NgbModule } from '@ng-bootstrap/ng-bootstrap';
import { SimplebarAngularModule } from 'simplebar-angular';
import { AppRoutingModule } from '../app-routing.module';
import { LucideAngularModule, icons } from 'lucide-angular';
import { ContextMenuComponent } from '../shared/context-menu/context-menu.component';
import { ConfirmcategoryDeleteComponent } from '../features/categories/confirmcategory-delete/confirmcategory-delete.component';
import { AppSettingsComponent } from '../features/settings/pages/app-settings/app-settings.component';
import { AlertComponent } from '../shared/alert/alert.component';
import { UserProfileComponent } from '../features/users/pages/user-profile/user-profile.component';
import { SharedModule } from '../shared/shared.module';
import { MobileNavComponent } from './mobile-nav/mobile-nav.component';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';

@NgModule({
  declarations: [
    ThemeComponent,
    FooterComponent,
    HeaderComponent,
    SidebarComponent,
    ContextMenuComponent,
    ConfirmcategoryDeleteComponent,
    AppSettingsComponent,
    AlertComponent,
    UserProfileComponent,
    MobileNavComponent
  ],
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    AppRoutingModule,
    NgbModule,
    SharedModule,
    SimplebarAngularModule,
    LucideAngularModule.pick(icons)
  ]
})
export class ThemeModule { }
