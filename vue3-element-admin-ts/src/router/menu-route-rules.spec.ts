import { describe, expect, it } from "vitest";
import {
  getRegisterableMenuRoutes,
  resolveMenuRoutePath,
  routeTreeContainsTargetPath,
} from "./menu-route-rules";

describe("menu route rules", () => {
  it("resolveMenuRoutePath should keep external links and resolve internal child paths", () => {
    expect(resolveMenuRoutePath("/system", "user")).toBe("/system/user");
    expect(resolveMenuRoutePath("/system", "https://docs.example.com")).toBe(
      "https://docs.example.com"
    );
    expect(resolveMenuRoutePath("https://portal.example.com", "user")).toBe(
      "https://portal.example.com"
    );
  });

  it("getRegisterableMenuRoutes should normalize top-level relative paths and skip external routes", () => {
    const routes = getRegisterableMenuRoutes([
      {
        path: "system",
        name: "System",
        children: [
          {
            path: "user",
            name: "SystemUser",
          },
          {
            path: "https://docs.example.com",
            name: "SystemDocs",
          },
        ],
      },
      {
        path: "https://ccnetcore.com",
        name: "ExternalLink",
      },
      {
        path: "/dashboard",
        name: "Dashboard",
      },
    ]);

    expect(routes).toEqual([
      {
        path: "/system",
        name: "System",
        children: [
          {
            path: "user",
            name: "SystemUser",
          },
        ],
      },
      {
        path: "/dashboard",
        name: "Dashboard",
      },
    ]);
  });

  it("routeTreeContainsTargetPath should match nested full paths and active menu aliases", () => {
    const rootRoute = {
      path: "/system",
      name: "System",
      children: [
        {
          path: "user",
          name: "SystemUser",
        },
        {
          path: "detail",
          name: "SystemUserDetail",
          meta: {
            activeMenu: "/system/user",
          },
        },
      ],
    };

    expect(routeTreeContainsTargetPath(rootRoute, "/system/user")).toBe(true);
    expect(routeTreeContainsTargetPath(rootRoute, "/system/detail")).toBe(true);
    expect(routeTreeContainsTargetPath(rootRoute, "/system/unknown")).toBe(false);
  });
});
