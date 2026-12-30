import { ChangeDetectorRef, Component, Input, NgZone } from '@angular/core';
import { Router, NavigationStart } from '@angular/router';
import { Subscription } from 'rxjs';
import { Alert, AlertType } from './alert.model';
import { AlertService } from './alert.service';

@Component({
  selector: 'app-alert',
  standalone: false,
  templateUrl: './alert.component.html',
  styleUrl: './alert.component.scss',
})
export class AlertComponent {
  @Input() id = 'default-alert';
  @Input() fade = true;

  alerts: Alert[] = [];
  alertSubscription!: Subscription;
  routeSubscription!: Subscription;

  constructor(
    private router: Router,
    private alertService: AlertService,
    private zone: NgZone,
    private cdr: ChangeDetectorRef
  ) { }

  ngOnInit() {
    this.alertSubscription = this.alertService.onAlert(this.id)
      .subscribe(alert => {
        if (!alert.message) {
          this.alerts = this.alerts.filter(x => x.keepAfterRouteChange);
          this.alerts.forEach(x => delete x.keepAfterRouteChange);
          return;
        }

        this.alerts.push(alert);
        this.cdr.detectChanges();

        if (alert.autoClose) {
          this.zone.runOutsideAngular(() => {
            setTimeout(() => {
              this.zone.run(() => this.removeAlert(alert));
            }, 3000);
          });
        }
      });

    this.routeSubscription = this.router.events.subscribe(event => {
      if (event instanceof NavigationStart) {
        this.alertService.clear(this.id);
      }
    });
  }

  ngOnDestroy(): void {
    this.alertSubscription.unsubscribe();
    this.routeSubscription.unsubscribe();
  }

  removeAlert(alert: Alert) {
    if (!this.alerts.includes(alert)) return;

    if (this.fade) {
      this.alerts = this.alerts.map(x =>
        x === alert ? { ...x, fade: true } : x
      );
      this.cdr.detectChanges();

      this.zone.runOutsideAngular(() => {
        setTimeout(() => {
          this.zone.run(() => {
            this.alerts = this.alerts.filter(x => x !== alert);
            this.cdr.detectChanges();
          });
        }, 400);
      });
    } else {
      this.alerts = this.alerts.filter(x => x !== alert);
      this.cdr.detectChanges();
    }
  }

  cssClass(alert: Alert) {
    const classes = ['alert'];

    const alertTypeClass = {
      [AlertType.Success]: 'alert-success',
      [AlertType.Error]:   'alert-error',
      [AlertType.Info]:    'alert-info',
      [AlertType.Warning]: 'alert-warning'
    };

    classes.push(alertTypeClass[alert.type]);

    if (alert.fade) {
      classes.push('fade-show');
    }

    return classes.join(' ');
  }

  getIconName(type: AlertType): string {
    switch (type) {
      case AlertType.Success:  return 'circle-check';
      case AlertType.Error:    return 'circle-x';
      case AlertType.Warning:  return 'triangle-alert';
      case AlertType.Info:     return 'info';
      default:                 return 'bell';
    }
  }
}
