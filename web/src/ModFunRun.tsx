import { useEffect, useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Marked } from 'marked';
import DOMPurify from 'dompurify';
import SEO from './components/SEO';
import FunRunFeatures from './components/FunRunFeatures';
import './Characters.css';
import './ModFunRun.css';

// /mods/funrun: the FunRun Valheim mod. Each FunRun release (tools/release.ps1 in the FunRun repo) drops three
// files in public/funrun: the package zip, funrun.json describing it, and CHANGELOG.md. This page only reads them,
// so a release never needs a code change here. The streamer kit in public/funrun/kit is drawn by the FunRun repo's
// tools/make_streamer_kit.py and tools/make_title_logos.py.

const BASE = '/funrun';
const THUNDERSTORE = 'https://thunderstore.io/c/valheim/p/ValHelp/FunRun/';
const KIT = `${BASE}/kit`;

interface Release {
  version: string;
  file: string;
  sha256: string;
  size: number;
  released: string;
}

// The page's sections, in order: the jump menu lists them and marks the one in view.
const SECTIONS = [
  { id: 'features', label: 'Features' },
  { id: 'more-fun', label: 'More Fun' },
  { id: 'install', label: 'Install' },
  { id: 'streamers', label: 'Streamer kit' },
  { id: 'changelog', label: 'Changelog' },
];

// The More Fun surprises: each stays closed until it's clicked, so nobody has them spoiled.
const SURPRISES: { name: string; points: string[] }[] = [
  {
    name: 'Squirrel Trees',
    points: ['About 1 in 20 birches is an autumn birch, with brown leaves', 'Chop one down for a Cured Squirrel Hamstring'],
  },
  {
    name: 'Door Salvage',
    points: ['Burial chamber doors drop 5 bronze nails', 'Frost cave gates drop 2 iron'],
  },
  {
    name: 'Always Loot',
    points: [
      'The first chest in a troll cave always has a troll strength mead',
      'No chest in the troll cave? A barrel near the entrance has the mead and 10 troll hide',
      'No bear in the bear cave? A barrel has 20 honey, 20 blueberries and 10 bear hide',
      'Smash the barrel for 10 wood and a barrel ring',
    ],
  },
  {
    name: 'Skill Lock',
    points: ['Hang a boss trophy: every skill goes up 5 levels', 'Skills never drop below that again, even when you die'],
  },
  {
    name: 'Easy Boss Hang',
    points: [
      'The first five bosses have their boss stone right at their altar',
      'A trophy hung there also hangs at spawn, and the other way round',
      'Take the boss power at either stone',
    ],
  },
];

// The streamer kit: free to use in streams, thumbnails and videos. `dark` previews on the tile colour, `light` on a
// pale background for the black runner.
const KIT_ITEMS: { file: string; name: string; size: string; bg?: 'dark' | 'light' | 'photo'; wide?: boolean }[] = [
  { file: 'trophy-hunt-logo.png', name: 'Trophy Hunt logo', size: '883×595' },
  { file: 'trophy-rush-logo.png', name: 'Trophy Rush logo', size: '883×598' },
  { file: 'fun-run-logo.png', name: 'Fun Run logo', size: '918×732' },
  { file: 'funrun-icon-1024.png', name: 'FunRun icon', size: '1024×1024' },
  { file: 'funrun-runner-lime.png', name: 'Runner, lime', size: '1024×1024 · SVG too' },
  { file: 'funrun-runner-white.png', name: 'Runner, white', size: '1024×1024' },
  { file: 'funrun-runner-black.png', name: 'Runner, black', size: '1024×1024', bg: 'light' },
  { file: 'funrun-wordmark.png', name: 'FUN RUN wordmark', size: '1600×360' },
  { file: 'funrun-twitch-panel-320x100.png', name: 'Twitch panel', size: '320×100' },
  { file: 'funrun-banner-1920x480.png', name: 'Banner', size: '1920×480', wide: true },
  { file: 'fun-run-thumbnail-1920x1080.jpg', name: 'Fun Run thumbnail', size: '1920×1080', bg: 'photo', wide: true },
];

/** The id of the section nearest the top of the page's scroller, for the jump menu. */
function useSectionInView(ids: string[]) {
  const [current, setCurrent] = useState(ids[0]);
  useEffect(() => {
    const root = document.querySelector('article');
    const seen = new Map<string, boolean>();
    const io = new IntersectionObserver(entries => {
      for (const e of entries) seen.set(e.target.id, e.isIntersecting);
      const first = ids.find(id => seen.get(id));
      if (first) setCurrent(first);
    }, { root, rootMargin: '-70px 0px -55% 0px' });
    ids.forEach(id => { const el = document.getElementById(id); if (el) io.observe(el); });
    return () => io.disconnect();
  }, [ids]);
  return current;
}

export default function ModFunRun() {
  const release = useQuery({
    queryKey: ['funrun-release'],
    queryFn: async () => {
      const r = await fetch(`${BASE}/funrun.json`, { cache: 'no-cache' });
      return r.ok ? await r.json() as Release : null;
    },
    staleTime: 5 * 60_000,
  });
  const changelog = useQuery({
    queryKey: ['funrun-changelog'],
    queryFn: async () => {
      const r = await fetch(`${BASE}/CHANGELOG.md`, { cache: 'no-cache' });
      return r.ok ? await r.text() : null;
    },
    staleTime: 5 * 60_000,
  });
  // The newest version shows; older ones fold into "Older versions".
  const changes = useMemo(() => {
    if (!changelog.data) return null;
    const md = changelog.data.replace(/^# .*\r?\n/, '');
    const parts = md.split(/^(?=## )/m).filter(p => p.trim());
    const html = (s: string) => DOMPurify.sanitize(new Marked().parse(s, { gfm: true }) as string);
    return { latest: html(parts[0] ?? ''), older: parts.length > 1 ? html(parts.slice(1).join('')) : null };
  }, [changelog.data]);

  const ids = useMemo(() => SECTIONS.map(s => s.id), []);
  const inView = useSectionInView(ids);

  const r = release.data;
  const zip = r ? `${BASE}/${r.file}` : null;

  return (
    <div className="chars-page tracker-page funrun-page">
      <SEO
        title="FunRun mod"
        description="FunRun for Valheim: speedrun Boss Runs and Trophy Runs against the clock, with a live HUD, faster boats and processing, better map markers and map replay."
        path="/mods/funrun"
      />
      <div className="funrun-hero">
        <img src={`${BASE}/icon.png`} alt="" width={96} height={96} />
        <div>
          <h1>FunRun</h1>
          <ul className="funrun-tagline">
            <li>Speedrun Valheim: fresh world, fresh character, the clock is on</li>
            <li>Boss Runs and Trophy Runs from the <strong>All Runs</strong> tab</li>
          </ul>
        </div>
      </div>

      <div className="tracker-get">
        <a className="funrun-download" href={THUNDERSTORE} target="_blank" rel="noreferrer">Get FunRun on Thunderstore</a>
        <span className="tracker-meta">
          {r ? <>Latest {r.version} · {r.released} · </> : null}<strong className="funrun-beta">Beta</strong>: tell us what breaks
        </span>
      </div>

      <nav className="funrun-jump" aria-label="On this page">
        {SECTIONS.map(s => (
          <a key={s.id} href={`#${s.id}`} className={inView === s.id ? 'active' : ''}>{s.label}</a>
        ))}
      </nav>

      <section id="features">
        <h2>Features</h2>
        <FunRunFeatures />
      </section>

      <section id="more-fun">
        <h2>More Fun <span className="funrun-new">New</span></h2>
        <p className="tracker-meta">
          Surprises in the world. On in <strong>Quick 3h</strong> and in the <strong>Quick</strong> and <strong>Relaxed</strong> Boss Runs,
          or tick <strong>More Fun</strong> in a Custom run. Click one to spoil it.
        </p>
        <div className="funrun-spoilers">
          {SURPRISES.map(s => (
            <details key={s.name}>
              <summary>{s.name}<span>Spoiler</span></summary>
              <ul>{s.points.map(p => <li key={p}>{p}</li>)}</ul>
            </details>
          ))}
        </div>
      </section>

      <section id="install">
        <h2>Install with Gale</h2>
        <p className="tracker-meta">
          <a href="https://github.com/Kesomannen/gale" target="_blank" rel="noreferrer">Gale</a> is a free mod manager: it keeps modded Valheim
          apart from your normal game and keeps FunRun up to date.
        </p>
        <ol className="chars-steps">
          <li>In Gale, pick <strong>Valheim</strong> and make a profile, e.g. <em>FunRun</em>.</li>
          <li><strong>Browse</strong>: search for <strong>FunRun</strong> and install it. Gale adds BepInExPack for you.</li>
          <li><strong>Launch game</strong>: the main menu now shows upcoming FunRun events, with <strong>New Run</strong> and <strong>All Runs</strong> buttons.</li>
        </ol>
        <ul className="funrun-kit-notes">
          <li>New version out? Gale shows it on the mod: click <strong>Update</strong>.</li>
          <li>r2modman and the Thunderstore app work the same way: search for FunRun.</li>
        </ul>

        <details className="tracker-direct">
          <summary>Download it yourself</summary>
          <p className="tracker-meta">
            {zip ? <a href={zip} download>Download FunRun {r!.version}</a> : (release.isLoading ? 'Loading…' : 'No download yet.')}
            {r && <> · {(r.size / 1024).toFixed(0)} KB · {r.released}</>}. You'll have to update it by hand.
          </p>
          <ul className="funrun-kit-notes">
            <li><strong>Gale:</strong> <strong>Import</strong> › <strong>Local mod</strong> › pick the zip (don&apos;t unzip it).</li>
            <li>
              <strong>By hand:</strong> install <a href="https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/" target="_blank" rel="noreferrer">BepInExPack Valheim</a>,
              then copy <code>plugins/FunRun.dll</code> from the zip into <code>Valheim/BepInEx/plugins</code>.
            </li>
          </ul>
          {r && <code className="tracker-hash">SHA-256 {r.sha256}</code>}
        </details>
      </section>

      <section id="streamers">
        <h2>Streamer kit</h2>
        <ul className="funrun-kit-notes">
          <li>Free to use in streams, overlays, thumbnails and videos</li>
          <li>Transparent PNGs unless noted; click to download</li>
        </ul>
        <div className="funrun-kit">
          {KIT_ITEMS.map(k => (
            <a key={k.file} className={'funrun-kit-item' + (k.wide ? ' wide' : '')} href={`${KIT}/${k.file}`} download>
              <span className={`funrun-kit-preview ${k.bg ?? 'dark'}`}>
                <img src={`${KIT}/${k.file}`} alt={k.name} loading="lazy" />
              </span>
              <span className="funrun-kit-name">{k.name}</span>
              <span className="funrun-kit-size">{k.size}</span>
            </a>
          ))}
        </div>
        <p className="tracker-meta">
          Runner as SVG: <a href={`${KIT}/funrun-runner-lime.svg`} download>funrun-runner-lime.svg</a>
        </p>
      </section>

      <p className="funrun-thanks">
        Special thanks to <strong>Goathorse</strong> (<a href="https://thunderstore.io/c/valheim/p/oathorse/TrophyHuntMod/" target="_blank" rel="noreferrer">oathorse</a>),
        the greatest of all time, and the original author of TrophyHuntMod, which inspired FunRun.
      </p>

      <section id="changelog">
        <h2>Changelog</h2>
        {changes
          ? <>
              <div className="funrun-changelog" dangerouslySetInnerHTML={{ __html: changes.latest }} />
              {changes.older && (
                <details className="tracker-direct funrun-older">
                  <summary>Older versions</summary>
                  <div className="funrun-changelog" dangerouslySetInnerHTML={{ __html: changes.older }} />
                </details>
              )}
            </>
          : <p className="tracker-meta">{changelog.isLoading ? 'Loading…' : 'No changelog yet.'}</p>}
      </section>
    </div>
  );
}
