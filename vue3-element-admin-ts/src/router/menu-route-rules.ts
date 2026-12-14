import type { RouteRecordRaw } from "vue-router";
import { isExternal } from "@/utils";
import * as path from "@/utils/path";

export function resolveMenuRoutePath(basePath: string, routePath: string) {
  if (isExternal(routePath)) {
    return routePath;
  }

  if (isExternal(basePath)) {
    return basePath;
  }

  return path.resolve(basePath, routePath);
}

export function routeTreeContainsTargetPath(
  routeRecord: RouteRecordRaw,
  targetPath: string,
  basePath: string = ""
): boolean {
  const fullPath = resolveMenuRoutePath(basePath, routeRecord.path.toString());

  if (fullPath === targetPath || routeRecord.meta?.activeMenu === targetPath) {
    return true;
  }

  return (routeRecord.children ?? []).some((child) =>
    routeTreeContainsTargetPath(child, targetPath, fullPath)
  );
}

export function getRegisterableMenuRoutes(
  routes: RouteRecordRaw[],
  isTopLevel: boolean = true
): RouteRecordRaw[] {
  return routes.flatMap((routeRecord) => {
    const routePath = routeRecord.path.toString();
    if (isExternal(routePath)) {
      return [];
    }

    const normalizedPath =
      isTopLevel && routePath.length > 0 && !routePath.startsWith("/") ? `/${routePath}` : routePath;

    return [
      {
        ...routeRecord,
        path: normalizedPath,
        children: routeRecord.children
          ? getRegisterableMenuRoutes(routeRecord.children, false)
          : routeRecord.children,
      },
    ];
  });
}
