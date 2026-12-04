import type { TextStyle } from 'react-native';

export const C = {
  bg: '#EEF1F8',
  surface: '#FFFFFF',
  ink: '#1E2A78',
  inkSoft: '#3B4BA8',
  muted: '#4F5B7A',
  line: '#DCE2F0',
  pos: '#17724F',
  posBg: '#DFF0E7',
  neg: '#B4281E',
  negBg: '#F8E2DF',
  warn: '#9A5F00',
  warnBg: '#F7EACB',
  onInk: '#FFFFFF',
  onInkMuted: '#B4C0F0',
  heroNegative: '#FFB4AB',
  meterPositive: '#72D6A7',
  meterNegative: '#FF8D7D',
  meterTrack: 'rgba(255,253,248,0.18)',
  glass: 'rgba(255,253,248,0.14)',
  glassSubtle: 'rgba(255,253,248,0.12)',
  actionBg: '#E7F1E9',
  overlay: 'rgba(18,42,32,0.48)',
  shadow: '#163B2D',
  warningText: '#684816',
} as const;

export const R = { sm: 8, md: 14, lg: 22 } as const;

export const num: TextStyle = { fontVariant: ['tabular-nums'] };