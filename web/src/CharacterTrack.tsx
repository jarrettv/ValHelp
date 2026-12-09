import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import RunBosses from './components/RunBosses';
import { LIVE_POLL_MS } from './components/livePoll';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, Navigate, useLocation, useParams, useSearchParams } from 'react-router';
import WorldMap, { type MapView, type PoiMarker } from './components/WorldMap';
import { worldToUnit } from './components/poiLayer';
import { Fog, parseTiles } from './components/charFog';
import CharTimeline, { formatPlay } from './components/CharTimeline';
import { EyeIcon } from './components/SpoilerMenu';
import { WorldIcon } from './Layout';
import PoiLegend from './components/PoiLegend';
import PoiCard from './components/PoiCard';
import { pinIcon } from './components/pinIcons';
import WorldsFeedback from './components/WorldsFeedback';
import { MaximizeButton, useMapMaximized } from './components/MapMaximize';
import './Worlds.css';
import { Bars, Equipped, Foods, Inventory, exploredKm2, pctOfWorld, useItemIndex, type RunLatest } from './components/RunParts';
import './Characters.css';

// One tracked character on one of its worlds: the fog as it was at a save,
// where they last logged out, the player's own map pins, and a timeline of saves
// along play time. Unexplored areas stay dark (and their POIs hidden) unless
// the viewer turns on spoilers.
//
// Built around a list of tracks so several characters on one world can share
// the map later; for now there is one.

export interface CharWorld { id: number; uid: number; name: string | null; seed: string | null; needsSeed: boolean; viewerPlays: boolean }
export interface CharSnapshot {
  id: number; fileTime: string; session: number; axis: number; rewind: boolean; worldId: number | null;
  x: number | null; z: number | null; explored: number | null;
  /** The world's clock at this save (local worlds only). */
  worldSeconds: number | null;
}
interface CharResp {
  id: number; name: string; isMine: boolean;
  owner: { id: number; username: string; avatarUrl: string };
  worlds: CharWorld[]; snapshots: CharSnapshot[];
}
interface Vec3 { x: number; y: number; z: number }
interface Pin { name: string; pos: Vec3; type: number; typeName: string; checked: boolean; author: string }
interface WorldAt { uid: number; spawn: Vec3 | null; logout: Vec3 | null; death: Vec3 | null; home: Vec3; explored: number; pins: Pin[] }
interface MapStatus { status: string; seed: string | null; estWait: string | null; error: string | null }

const getJson = async <T,>(url: string): Promise<T> => {
  const r = await fetch(url, { credentials: 'include' });
  if (!r.ok) throw new Error(r.status === 404 ? 'Not found' : `HTTP ${r.status}`);
  return r.json() as Promise<T>;
};

const PATH_COLOR = '#ffb347';
/** With spoilers on, the unexplored stays veiled and the explored is outlined, so it still reads. */
const SPOILER_FOG = 0.3;
const SPOILER_STROKE_PX = 1.5;
/** Pin types the map also shows as POI markers, and how close counts as the same place. */
const DUPLICATE_PIN_TYPES = new Set(['Boss', 'Hildir1', 'Hildir2', 'Hildir3']);
const PIN_ON_POI_M = 50;

/** /characters/:id, the first address of this page (the tracker opened it): now /runs/:id. */
export function CharacterRedirect() {
  const { id } = useParams<{ id: string }>();
  const { search } = useLocation();
  return <Navigate to={`/runs/${id}${search}`} replace />;
}

export default function CharacterTrack() {
  const { id } = useParams<{ id: string }>();
  const [params, setParams] = useSearchParams();
  const char = useQuery({ queryKey: ['char', id], queryFn: () => getJson<CharResp>(`/api/char/${id}`) });
  // Saves arrive while the page is open (the tracker uploads on every game save). Poll a cheap
  // version (save count and newest id) as the OBS boss overlay polls, only while the tab is visible,
  // and refetch the whole character, which reads every save, only when it changed.
  const version = useQuery({
    queryKey: ['char-version', id],
    queryFn: () => getJson<{ snapshots: number; lastSnapshotId: number | null }>(`/api/char/${id}/version`),
    refetchInterval: LIVE_POLL_MS,
  });
  const v = version.data, have = char.data?.snapshots;
  const stale = !!v && !!have && !char.isFetching
    && (v.snapshots !== have.length || v.lastSnapshotId !== (have[have.length - 1]?.id ?? null));
  const refetchChar = char.refetch;
  useEffect(() => { if (stale) void refetchChar(); }, [stale, v, refetchChar]);

  if (char.isPending) return <div className="chars-page"><p>Loading…</p></div>;
  // A failed poll (e.g. the server restarting) keeps the last data on screen.
  if (char.isError && !char.data) return <div className="chars-page"><h1>Character not found</h1><p><Link to="/runs">Runs</Link></p></div>;
  const c = char.data;
  if (c.worlds.length === 0)
    return <div className="chars-page"><h1>{c.name}</h1><p>No explored worlds uploaded yet.</p></div>;
  const worldParam = Number(params.get('world'));
  const world = c.worlds.find(w => w.id === worldParam) ?? c.worlds[0];
  const save = c.snapshots.findIndex(s => s.id === Number(params.get('save')));
  return <TrackView key={world.id} char={c} world={world} initialIndex={save >= 0 ? save : c.snapshots.length - 1}
    onWorld={w => setParams(p => { p.set('world', String(w)); return p; }, { replace: true })} />;
}

function TrackView({ char, world, initialIndex, onWorld }: {
  char: CharResp; world: CharWorld; initialIndex: number; onWorld: (id: number) => void;
}) {
  const snaps = char.snapshots;
  const [picked, setIndex] = useState(initialIndex);
  // A new save arrived: follow it if the latest save was on screen; else stay on the one picked.
  const [seenCount, setSeenCount] = useState(snaps.length);
  if (snaps.length !== seenCount) {
    setSeenCount(snaps.length);
    if (picked >= seenCount - 1) setIndex(snaps.length - 1);
  }
  // Clamped: saves can also go away (deleted), and this render still runs before the setIndex above lands.
  const index = Math.max(0, Math.min(picked, snaps.length - 1));
  const snap = snaps[index];
  const lastSnapId = snaps[snaps.length - 1]?.id;
  const [spoilers, setSpoilers] = useState(false);

  const status = useQuery({
    queryKey: ['char-map', world.id],
    queryFn: () => getJson<MapStatus>(`/api/char/worlds/${world.id}/map`),
    refetchInterval: q => (q.state.data && ['queued', 'processing'].includes(q.state.data.status) ? 10000 : false),
  });
  const tiles = useQuery({
    // Keyed by the latest save, so a new save's fog is fetched; the old fog stays up meanwhile.
    queryKey: ['char-tiles', char.id, world.id, lastSnapId],
    queryFn: async () => {
      const r = await fetch(`/api/char/${char.id}/worlds/${world.id}/tiles`);
      if (!r.ok) throw new Error(`HTTP ${r.status}`);
      return new Fog(parseTiles(await r.arrayBuffer()));
    },
    placeholderData: prev => prev,
    staleTime: Infinity,
  });
  // The character at the selected save: vitals, food, inventory.
  const player = useQuery({
    queryKey: ['char-player', char.id, snap.id],
    queryFn: () => getJson<RunLatest>(`/api/char/${char.id}/snapshots/${snap.id}/player`),
    placeholderData: prev => prev,
    staleTime: Infinity,
  });
  const items = useItemIndex();
  const [expanded, setExpanded] = useState(() => {
    try { return localStorage.getItem('run-panel-expanded') === '1'; } catch { return false; }
  });
  function toggleExpanded() {
    setExpanded(e => {
      try { localStorage.setItem('run-panel-expanded', e ? '0' : '1'); } catch { /* private mode */ }
      return !e;
    });
  }

  const at = useQuery({
    queryKey: ['char-at', char.id, snap.id, world.id],
    queryFn: () => getJson<WorldAt>(`/api/char/${char.id}/snapshots/${snap.id}/worlds/${world.id}`).catch(() => null),
    placeholderData: prev => prev,
    staleTime: Infinity,
  });

  // The fog at the selected save, painted once per change.
  const fog = tiles.data;
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const [fogImage, setFogImage] = useState<{ image: HTMLCanvasElement } | null>(null);
  const [fogAt, setFogAt] = useState(-1);
  useEffect(() => {
    if (!fog) return;
    const raf = requestAnimationFrame(() => {
      fog.seek(snap.id);
      canvasRef.current ??= document.createElement('canvas');
      fog.paint(canvasRef.current);
      setFogImage({ image: canvasRef.current });
      setFogAt(snap.id);
    });
    return () => cancelAnimationFrame(raf);
  }, [fog, snap.id]);

  // Open on what the character has explored by its latest save (with some margin).
  const fitTo = useMemo(() => {
    if (!fog) return null;
    const last = fog.snapshotId;
    fog.seek(snaps[snaps.length - 1].id);
    const b = fog.bounds();
    if (last >= 0) fog.seek(last);
    if (!b) return null;
    const pad = 600;
    const [x0, y0] = worldToUnit(b.x0 - pad, b.z1 + pad), [x1, y1] = worldToUnit(b.x1 + pad, b.z0 - pad);
    return { x0, y0, x1, y1 };
  }, [fog, snaps]);

  // POIs the map loaded (for the legend and to spot pins that duplicate a marker).
  const [pois, setPois] = useState<PoiMarker[]>([]);
  const [hiddenIcons, setHiddenIcons] = useState<Set<string>>(new Set());
  const poiFilter = useMemo(
    () => (spoilers || !fog || fogAt < 0 ? null : (p: PoiMarker) => fog.isExploredAt(p.x, p.z)),
    [spoilers, fog, fogAt]);

  // Where the character is at this save: its last logout point in this world.
  // (No path is drawn: saves only record where the player logged out; a path
  // needs real-time positions, as events have.)
  const here = useMemo(() => {
    for (let i = index; i >= 0; i--) {
      const s = snaps[i];
      if (s.worldId === world.id && s.x != null && s.z != null) return { x: s.x, z: s.z };
    }
    return null;
  }, [snaps, index, world.id]);

  const pinsAt = at.data?.pins;
  // A vegvisir's boss pin (or Hildir's) sits on the location's own POI marker:
  // draw it only where that marker isn't shown (e.g. under fog).
  const pins = useMemo(() => {
    const all = pinsAt ?? [];
    const shown = poiFilter ? pois.filter(poiFilter) : pois;
    const onMarker = (p: Pin) => shown.some(m => Math.hypot(m.x - p.pos.x, m.z - p.pos.z) < PIN_ON_POI_M);
    return all.filter(p => !(DUPLICATE_PIN_TYPES.has(p.typeName) && onMarker(p)));
  }, [pinsAt, pois, poiFilter]);

  const drawOverlay = useCallback((ctx: CanvasRenderingContext2D, v: MapView) => {
    const px = (x: number, z: number): [number, number] => {
      const [ux, uy] = worldToUnit(x, z);
      return [v.panX + ux * v.size, v.panY + uy * v.size];
    };
    // Pins, as the game draws them: white icons, crossed out once checked off.
    const big = v.scale > 1.2;
    const size = Math.max(16, Math.min(28, 9 * v.scale));
    ctx.save();
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    for (const pin of pins) {
      const [x, y] = px(pin.pos.x, pin.pos.z);
      if (x < -40 || y < -40 || x > v.width + 40 || y > v.height + 40) continue;
      const s = pin.typeName === 'Icon3' ? size * 0.6 : size;
      ctx.globalAlpha = pin.checked ? 0.55 : 1;
      ctx.shadowColor = 'rgba(0,0,0,0.85)';
      ctx.shadowBlur = 4;
      const img = pinIcon(pin.typeName);
      if (img?.complete && img.naturalWidth > 0) ctx.drawImage(img, x - s / 2, y - s / 2, s, s);
      else {
        ctx.beginPath();
        ctx.arc(x, y, s * 0.22, 0, Math.PI * 2);
        ctx.fillStyle = '#fff';
        ctx.fill();
      }
      if (pin.checked) {
        ctx.shadowBlur = 0;
        ctx.strokeStyle = '#e04040';
        ctx.lineWidth = 2;
        ctx.beginPath();
        ctx.moveTo(x - s * 0.45, y - s * 0.45); ctx.lineTo(x + s * 0.45, y + s * 0.45);
        ctx.moveTo(x + s * 0.45, y - s * 0.45); ctx.lineTo(x - s * 0.45, y + s * 0.45);
        ctx.stroke();
      }
      const label = pin.name.startsWith('$') ? '' : pin.name;
      if (label && big) {
        ctx.shadowBlur = 0;
        ctx.font = '600 12px system-ui, sans-serif';
        ctx.lineWidth = 3;
        ctx.strokeStyle = 'rgba(0,0,0,0.8)';
        ctx.fillStyle = '#fff';
        ctx.strokeText(label, x, y + s / 2 + 9);
        ctx.fillText(label, x, y + s / 2 + 9);
      }
    }
    ctx.restore();
    // Where the player is at this save
    if (here && snap.worldId === world.id) {
      const [x, y] = px(here.x, here.z);
      ctx.save();
      ctx.shadowColor = PATH_COLOR;
      ctx.shadowBlur = 12;
      ctx.beginPath();
      ctx.arc(x, y, 7, 0, Math.PI * 2);
      ctx.fillStyle = '#fff';
      ctx.fill();
      ctx.lineWidth = 3;
      ctx.strokeStyle = PATH_COLOR;
      ctx.stroke();
      ctx.restore();
    }
  }, [here, pins, snap.worldId, world.id]);

  // Spoilers: the fog thins to a veil, every location shows, and the markers
  // legend (as on the world map) lets them be filtered.
  function toggleSpoilers() { setSpoilers(s => !s); }
  function toggleIcon(icon: string) {
    setHiddenIcons(prev => {
      const next = new Set(prev);
      if (next.has(icon)) next.delete(icon); else next.add(icon);
      return next;
    });
  }
  const [maximized, setMaximized] = useMapMaximized();

  // POI card, as on the world map: follows the cursor on hover; a click (or tap) pins it.
  type PoiAt = { poi: PoiMarker; x: number; y: number };
  const viewRef = useRef<HTMLDivElement>(null);
  const [hoverPoi, setHoverPoi] = useState<PoiAt | null>(null);
  const [pinnedPoi, setPinnedPoi] = useState<PoiAt | null>(null);
  const onPoiClick = useCallback((poi: PoiMarker | null, at: { x: number; y: number }) =>
    setPinnedPoi(poi ? { poi, ...at } : null), []);
  const onPoiHover = useCallback((h: PoiAt | null) => setHoverPoi(h), []);
  const shownFog = useMemo(
    () => (fogImage ? { image: fogImage.image, opacity: spoilers ? SPOILER_FOG : 1, strokePx: spoilers ? SPOILER_STROKE_PX : 0 } : null),
    [fogImage, spoilers]);

  const seed = world.seed;
  const map = useMemo(() => seed ? {
    baseUrl: `/api/worlds/${encodeURIComponent(seed)}`,
    forestUrl: `/api/track/map/${encodeURIComponent(seed)}/forest`,
  } : null, [seed]);
  const ready = status.data?.status === 'done' && map && fog;

  // In-game day (EnvMan: 1200 s a day) at this save, or the last save in this
  // world that had a world save written with it.
  const day = useMemo(() => {
    for (let i = index; i >= 0; i--) {
      const s = snaps[i];
      if (s.worldId === world.id && s.worldSeconds != null) return Math.floor(s.worldSeconds / 1200);
    }
    return null;
  }, [snaps, index, world.id]);
  const explored = at.data?.explored ?? null;

  return (
    <div className="ct-view" ref={viewRef}>
      {ready ? (
        <WorldMap seed={seed!} baseUrl={map.baseUrl} forestUrl={map.forestUrl} className="ct-map"
          fog={shownFog} poiFilter={poiFilter} drawOverlay={drawOverlay} fitTo={fitTo}
          hiddenIcons={spoilers ? hiddenIcons : undefined} onPoisLoaded={setPois}
          onPoiClick={onPoiClick} onPoiHover={onPoiHover}
          overlayVersion={drawOverlay} />
      ) : (
        <div className="ct-pending">
          <MapPending world={world} status={status.data} error={status.error?.message ?? tiles.error?.message}
            canName={char.isMine} />
        </div>
      )}

      <div className={`ct-panel${expanded ? ' expanded' : ''}`}>
        <div className="ct-who">
          {char.owner.avatarUrl && <img src={char.owner.avatarUrl} alt="" />}
          <div className="ct-who-text">
            <span className="ct-name">{char.name}</span>
            <span className="ct-owner"> · <Link to={`/players/${char.owner.id}`}>{char.owner.username}</Link></span>
          </div>
          <button className="ct-expand" onClick={toggleExpanded} aria-expanded={expanded}
            title={expanded ? 'Less' : 'Inventory and details'}>{expanded ? '▴' : '▾'}</button>
        </div>
        <div className="ct-line">
          <span className="ct-globe" title="World seed"><WorldIcon /></span>
          {/* Local worlds are named after their seed; a character played on several worlds picks one here. */}
          {char.worlds.length > 1 ? (
            <select className="ct-world" value={world.id} onChange={e => onWorld(Number(e.target.value))} aria-label="World">
              {char.worlds.map(w => <option key={w.id} value={w.id}>{w.name ?? `World ${w.uid}`}</option>)}
            </select>
          ) : <strong>{world.name ?? 'Unnamed world'}</strong>}
          {seed && seed !== world.name && <span title="Seed"> · {seed}</span>}
          {!seed && <span> · seed unknown</span>}
          <span> · {formatPlay(snap.axis)}</span>
        </div>
        {player.isError && !player.data && <p className="ct-line">Inventory unavailable for this save.</p>}
        {player.data && (expanded ? (
          <>
            <Bars l={player.data} />
            <Foods l={player.data} items={items} />
            <Inventory l={player.data} items={items} />
          </>
        ) : (
          <div className="ct-compact">
            <Foods l={player.data} items={items} />
            <Equipped l={player.data} items={items} />
          </div>
        ))}
        {expanded && (
          <dl className="ct-facts">
            <dt>Save</dt><dd>{new Date(snap.fileTime).toLocaleString()}</dd>
            <dt>Played</dt><dd>{formatPlay(snap.axis)} · session {snap.session}{day != null && <> · day {day}</>}</dd>
            {explored != null && <><dt>Explored</dt><dd>{exploredKm2(explored)!.toFixed(1)} km² ({pctOfWorld(exploredKm2(explored)!)})</dd></>}
          </dl>
        )}
        {snap.worldId !== world.id && snap.worldId != null && (
          <p className="ct-note">At this save {char.name} was in another world.</p>
        )}
        {snap.rewind && <p className="ct-note">This save was restored from a backup (play time went back).</p>}
      </div>

      {ready && [pinnedPoi, hoverPoi && hoverPoi.poi !== pinnedPoi?.poi ? hoverPoi : null].map((at, i) => at && viewRef.current && (
        <PoiCard key={i ? 'hover' : 'pinned'} poi={at.poi} x={at.x} y={at.y}
          width={viewRef.current.clientWidth} height={viewRef.current.clientHeight}
          pinned={!i} onClose={() => setPinnedPoi(null)} />
      ))}

      <RunBosses charId={char.id} snapId={snap.id} worldId={world.id} />
      <MaximizeButton maximized={maximized} onClick={() => setMaximized()} />
      {seed && <WorldsFeedback seed={seed} className="worlds-feedback" />}
      {ready && spoilers && (
        <PoiLegend pois={pois} hiddenIcons={hiddenIcons} onToggle={toggleIcon} className="ct-legend" />
      )}

      <div className="ct-timeline">
        <CharTimeline snapshots={snaps} index={index} onChange={setIndex} worldId={world.id}>
          <button className={`nav-eye-btn ct-spoiler${spoilers ? ' open on' : ''}`} onClick={toggleSpoilers} disabled={!ready}
            aria-pressed={spoilers} title={spoilers ? 'Spoilers on: click to hide what they haven’t explored' : 'Show spoilers: the whole map and every location'}>
            <EyeIcon />
            <span className="ct-spoiler-label">{spoilers ? 'Hide map' : 'Reveal map'}</span>
          </button>
        </CharTimeline>
      </div>
    </div>
  );
}

function MapPending({ world, status, error, canName }: {
  world: CharWorld; status?: MapStatus; error?: string; canName: boolean;
}) {
  if (error) return <div className="worlds-pending-msg error">{error}</div>;
  if (!status) return <div className="worlds-pending-msg">Loading…</div>;
  switch (status.status) {
    case 'noSeed':
      return canName ? <NameSeed world={world} />
        : <div className="worlds-pending-msg">This world&apos;s seed isn&apos;t known yet, so there&apos;s no map to show.</div>;
    case 'notQueued':
      return <div className="worlds-pending-msg">The map for {status.seed} will be made soon (there&apos;s a daily limit on new maps).</div>;
    case 'queued':
      return <div className="worlds-pending-msg">Map queued{status.estWait ? ` (~${status.estWait})` : '…'}</div>;
    case 'processing':
      return <div className="worlds-pending-msg">Generating the map… (about 80 seconds)</div>;
    case 'error':
      return <div className="worlds-pending-msg error">{status.error ?? 'The map could not be made'}</div>;
    default:
      return <div className="worlds-pending-msg">The map isn&apos;t available right now.</div>;
  }
}

/** The world's seed couldn't be worked out from the saves (a server world): ask its player. */
function NameSeed({ world }: { world: CharWorld }) {
  const qc = useQueryClient();
  const [seed, setSeed] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const r = await fetch(`/api/char/worlds/${world.id}/seed`, {
        method: 'PUT', credentials: 'include', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ seed: seed.trim() }),
      });
      if (!r.ok) { setError((await r.text()).replace(/^"|"$/g, '') || `HTTP ${r.status}`); return; }
      qc.invalidateQueries({ queryKey: ['char'] });
      qc.invalidateQueries({ queryKey: ['char-map', world.id] });
    } finally { setBusy(false); }
  }
  return (
    <form className="worlds-pending-msg ct-seed-form" onSubmit={submit}>
      <div className="ct-seed-title">What&apos;s the seed of {world.name ?? 'this world'}?</div>
      <p>It&apos;s a server world, so its seed isn&apos;t in your saves. Whoever runs the server can tell you.</p>
      <div className="ct-seed-row">
        <input value={seed} onChange={e => setSeed(e.target.value)} placeholder="Seed" maxLength={64} autoFocus />
        <button disabled={busy || !seed.trim()}>Save</button>
      </div>
      {error && <p className="ct-error">{error}</p>}
    </form>
  );
}
