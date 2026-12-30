import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LucideAngularModule, icons } from 'lucide-angular';
import { AppCanDirective } from '../core/directives/app-can.directive';
import { BottomSheetComponent } from './bottom-sheet/bottom-sheet.component';

/** Pieces used by both the eagerly loaded theme and the lazily loaded features. */
@NgModule({
  declarations: [AppCanDirective, BottomSheetComponent],
  imports: [CommonModule, LucideAngularModule.pick(icons)],
  exports: [AppCanDirective, BottomSheetComponent],
})
export class SharedModule { }
