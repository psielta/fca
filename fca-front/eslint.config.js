import js from "@eslint/js";
import globals from "globals";
import reactHooks from "eslint-plugin-react-hooks";
import reactRefresh from "eslint-plugin-react-refresh";
import tseslint from "typescript-eslint";

export default tseslint.config(
  // Ignorar pastas de build
  { ignores: ["dist", "node_modules", "*.config.js"] },

  // Configuracao para arquivos TypeScript/TSX
  {
    files: ["**/*.{ts,tsx}"],
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    languageOptions: {
      ecmaVersion: 2020,
      globals: {
        ...globals.browser,
        ...globals.es2020,
      },
    },
    plugins: {
      "react-hooks": reactHooks,
      "react-refresh": reactRefresh,
    },
    rules: {
      // React Hooks
      ...reactHooks.configs.recommended.rules,

      // React Refresh - permite exportar constantes junto com componentes
      "react-refresh/only-export-components": [
        "warn",
        {
          allowConstantExport: true,
          allowExportNames: [
            // Permitir exports comuns de Redux/features
            "default",
            "reducer",
            "actions",
            "selectors",
          ],
        },
      ],

      // TypeScript - relaxar algumas regras
      "@typescript-eslint/no-unused-vars": [
        "warn",
        {
          argsIgnorePattern: "^_",
          varsIgnorePattern: "^_",
        },
      ],
      "@typescript-eslint/no-explicit-any": "warn",
      "@typescript-eslint/no-empty-object-type": "off",

      // Permitir empty functions (comum em handlers default)
      "@typescript-eslint/no-empty-function": "off",

      // Console logs como warning (para desenvolvimento)
      "no-console": ["warn", { allow: ["warn", "error"] }],
    },
  },

  // Configuracao especifica para arquivos barrel (index.ts)
  // Desabilita react-refresh nesses arquivos
  {
    files: ["**/index.ts", "**/index.tsx"],
    rules: {
      "react-refresh/only-export-components": "off",
    },
  },

  // Configuracao especifica para slices, epics, types, schemas
  // Esses arquivos nao exportam componentes React
  {
    files: [
      "**/*.types.ts",
      "**/*.schemas.ts",
      "**/*Slice.ts",
      "**/*.epic.ts",
      "**/store/**/*.ts",
      "**/hooks/**/*.ts",
    ],
    rules: {
      "react-refresh/only-export-components": "off",
    },
  }
);
