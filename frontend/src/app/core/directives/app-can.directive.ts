import {
  Directive, Input, ElementRef, Renderer2, OnDestroy, OnInit,
  TemplateRef, ViewContainerRef, Optional
} from '@angular/core';
import { combineLatest, Subscription } from 'rxjs';
import { PermissionsService } from '../services/permissions.service';


type Mode = 'any'|'all';
type DenyStrategy = 'auto'|'disable'|'hide'|'remove'|'readonly'|'none';

@Directive({
  standalone: false,
  selector: '[appCan]'
})
export class AppCanDirective implements OnInit, OnDestroy {
  private sub?: Subscription;
  private policies: string[] = [];
  private mode: Mode = 'any';
  private whenDenied: DenyStrategy = 'auto';
  private invert = false;
  private embedded = false;
  private ready = false;

  @Input('appCan')
  set setPolicies(value: string|string[]) {
    this.policies = Array.isArray(value) ? value : [value];
    this.evaluateAndApply();
  }

  @Input()
  set appCanMode(value: Mode) {
    this.mode = (value || 'any');
    this.evaluateAndApply();
  }

  @Input()
  set appCanWhenDenied(value: DenyStrategy) {
    this.whenDenied = (value || 'auto');
    this.evaluateAndApply();
  }

  @Input()
  set appCanInvert(value: boolean) {
    this.invert = !!value;
    this.evaluateAndApply();
  }

  constructor(
    private perms: PermissionsService,
    private r: Renderer2,
    @Optional() private tpl: TemplateRef<any>,
    @Optional() private vcr: ViewContainerRef,
    @Optional() private hostEl: ElementRef<HTMLElement>
  ) {}

  ngOnInit() {
    this.sub = combineLatest([this.perms.isReady(), this.perms.isLoading()])
      .subscribe(([ready, loading]) => {
        this.ready = ready && !loading;
        this.evaluateAndApply();
      });
  }

  ngOnDestroy() { this.sub?.unsubscribe(); }

  private isStructural(): boolean { return !!this.tpl; }
  private isAttribute(): boolean  { return !this.tpl && !!this.hostEl; }

  private computeAllowed(canEvaluate: boolean): boolean {
    const allowed = canEvaluate
      ? (this.policies.length === 0
          ? true
          : (this.mode === 'all'
              ? this.policies.every(p => this.perms.policy(p))
              : this.policies.some(p => this.perms.policy(p))))
      : false;
    return this.invert ? !allowed : allowed;
  }

  private evaluateAndApply() {
    const allowed = this.computeAllowed(this.ready);
    if (this.isStructural()) this.applyStructural(allowed);
    else if (this.isAttribute()) this.applyAttribute(allowed);
  }

  private applyStructural(allowed: boolean) {
    if (allowed) {
      if (!this.embedded) {
        this.vcr!.clear();
        this.vcr!.createEmbeddedView(this.tpl!);
        this.embedded = true;
      }
    } else {
      if (this.embedded) {
        this.vcr!.clear();
        this.embedded = false;
      }
    }
  }

  private applyAttribute(allowed: boolean) {
    const el = this.hostEl!.nativeElement;

    // reset
    this.r.removeClass(el, 'is-disabled');
    this.r.removeClass(el, 'is-hidden');
    this.r.removeAttribute(el, 'aria-disabled');
    this.setBool(el, 'disabled', false);
    this.setBool(el as any, 'readOnly', false);
    this.r.setStyle(el, 'display', null);

    if (allowed) return;

    const strategy = this.whenDenied === 'auto' ? this.inferStrategy(el) : this.whenDenied;

    switch (strategy) {
      case 'disable':
        this.setBool(el, 'disabled', true);
        this.r.setAttribute(el, 'aria-disabled', 'true');
        this.r.addClass(el, 'is-disabled');
        break;
      case 'readonly':
        if ('readOnly' in (el as any)) {
          this.setBool(el as any, 'readOnly', true);
          this.r.addClass(el, 'is-disabled');
        } else {
          this.setBool(el, 'disabled', true);
          this.r.addClass(el, 'is-disabled');
        }
        break;
      case 'hide':
      case 'remove': // emulate removal for attribute usage
        this.r.setStyle(el, 'display', 'none');
        this.r.addClass(el, 'is-hidden');
        break;
      case 'none':
        break;
    }
  }

  private setBool(el: HTMLElement, prop: 'disabled'|'readOnly', value: boolean) {
    if (prop in el) this.r.setProperty(el, prop, value);
    else if (value) this.r.setAttribute(el, prop, '');
    else this.r.removeAttribute(el, prop);
  }

  private inferStrategy(el: HTMLElement): DenyStrategy {
    const canDisable =
      ('disabled' in el) ||
      ['BUTTON','INPUT','SELECT','TEXTAREA','FIELDSET','OPTGROUP','OPTION'].includes(el.tagName);
    if (canDisable) return 'disable';
    if ('readOnly' in (el as any)) return 'readonly';
    return 'hide';
  }
}
