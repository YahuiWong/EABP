export function maskConnectionString(raw?: string | null): string {
  if (!raw) {
    return "";
  }

  const value = raw.trim();
  if (!value) {
    return "";
  }

  if (value.length <= 8) {
    return "*".repeat(value.length);
  }

  const prefix = value.slice(0, 8);
  const suffix = value.slice(-4);
  const maskLength = Math.max(6, value.length - 12);
  return `${prefix}${"*".repeat(maskLength)}${suffix}`;
}
