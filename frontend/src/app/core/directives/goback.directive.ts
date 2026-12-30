import { Directive, HostListener, Input, ElementRef } from '@angular/core';
import { Location } from '@angular/common';

@Directive({
  selector: '[appGoBack]',
  standalone: false
})
export class GoBackDirective {
  @Input() appGoBack: number | null = null;

  constructor(private location: Location, private el: ElementRef<HTMLElement>) {}

  @HostListener('click', ['$event'])
  onClick(event: MouseEvent) {
    if ((this.el.nativeElement.tagName || '').toLowerCase() === 'a') {
      event.preventDefault();
    }

    const steps = this.appGoBack ?? -1;
    if (steps === -1) {
      this.location.back();
    } else {
      this.location.historyGo(steps);
    }
  }
}
