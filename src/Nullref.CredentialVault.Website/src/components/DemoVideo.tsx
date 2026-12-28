import { useRef, useState } from 'react'

/**
 * Hard-coded production URL (not relative) so the video also plays from a local dev server.
 * Uploaded by `copy-demo-video.bat` to `~/credentialvault/dist/demo/demo.mp4`.
 */
const DEMO_VIDEO_URL = 'https://credentialvault.cc/demo/demo.mp4'

/** Served from `public/`, so it also works locally. */
const DEMO_POSTER = '/credentialvault-demo-poster.jpg'

type Phase = 'idle' | 'loading' | 'playing' | 'failed'

/**
 * The narrated walkthrough on the home page. Nothing is downloaded until the visitor presses play: the `<video>` has
 * `preload="none"` and no `src` at all until the click (only the small poster image loads with the page). After the click a
 * loader panel covers the player until the first frames are actually playing, and again if playback stalls to buffer.
 */
export function DemoVideo() {
  const player = useRef<HTMLVideoElement>(null)
  const [phase, setPhase] = useState<Phase>('idle')

  function start() {
    const video = player.current
    if (!video) return
    setPhase('loading')
    // Setting src here, inside the click, is what starts the download; before this the element has no source.
    if (!video.getAttribute('src')) video.src = DEMO_VIDEO_URL
    video.play().catch((error: unknown) => {
      // A pending play() that is interrupted (pause, seek) is not a failure; anything else is.
      if (error instanceof DOMException && error.name === 'AbortError') return
      setPhase('failed')
    })
  }

  function retry() {
    const video = player.current
    if (video) {
      video.removeAttribute('src')
      video.load()
    }
    start()
  }

  return (
    <div className="hv-video" data-phase={phase}>
      <video
        ref={player}
        className="hv-video-player"
        controls={phase === 'playing'}
        preload="none"
        playsInline
        poster={DEMO_POSTER}
        aria-label="Credential Vault narrated walkthrough"
        onPlaying={() => setPhase('playing')}
        onWaiting={() => setPhase((current) => (current === 'playing' ? 'loading' : current))}
        onError={() => setPhase('failed')}
      >
        Your browser cannot play this video. <a href={DEMO_VIDEO_URL}>Download the demo video</a>.
      </video>

      {phase === 'idle' ? (
        <button type="button" className="hv-video-card" onClick={start}>
          <span className="hv-video-play" aria-hidden="true">
            <svg viewBox="0 0 24 24" width="34" height="34">
              <path d="M8 5.5v13l11-6.5z" fill="currentColor" />
            </svg>
          </span>
          <span className="hv-video-label">
            Watch the demo <small>Narrated walkthrough, about 3 minutes</small>
          </span>
        </button>
      ) : null}

      {phase === 'loading' ? (
        <div className="hv-video-loader" role="status" aria-live="polite">
          <span className="hv-video-spinner" aria-hidden="true" />
          <span>Loading the video&hellip;</span>
        </div>
      ) : null}

      {phase === 'failed' ? (
        <div className="hv-video-loader" role="alert">
          <span>The video could not be loaded.</span>
          <div className="row hv-cta-row">
            <button type="button" className="btn primary small" onClick={retry}>
              Try again
            </button>
            <a className="btn hv-ghost small" href={DEMO_VIDEO_URL}>
              Download it
            </a>
          </div>
        </div>
      ) : null}
    </div>
  )
}
