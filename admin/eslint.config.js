import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import tseslint from 'typescript-eslint'

// `npm run lint`: luật JS/TS khuyên dùng + hai luật hook kinh điển của React (gọi hook có điều kiện, thiếu dependency của
// useEffect/useMemo/useCallback). Không bật bộ luật của React Compiler (purity, set-state-in-effect, refs…): trang không
// dùng compiler, và các trang cấu hình nạp bản nháp bằng setState trong effect là cố ý.
export default tseslint.config(
  { ignores: ['dist'] },
  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    languageOptions: { ecmaVersion: 2023, globals: globals.browser },
    plugins: { 'react-hooks': reactHooks },
    rules: {
      'react-hooks/rules-of-hooks': 'error',
      'react-hooks/exhaustive-deps': 'warn',
      // Biến bắt đầu bằng `_` là cố ý bỏ (tách một trường khỏi object).
      '@typescript-eslint/no-unused-vars': ['error', { argsIgnorePattern: '^_', varsIgnorePattern: '^_', destructuredArrayIgnorePattern: '^_' }],
    },
  },
)
