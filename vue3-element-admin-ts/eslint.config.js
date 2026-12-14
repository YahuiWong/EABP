import pluginVue from "eslint-plugin-vue";
import vueTsEslintConfig from "@vue/eslint-config-typescript";
import autoImportGlobals from "./.eslintrc-auto-import.json" with { type: "json" };

export default [
  {
    name: "app/files-to-lint",
    files: ["**/*.{ts,mts,tsx,vue}"],
  },
  {
    name: "app/files-to-ignore",
    ignores: ["**/dist/**", "**/dist-ssr/**", "**/coverage/**", "src/types/**"],
  },
  ...pluginVue.configs["flat/essential"],
  ...vueTsEslintConfig(),
  {
    languageOptions: {
      globals: {
        ...(autoImportGlobals.globals ?? {}),
        PageQuery: "readonly",
        PageResult: "readonly",
        OptionType: "readonly",
        ResponseData: "readonly",
        ExcelResult: "readonly",
        TagView: "readonly",
        AppSettings: "readonly",
        __APP_INFO__: "readonly",
      },
    },
    rules: {
      "@typescript-eslint/no-explicit-any": "off",
      "@typescript-eslint/no-unused-vars": "off",
      "vue/multi-word-component-names": "off",
      "vue/return-in-computed-property": "off",
      "no-var": "off",
      "prefer-rest-params": "off",
      "no-unused-vars": [
        "off",
        {
          argsIgnorePattern: "^_",
          varsIgnorePattern: "^[A-Z0-9_]+$",
          ignoreRestSiblings: true,
        },
      ],
    },
  },
];
