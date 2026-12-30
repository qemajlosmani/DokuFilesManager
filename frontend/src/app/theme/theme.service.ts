import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';
import { LAYOUT_COLOR_TYPES, TOPBAR_COLOR_TYPES, SIDEBAR_SIZE_TYPES } from './theme.model';

export interface LayoutState {
  LAYOUT_THEME: string;
  TOPBAR_COLOR: string;
  MENU_COLOR: string;
  MENU_SIZE: string;
}

const STORAGE_KEY = 'layout_state';

const initialState: LayoutState = {
  LAYOUT_THEME: LAYOUT_COLOR_TYPES.LIGHTMODE,
  TOPBAR_COLOR: TOPBAR_COLOR_TYPES.LIGHT,
  MENU_COLOR: TOPBAR_COLOR_TYPES.DARK,
  MENU_SIZE: SIDEBAR_SIZE_TYPES.DEFAULT,
};

@Injectable({
  providedIn: 'root'
})
export class ThemeService {
  public isSidebarCollapsed = false;
  private _state: LayoutState = this.loadFromStorage();
  private _state$ = new BehaviorSubject<LayoutState>(this._state);

  // Selectors — replaces layout-selector.ts
  readonly layoutTheme$  = new BehaviorSubject<string>(this._state.LAYOUT_THEME);
  readonly topbarColor$  = new BehaviorSubject<string>(this._state.TOPBAR_COLOR);
  readonly menuColor$    = new BehaviorSubject<string>(this._state.MENU_COLOR);
  readonly sidebarSize$  = new BehaviorSubject<string>(this._state.MENU_SIZE);

  // Actions — replaces layout-action.ts dispatch calls
  changeTheme(color: string): void {
    this.patch({ LAYOUT_THEME: color });
  }

  changeTopbarColor(topbar: string): void {
    this.patch({ TOPBAR_COLOR: topbar });
  }

  changeMenuColor(menu: string): void {
    this.patch({ MENU_COLOR: menu });
  }

  changeSidebarSize(size: string): void {
    this.patch({ MENU_SIZE: size });
  }

  resetState(): void {
    this.applyState({ ...initialState });
  }

  // Replaces localStorageSync from layout-reducers.ts
  private patch(partial: Partial<LayoutState>): void {
    this.applyState({ ...this._state, ...partial });
  }

  private applyState(state: LayoutState): void {
    this._state = state;
    this._state$.next(state);
    this.layoutTheme$.next(state.LAYOUT_THEME);
    this.topbarColor$.next(state.TOPBAR_COLOR);
    this.menuColor$.next(state.MENU_COLOR);
    this.sidebarSize$.next(state.MENU_SIZE);
    this.saveToStorage(state);
  }

  private saveToStorage(state: LayoutState): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
  }

  private loadFromStorage(): LayoutState {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      return saved ? { ...initialState, ...JSON.parse(saved) } : { ...initialState };
    } catch {
      return { ...initialState };
    }
  }
}
