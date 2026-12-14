import { describe, expect, it } from "vitest";

import { maskConnectionString } from "./secret";

describe("maskConnectionString", () => {
  it("returns empty string for empty input", () => {
    expect(maskConnectionString("")).toBe("");
    expect(maskConnectionString("   ")).toBe("");
    expect(maskConnectionString(undefined)).toBe("");
  });

  it("masks short strings completely", () => {
    expect(maskConnectionString("abcd")).toBe("****");
    expect(maskConnectionString("12345678")).toBe("********");
  });

  it("keeps a small prefix and suffix for long strings", () => {
    const value = "Host=127.0.0.1;Port=55432;Database=eabp_admin_default;Username=eabp;Password=eabp";
    const masked = maskConnectionString(value);

    expect(masked.startsWith("Host=127")).toBe(true);
    expect(masked.endsWith("eabp")).toBe(true);
    expect(masked).not.toContain("Password=eabp");
    expect(masked.length).toBeGreaterThan(20);
  });
});
