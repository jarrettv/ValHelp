import { useState } from 'react';
import { ROUTE_PARTS, ROUTE_STOPS, type RouteResult } from './worldgen/seedFinder';
import { scoreRoute } from './worldgen/worldPictures';
import { useSettled, useWorldPicture } from './worldgen/useWorldPicture';
import { Picture } from './SeedFinderCenter';

// The seed finder's boss route panel: the chosen seed's world with its best route
// drawn on it, what each part of the score earned, and a box to score any seed.

const WORLD = 10500;

export default function RoutePanel({ candidate, onScored }: {
  candidate?: { name: string; route?: RouteResult };
  onScored(name: string, route: RouteResult): void;
}) {
  // Settled, so moving over the candidates draws only the one stopped at.
  const chosen = useSettled(candidate?.name, 200);
  const map = useWorldPicture(chosen ? { name: chosen, x: 0, z: 0, halfWidth: WORLD, size: 512 } : null);
  const route = candidate?.route;
  return (
    <div className="asf-center">
      <h2>Boss route {candidate && <code>{candidate.name}</code>} {route && <span className="asf-muted">{route.score.toFixed(1)} of 100</span>}</h2>
      <div className="asf-refmap">
        <Picture {...map} />
        {!candidate && <span className="asf-refmap-note">Pick a candidate to see its route</span>}
        {chosen && map.loading && <span className="asf-refmap-note">Drawing {chosen}…</span>}
        {map.error && <span className="asf-refmap-note asf-error">{map.error}</span>}
        {route && map.picture && chosen === candidate?.name && <RouteLine route={route} name={candidate.name} />}
      </div>
      {route && (
        <div className="asf-route-parts">
          {ROUTE_PARTS.map((p, i) => (
            <div key={p.key} className="asf-bar">
              <span>{p.label}</span>
              <span className="asf-bar-track"><span style={{ width: `${route.points[i] / p.max * 100}%`, background: p.color }} /></span>
              <span className="asf-num">{route.points[i].toFixed(1)}<span className="asf-muted">/{p.max}</span></span>
            </div>
          ))}
          <p className="asf-muted asf-caption">
            Infested Mines within 1 km of the Queen hold {route.cores} black cores and {route.fragments} Sealbreaker fragments.
            Distances are straight lines; &ldquo;over land&rdquo; means the same landmass, and water on the way costs points.
          </p>
        </div>
      )}
      <ScoreSeed onScored={onScored} />
    </div>
  );
}

function RouteLine({ route, name }: { route: RouteResult; name: string }) {
  const spots = [...route.route, ...route.sites];
  const stops = ROUTE_STOPS.map((s, i) => ({ ...s, x: spots[2 * i], z: spots[2 * i + 1] }))
    .filter((s): s is typeof s & { x: number; z: number } => s.x != null && s.z != null);
  const line = stops.filter(s => s.boss).map(s => `L${s.x},${-s.z}`).join('');
  return (
    <svg viewBox={`${-WORLD} ${-WORLD} ${2 * WORLD} ${2 * WORLD}`} role="img" aria-label={`The boss route of ${name}, from spawn: ${stops.filter(s => s.boss).map(s => s.label).join(', ')}`}>
      <path d={`M0,0${line}`} className="asf-route-line" />
      <circle r={170} className="asf-d-spawn" />
      {stops.map(s => s.icon
        ? <image key={s.label} href={`/img/Poi/${s.icon}.svg`} x={s.x - 380} y={-s.z - 380} width={760} height={760}><title>{s.label}</title></image>
        : <circle key={s.label} cx={s.x} cy={-s.z} r={260} className="asf-route-stop" style={{ fill: s.color }}><title>{s.label}</title></circle>)}
    </svg>
  );
}

function ScoreSeed({ onScored }: { onScored(name: string, route: RouteResult): void }) {
  const [name, setName] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  async function score() {
    if (!name || busy) return;
    setBusy(true);
    setError(null);
    try { onScored(name, await scoreRoute(name)); } catch (e) { setError(e instanceof Error ? e.message : String(e)); }
    setBusy(false);
  }
  return (
    <form className="asf-score-seed" onSubmit={e => { e.preventDefault(); void score(); }}>
      <label>Score a seed you know
        <input value={name} maxLength={10} spellCheck={false} placeholder="e.g. HHcLC5acQt" onChange={e => setName(e.target.value.trim())} />
      </label>
      <button type="submit" disabled={!name || busy}>{busy ? 'Scoring…' : 'Score'}</button>
      {error && <span className="asf-error">{error}</span>}
    </form>
  );
}
