#!/usr/bin/env node
import fs from "node:fs";

const commitMsgPath = process.argv[2];

if (!commitMsgPath) {
  console.error("Usage: validate-commit-msg.mjs <commit-msg-file>");
  process.exit(1);
}

const commitMessage = fs.readFileSync(commitMsgPath, "utf8").trim();

const allowedSpecialCases = [/^Merge\b/, /^Revert\b/, /^fixup!\b/, /^squash!\b/];
const conventionalCommitPattern =
  /^(feat|fix|refactor|test|docs|chore|build|ci|perf|style|revert)(\([a-z0-9._/-]+\))?!?: .{1,100}$/;

const isAllowed =
  allowedSpecialCases.some((pattern) => pattern.test(commitMessage))
  || conventionalCommitPattern.test(commitMessage);

if (isAllowed) {
  process.exit(0);
}

console.error("Invalid commit message.");
console.error("Expected Conventional Commit format, for example:");
console.error("  feat(compose): harden ui dataflow regression and runtime gates");
console.error("  fix(menu): handle existing menu form backfill");
process.exit(1);
