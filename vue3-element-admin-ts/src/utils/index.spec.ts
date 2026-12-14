import { describe, expect, it } from "vitest";
import { formatGrowthRate, isExternal } from "./index";

describe("utils/index", () => {
  it("formatGrowthRate should format percentage with trimmed trailing zeros", () => {
    expect(formatGrowthRate(0)).toBe("-");
    expect(formatGrowthRate(0.1234)).toBe("12.34%");
    expect(formatGrowthRate(-0.1)).toBe("10%");
    expect(formatGrowthRate(0.105)).toBe("10.5%");
  });

  it("isExternal should detect external protocols", () => {
    expect(isExternal("https://example.com")).toBe(true);
    expect(isExternal("mailto:demo@example.com")).toBe(true);
    expect(isExternal("tel:123456")).toBe(true);
    expect(isExternal("/system/user")).toBe(false);
  });
});
