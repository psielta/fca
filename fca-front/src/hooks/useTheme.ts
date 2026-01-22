import { useCallback } from 'react';
import { useThemeContext } from '../contexts/ThemeContext';
import type { ThemeMode } from '../contexts/ThemeContext';

export function useTheme() {
  const { mode, resolvedTheme, setMode, toggleTheme } = useThemeContext();

  const isDark = resolvedTheme === 'dark';
  const isLight = resolvedTheme === 'light';
  const isAuto = mode === 'auto';

  const setLight = useCallback(() => setMode('light'), [setMode]);
  const setDark = useCallback(() => setMode('dark'), [setMode]);
  const setAuto = useCallback(() => setMode('auto'), [setMode]);

  return {
    mode,
    resolvedTheme,
    isDark,
    isLight,
    isAuto,
    setMode,
    toggleTheme,
    setLight,
    setDark,
    setAuto,
  };
}

export type { ThemeMode };
