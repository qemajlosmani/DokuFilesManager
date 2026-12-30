import { MenuItem } from "../core/models/menuitems";

export function findMenuItem(items: MenuItem[], key: string | null): MenuItem | null {
  if (!key) return null;

  for (const item of items) {
    if (item.key === key) return item;

    if (item.subMenu) {
      const found = findMenuItem(item.subMenu, key);
      if (found) return found;
    }
  }

  return null;
}

export function findAllParentMenu(items: MenuItem[], child: MenuItem): string[] {
  const parents: string[] = [];

  function search(menuList: MenuItem[], target: MenuItem, path: string[]): boolean {
    for (const item of menuList) {
      if (item.key === target.key) {
        parents.push(...path);
        return true;
      }
      if (item.subMenu) {
        if (search(item.subMenu, target, [...path, item.key!])) {
          return true;
        }
      }
    }
    return false;
  }

  search(items, child, []);
  return parents;
}
