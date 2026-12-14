import { describe, expect, it } from "vitest";

import { createLoginLogQuery } from "./login-log";

describe("login log helpers", () => {
  it("should create default login log query", () => {
    expect(createLoginLogQuery()).toEqual({
      loginUser: "",
      loginIp: "",
      skipCount: 0,
      maxResultCount: 20,
    });
  });
});
