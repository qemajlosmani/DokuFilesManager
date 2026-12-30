import { ActivatedRouteSnapshot, DetachedRouteHandle, RouteReuseStrategy } from '@angular/router';

export class AppRouteReuseStrategy implements RouteReuseStrategy {
  private storedRoutes = new Map<string, DetachedRouteHandle>();

  shouldDetach(route: ActivatedRouteSnapshot): boolean {
    return route.data['reuseRoute'] === true;
  }

  store(route: ActivatedRouteSnapshot, handle: DetachedRouteHandle | null): void {
    if (handle && route.data['reuseRoute']) {
      this.storedRoutes.set(this.getRouteKey(route), handle);
    }
  }

  shouldAttach(route: ActivatedRouteSnapshot): boolean {
    // Check navigation state for refresh flag
    const state = window.history.state;

    if (state?.refresh === true) {
      // Remove stored route to force fresh load
      const key = this.getRouteKey(route);
      this.storedRoutes.delete(key);
      return false;
    }

    return route.data['reuseRoute'] === true && this.storedRoutes.has(this.getRouteKey(route));
  }

  retrieve(route: ActivatedRouteSnapshot): DetachedRouteHandle | null {
    if (!route.data['reuseRoute']) {
      return null;
    }
    return this.storedRoutes.get(this.getRouteKey(route)) || null;
  }

  shouldReuseRoute(future: ActivatedRouteSnapshot, curr: ActivatedRouteSnapshot): boolean {
    return future.routeConfig === curr.routeConfig;
  }

  private getRouteKey(route: ActivatedRouteSnapshot): string {
    return route.pathFromRoot
      .filter(r => r.url.length > 0)
      .map(r => r.url.map(u => u.path).join('/'))
      .join('/') || route.routeConfig?.path || '';
  }

  public clearStoredRoutes(): void {
    this.storedRoutes.clear();
  }

  public clearRoute(path: string): void {
    this.storedRoutes.delete(path);
  }
}
