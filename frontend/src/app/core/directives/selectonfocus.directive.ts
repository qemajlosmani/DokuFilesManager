import { Directive, HostListener, ElementRef } from '@angular/core';

@Directive({
  selector: '[appSelectOnFocus]',
  standalone: false
})
export class SelectOnFocusDirective {
  constructor(private el: ElementRef) {}

  @HostListener('focus')
  onFocus() {
    setTimeout(() => {
      this.el.nativeElement.select();
    }, 0);
  }

  @HostListener('click')
  onClick() {
    this.el.nativeElement.select();
  }
}
