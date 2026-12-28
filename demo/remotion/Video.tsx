import React from 'react';
import { AbsoluteFill, Sequence, OffthreadVideo, Audio, staticFile, interpolate, useCurrentFrame, useVideoConfig } from 'remotion';
import { loadFont as loadSerif } from '@remotion/google-fonts/SourceSerif4';
import { loadFont as loadSans } from '@remotion/google-fonts/PublicSans';
import props from './props.json';

// Brand: the site's own tokens (src/index.css): seal blue, ink, Source Serif 4 for headings, Public Sans for text.
const BLUE = '#2a44a8', BLUE_LIGHT = '#8aa4ff', INK = '#111a28', ON_INK = '#e9edf5', MUTED = '#9aa6ba';
// Fonts come from Google Fonts at render time. On a machine with no route to it (REMOTION_OFFLINE_FONTS=1) the cards fall back to system fonts.
const offline = process.env.REMOTION_OFFLINE_FONTS === '1';
const SERIF = (offline ? '' : loadSerif().fontFamily + ', ') + "'Iowan Old Style', Georgia, serif";
const SANS = (offline ? '' : loadSans().fontFamily + ', ') + 'system-ui, sans-serif';

const Seal: React.FC<{ size: number }> = ({ size }) => (
  <svg width={size} height={size} viewBox="0 0 64 64">
    <circle cx="32" cy="32" r="30" fill={BLUE} />
    <circle cx="32" cy="32" r="24" fill="none" stroke="rgba(255,255,255,.55)" strokeWidth="1.5" />
    <circle cx="32" cy="32" r="27" fill="none" stroke="rgba(255,255,255,.3)" strokeWidth=".75" strokeDasharray="1.5 3" />
    <path d="M20 33l8.5 8.5L44 24" fill="none" stroke="#fff" strokeWidth="5" strokeLinecap="round" strokeLinejoin="round" />
  </svg>
);

const Card: React.FC<{ first: boolean; square: boolean; url: string }> = ({ first, square, url }) => {
  const f = useCurrentFrame();
  const o = interpolate(f, [0, 14], [0, 1], { extrapolateRight: 'clamp' });
  const y = interpolate(f, [0, 20], [24, 0], { extrapolateRight: 'clamp' });
  return (
    <AbsoluteFill style={{ background: `radial-gradient(circle at 18% 12%, #1d2a44 0%, ${INK} 62%)`, color: ON_INK, fontFamily: SANS, alignItems: 'center', justifyContent: 'center', textAlign: 'center', padding: square ? 90 : 160 }}>
      <div style={{ opacity: o, transform: `translateY(${y}px)`, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 34 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 22 }}>
          <Seal size={square ? 84 : 104} />
          <span style={{ fontFamily: SERIF, fontSize: square ? 72 : 92, fontWeight: 600, letterSpacing: -1.5 }}>Credential Vault</span>
        </div>
        {first ? (
          <div style={{ fontFamily: SERIF, fontSize: square ? 58 : 76, fontWeight: 500, lineHeight: 1.1, letterSpacing: -1 }}>
            Know every clinician is cleared to work.
            <br />
            <span style={{ color: BLUE_LIGHT }}>Every day, not just at onboarding.</span>
          </div>
        ) : (
          <>
            <div style={{ fontFamily: SERIF, fontSize: square ? 66 : 84, fontWeight: 500, color: BLUE_LIGHT }}>Checked. Watched. Shared.</div>
            {url ? <div style={{ fontSize: square ? 44 : 52, fontWeight: 600 }}>{url}</div> : null}
          </>
        )}
        <div style={{ fontSize: square ? 30 : 34, color: MUTED }}>Proof of concept, running on invented demonstration data</div>
      </div>
    </AbsoluteFill>
  );
};

const Clip: React.FC<{ s: any; square: boolean }> = ({ s, square }) => {
  const f = useCurrentFrame();
  const { durationInFrames: d } = useVideoConfig();
  const fade = interpolate(f, [0, 8, d - 8, d], [0, 1, 1, 0], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
  const zoom = interpolate(f, [0, d], [1.0, 1.03]);
  return (
    <AbsoluteFill style={{ background: INK, opacity: fade }}>
      <AbsoluteFill style={{ transform: `scale(${zoom})`, transformOrigin: '50% 40%' }}>
        {square ? (
          <OffthreadVideo src={staticFile(s.clip)} playbackRate={s.rate} style={{ position: 'absolute', height: '100%', left: '50%', transform: 'translateX(-50%)', width: 'auto' }} muted />
        ) : (
          <OffthreadVideo src={staticFile(s.clip)} playbackRate={s.rate} style={{ width: '100%', height: '100%', objectFit: 'cover' }} muted />
        )}
      </AbsoluteFill>
      {s.section ? (
        <div style={{ position: 'absolute', bottom: square ? 90 : 60, left: 36, fontFamily: SANS, fontWeight: 600, fontSize: 26, color: '#fff', background: BLUE, padding: '12px 24px', borderRadius: 999, boxShadow: '0 6px 20px rgba(0,0,0,.25)' }}>{s.section}</div>
      ) : null}
      <div style={{ position: 'absolute', left: 0, right: 0, bottom: square ? 90 : 60, display: 'flex', justifyContent: 'center' }}>
        <div style={{ fontFamily: SANS, fontWeight: 600, fontSize: square ? 48 : 46, color: '#fff', background: 'rgba(17,26,40,.9)', padding: '16px 34px', borderRadius: 18, maxWidth: '86%', textAlign: 'center', boxShadow: '0 10px 30px rgba(0,0,0,.35)' }}>{s.caption}</div>
      </div>
    </AbsoluteFill>
  );
};

export const Video: React.FC<{ cut: string }> = ({ cut }) => {
  const p = (props as any)[cut];
  const square = p.w === p.h;
  return (
    <AbsoluteFill style={{ background: INK }}>
      {p.scenes.map((s: any, i: number) => (
        <Sequence key={s.id} from={s.from} durationInFrames={s.frames}>
          {s.card ? <Card first={i === 0} square={square} url={p.publicUrl} /> : <Clip s={s} square={square} />}
          {s.audio ? <Audio src={staticFile(s.audio)} /> : null}
        </Sequence>
      ))}
    </AbsoluteFill>
  );
};
