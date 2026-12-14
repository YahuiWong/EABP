module.exports = {
  ignoreFiles: ["dist/**", "node_modules/**", "coverage/**"],
  overrides: [
    {
      files: ["**/*.vue"],
      customSyntax: "postcss-html",
    },
    {
      files: ["**/*.scss"],
      customSyntax: "postcss-scss",
    },
  ],
  extends: ["stylelint-config-recommended-vue/scss"],
  rules: {
    "no-empty-source": null,
    "selector-class-pattern": null,
    "custom-property-pattern": null,
  },
};
