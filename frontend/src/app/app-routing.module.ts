import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ThemeComponent } from './theme/theme.component';
import { AuthGuard } from './core/guards/auth.guard';
import { SetupGuard } from './core/guards/setup.guard';

const routes: Routes = [
  { path: 'account', loadChildren: () => import('./account/account-module').then(m => m.AccountModule) },
  { path: '', component: ThemeComponent, canActivate: [SetupGuard, AuthGuard], loadChildren: () => import('./features/features.module').then(m => m.FeaturesModule) },
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
