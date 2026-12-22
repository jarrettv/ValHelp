import { useMemo } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Marked } from 'marked';
import DOMPurify from 'dompurify';
import SEO from './components/SEO';
import './Characters.css';
import './ModFunRun.css';

// /mods/funrun: the FunRun Valheim mod. Each FunRun release (tools/release.ps1 in the FunRun repo) drops three
// files in public/funrun: the package zip, funrun.json describing it, and CHANGELOG.md. This page only reads them,
// so a release never needs a code change here.

const BASE = '/funrun';

interface Release {
  version: string;
  file: string;
  sha256: string;
  size: number;
  released: string;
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
  const changes = useMemo(() => {
    if (!changelog.data) return null;
    // The file's own "# Changelog" title is the section heading here.
    const md = changelog.data.replace(/^# .*\r?\n/, '');
    return DOMPurify.sanitize(new Marked().parse(md, { gfm: true }) as string);
  }, [changelog.data]);

  const r = release.data;
  const zip = r ? `${BASE}/${r.file}` : null;

  return (
    <div className="chars-page tracker-page funrun-page">
      <SEO
        title="FunRun mod"
        description="FunRun: Fun Games for Valheim. Trophy Runs with live scoring, Hunt and Rush presets, fair trophy drops and countdown timers."
        path="/mods/funrun"
      />
      <div className="funrun-hero">
        <img src={`${BASE}/icon.png`} alt="" width={96} height={96} />
        <div>
          <h1>FunRun</h1>
          <p>
            Fun Games for Valheim. Start a fresh world and character, race the clock, and score the run. FunRun adds
            a <strong>Fun Games</strong> tab beside Start Game and Join Game.
          </p>
        </div>
      </div>
      <p className="funrun-alpha">
        <strong>Alpha.</strong> Early test builds: expect rough edges, and tell us what you find.
      </p>

      <div className="tracker-get">
        {zip
          ? <a className="funrun-download" href={zip} download>Download FunRun {r!.version}</a>
          : <span className="tracker-meta">{release.isLoading ? 'Loading…' : 'No download yet.'}</span>}
        {r && <span className="tracker-meta">{(r.size / 1024).toFixed(0)} KB · released {r.released}</span>}
      </div>

      <h2>What&apos;s in it</h2>
      <ul className="chars-steps">
        <li><strong>Trophy Runs:</strong> every unique trophy scores, biome sets earn bonuses, deaths and logouts cost points.</li>
        <li><strong>Presets:</strong> Hunt 4h, Hunt 5h, Rush 4h, Casual Hunt, Casual Rush or Custom, so runs on the same preset compare fairly.</li>
        <li><strong>Trophy drops:</strong> Vanilla, Fair, Fixed or 100%. Fair evens out bad luck on rare trophies.</li>
        <li><strong>Time limits:</strong> 2 to 5 hours, or Unlimited. The clock starts when you leave spawn.</li>
        <li><strong>A light HUD:</strong> score, timer, the trophies left in your biome, trophy pins on the map, and the full board on H.</li>
        <li><strong>Coming later:</strong> Boss, Food and Comfort Runs, and events you join with Discord.</li>
      </ul>

      <h2>Install with Gale</h2>
      <p>
        <a href="https://github.com/Kesomannen/gale" target="_blank" rel="noreferrer">Gale</a> is a free mod manager.
        It keeps modded Valheim apart from your normal game.
      </p>
      <ol className="chars-steps">
        <li>Install Gale and pick <strong>Valheim</strong>.</li>
        <li>Make a new profile, for example <em>FunRun</em>.</li>
        <li>On the <strong>Browse</strong> tab, find and install <strong>BepInExPack_Valheim</strong> by denikson.</li>
        <li>{zip ? <a href={zip} download>Download the FunRun zip</a> : 'Download the FunRun zip'}. Don&apos;t unzip it.</li>
        <li>In Gale, open the <strong>Import</strong> menu, choose <strong>Local mod</strong>, and pick the zip.</li>
        <li>Press <strong>Launch game</strong>. The main menu says <em>NOW WITH MORE FUN</em> when it&apos;s working.</li>
      </ol>
      <p className="tracker-meta">
        For a new version, download the new zip and import it the same way. It replaces the old one.
      </p>

      <details className="tracker-direct">
        <summary>Install by hand</summary>
        <ol className="chars-steps">
          <li>
            Install <a href="https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/" target="_blank" rel="noreferrer">BepInExPack Valheim</a> into
            your Valheim folder.
          </li>
          <li>Unzip FunRun and copy <code>plugins/FunRun.dll</code> into <code>Valheim/BepInEx/plugins</code>.</li>
        </ol>
      </details>

      {r && (
        <>
          <h3>Check the file</h3>
          <code className="tracker-hash">SHA-256 {r.sha256}</code>
        </>
      )}

      <h2>Special thanks</h2>
      <p>
        To <strong>Goathorse</strong> (<a href="https://thunderstore.io/c/valheim/p/oathorse/TrophyHuntMod/" target="_blank" rel="noreferrer">oathorse</a>),
        the greatest of all time, and the original author of TrophyHuntMod, which inspired FunRun.
      </p>

      <h2>Changelog</h2>
      {changes
        ? <div className="funrun-changelog" dangerouslySetInnerHTML={{ __html: changes }} />
        : <p className="tracker-meta">{changelog.isLoading ? 'Loading…' : 'No changelog yet.'}</p>}
    </div>
  );
}
