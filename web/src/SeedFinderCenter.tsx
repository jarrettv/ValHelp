import { useEffect, useRef, useState, type PointerEvent } from 'react';
import { clampPin, percent, type CenterMatch, type CenterSpec } from './worldgen/seedFinder';
import { useSettled, useWorldPicture, type PictureState } from './worldgen/useWorldPicture';

// The seed finder's reference map for similar world centers: the reference seed's
// world with the pin to compare around, and the chosen candidate's center beside it.

const WORLD = 10500;
const VIEWS = [
  { label: 'Center', halfWidth: 3500 },
  { label: 'Whole world', halfWidth: WORLD },
] as const;
const MAP_SIZE = 512, COMPARE_SIZE = 256;

export default function CenterPanel({ spec, locked, onPin, candidate }: {
  spec: CenterSpec;
  /** While a search runs the pin stays put. */
  locked: boolean;
  onPin(x: number, z: number): void;
  candidate?: { name: string; match?: CenterMatch };
}) {
  const [view, setView] = useState(0);
  const { halfWidth } = VIEWS[view];
  const seed = useSettled(spec.seed, 500);
  const map = useWorldPicture(seed ? { name: seed, x: 0, z: 0, halfWidth, size: MAP_SIZE } : null);
  const position = seed === spec.seed ? map.picture?.position : undefined;
  // While dragging, the pin follows the pointer; the setting changes on release.
  const [drag, setDrag] = useState<[number, number] | null>(null);
  const [x, z] = drag ?? [spec.x, spec.z];

  // A pin set by numbers, or kept from another seed, can be where no world center reaches.
  useEffect(() => {
    if (!position || locked) return;
    const [cx, cz] = clampPin(position, spec.x, spec.z);
    if (cx !== spec.x || cz !== spec.z) onPin(cx, cz);
  });

  function at(e: PointerEvent<SVGSVGElement>): [number, number] {
    const box = e.currentTarget.getBoundingClientRect();
    return clampPin(position!,
      ((e.clientX - box.left) / box.width * 2 - 1) * halfWidth, (1 - (e.clientY - box.top) / box.height * 2) * halfWidth);
  }
  const canPin = !locked && !!position;
  const u = halfWidth / 100;   // 1% of the half-width, for sizes that don't change with the view

  // Settled, so moving over the candidates draws only the one stopped at.
  const chosen = useSettled(candidate?.name, 200);
  const around = { halfWidth: spec.radius, size: COMPARE_SIZE };
  const mine = useWorldPicture(seed ? { name: seed, x: spec.x, z: spec.z, ...around } : null);
  const theirs = useWorldPicture(chosen ? { name: chosen, x: 0, z: 0, ...around } : null);

  return (
    <div className="asf-center">
      <div className="asf-cand-head">
        <h2>Reference map {spec.seed && <code>{spec.seed}</code>}</h2>
        <div className="asf-views" role="group" aria-label="Map area">
          {VIEWS.map((v, i) => (
            <button key={v.label} type="button" aria-pressed={i === view} onClick={() => setView(i)}>{v.label}</button>
          ))}
        </div>
      </div>
      <div className="asf-refmap">
        <Picture {...map} />
        {!spec.seed && <span className="asf-refmap-note">Enter a reference seed to see its map</span>}
        {seed && map.loading && <span className="asf-refmap-note">Drawing {seed}…</span>}
        {map.error && <span className="asf-refmap-note asf-error">{map.error}</span>}
        {map.picture && (
          <svg viewBox={`${-halfWidth} ${-halfWidth} ${2 * halfWidth} ${2 * halfWidth}`} className={canPin ? 'can-pin' : ''}
               role="img" aria-label={`Map of ${seed}, north up, pinned at ${x}, ${z}`}
               onPointerDown={e => { if (canPin && e.button === 0) { e.currentTarget.setPointerCapture(e.pointerId); setDrag(at(e)); } }}
               onPointerMove={e => { if (drag) setDrag(at(e)); }}
               onPointerUp={() => { if (drag) { onPin(...drag); setDrag(null); } }}
               onPointerCancel={() => setDrag(null)}>
            <path d={`M${-2 * u},0H${2 * u}M0,${-2 * u}V${2 * u}`} className="asf-r-spawn" style={{ strokeWidth: u * 0.8 }} />
            <circle cx={x} cy={-z} r={spec.radius} className="asf-r-radius" style={{ strokeWidth: u }} />
            <path d="M0,0C-3,-6 -5,-8 -5,-12A5,5 0 1 1 5,-12C5,-8 3,-6 0,0Z" className="asf-r-pin"
                  transform={`translate(${x} ${-z}) scale(${u})`} />
          </svg>
        )}
      </div>
      <p className="asf-muted asf-caption">
        {position
          ? <>Click or drag to move the pin. Every seed is a window on the same master map: this world&apos;s center is
            at {position[0]}, {position[1]} on it, and the pin at {position[0] + x}, {position[1] + z}. The search finds seeds whose
            world center is there.{(x !== 0 || z !== 0) && <> Around any world center the game puts Meadows and closes the sea
            channels, so matches for a moved pin have the same land but score lower.</>}</>
          : 'The search finds seeds whose world center looks like the pinned spot.'}
      </p>

      {seed && (
        <div className="asf-compare">
          <figure>
            <div className="asf-compare-map"><Picture {...mine} /></div>
            <figcaption><code>{seed}</code><span className="asf-muted">{spec.x || spec.z ? 'around the pin' : 'world center'}</span></figcaption>
          </figure>
          <figure>
            <div className="asf-compare-map">
              <Picture {...theirs} />
              {chosen && theirs.loading && <span className="asf-refmap-note">Drawing…</span>}
              {theirs.error && <span className="asf-refmap-note asf-error">{theirs.error}</span>}
              {!candidate && <span className="asf-refmap-note">Pick a candidate to compare</span>}
            </div>
            <figcaption>
              {candidate
                ? <><code>{candidate.name}</code><span className="asf-muted">{candidate.match ? `${percent(candidate.match.score)} similar` : 'world center'}</span></>
                : <span className="asf-muted">–</span>}
            </figcaption>
          </figure>
        </div>
      )}
    </div>
  );
}

/** Draws a world picture, once there is one. */
export function Picture({ picture }: PictureState) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const image = picture?.image;
  useEffect(() => { if (image) canvas.current?.getContext('2d')?.putImageData(image, 0, 0); }, [image]);
  return image ? <canvas ref={canvas} width={image.width} height={image.height} /> : null;
}
