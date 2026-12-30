import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AccountRoutingModule } from './account-routing-module';
import { LoginComponent } from './login/login.component';
import { ReactiveFormsModule, FormsModule } from '@angular/forms';
import { LucideAngularModule, icons } from 'lucide-angular';
import { ForgotPasswordComponent } from './forgot-password/forgot-password.component';
import { ResetPasswordComponent } from './reset-password/reset-password.component';
import { AuthRightPanelComponent } from './auth-right-panel/auth-right-panel.component';
import { SetupComponent } from './setup/setup.component';
import { MfaloginconfirmComponent } from './mfaloginconfirm/mfaloginconfirm.component';


@NgModule({
  declarations: [
    LoginComponent,
    ForgotPasswordComponent,
    ResetPasswordComponent,
    AuthRightPanelComponent,
    SetupComponent,
    MfaloginconfirmComponent
  ],
  imports: [
    CommonModule,
    AccountRoutingModule,
    ReactiveFormsModule,
    FormsModule,
    LucideAngularModule.pick(icons),
  ]
})
export class AccountModule { }
