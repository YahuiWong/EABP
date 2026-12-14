import { ROLE_ADMIN, ROLE_ROOT, WILDCARD_PERMISSION } from "@/constants";

function normalizeAuths(values: string[] | undefined | null): string[] {
  return Array.isArray(values) ? values : [];
}

export function hasWildcardAccess(
  roleValues: string[] | undefined | null,
  permValues: string[] | undefined | null
): boolean {
  const roles = normalizeAuths(roleValues);
  const perms = normalizeAuths(permValues);

  return roles.includes(ROLE_ROOT)
    || perms.includes(WILDCARD_PERMISSION)
    || (roles.includes(ROLE_ADMIN) && perms.includes(WILDCARD_PERMISSION));
}

export function hasAnyAuth(
  requiredValues: string | string[],
  actualValues: string[] | undefined | null
): boolean {
  const auths = normalizeAuths(actualValues);

  return typeof requiredValues === "string"
    ? auths.includes(requiredValues)
    : requiredValues.some((value) => auths.includes(value));
}
