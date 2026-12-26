// The FunRun page's feature grid. Icons are Tabler Icons (MIT License, Copyright (c) 2020-2026 Paweł Kuna),
// https://tabler.io/icons: their outline paths, drawn in the card's accent colour.

interface Feature {
  title: string;
  icon: string[];
  points: string[];
  soon?: boolean;
  isNew?: boolean; // just released: a pulsing icon and a New badge
}

const FEATURES: Feature[] = [
  {
    title: 'Trophy Runs',
    icon: ['M8 21l8 0', 'M12 17l0 4', 'M7 4l10 0', 'M17 4v8a5 5 0 0 1 -10 0v-8',
      'M3 9a2 2 0 1 0 4 0a2 2 0 1 0 -4 0', 'M17 9a2 2 0 1 0 4 0a2 2 0 1 0 -4 0'],
    points: ['Every unique trophy scores', 'Finish a biome for a bonus', 'Live score on a light HUD'],
  },
  {
    title: 'Boss Runs',
    icon: ['M20 4v5l-9 7l-4 4l-3 -3l4 -4l7 -9z', 'M6.5 11.5l6 6'],
    points: ['All 8 bosses, any order, against the clock', 'Summon items tracked as you go', 'Classic, Quick, Immortal or Casual'],
  },
  {
    title: 'Run presets',
    icon: ['M12 6a2 2 0 1 0 4 0a2 2 0 1 0 -4 0', 'M4 6l8 0', 'M16 6l4 0', 'M6 12a2 2 0 1 0 4 0a2 2 0 1 0 -4 0',
      'M4 12l2 0', 'M10 12l10 0', 'M15 18a2 2 0 1 0 4 0a2 2 0 1 0 -4 0', 'M4 18l11 0', 'M19 18l1 0'],
    points: ['Hunt, Rush, Casual or Custom', 'Fair or 100% trophy drops', 'Countdowns from 2 to 5 hours'],
  },
  {
    title: 'Map Markers',
    icon: ['M9 11a3 3 0 1 0 6 0a3 3 0 0 0 -6 0',
      'M17.657 16.657l-4.243 4.243a2 2 0 0 1 -2.827 0l-4.244 -4.243a8 8 0 1 1 11.314 0'],
    points: ['Nearby places mark themselves', 'Beehives, shipwrecks, dungeons', 'Automatic portal marking'],
  },
  {
    title: 'Death Penalty scoring',
    icon: ['M12 4c4.418 0 8 3.358 8 7.5c0 1.901 -.755 3.637 -2 4.96l0 2.54a1 1 0 0 1 -1 1h-10a1 1 0 0 1 -1 -1v-2.54c-1.245 -1.322 -2 -3.058 -2 -4.96c0 -4.142 3.582 -7.5 8 -7.5',
      'M10 17v3', 'M14 17v3', 'M8 11a1 1 0 1 0 2 0a1 1 0 1 0 -2 0', 'M14 11a1 1 0 1 0 2 0a1 1 0 1 0 -2 0'],
    points: ['Deaths and logouts cost points', 'Harder penalty, bigger cost', 'Cheat Death: return where you fell'],
  },
  {
    title: 'Run summary',
    icon: ['M3 7a2 2 0 1 0 4 0a2 2 0 1 0 -4 0', 'M14 15a2 2 0 1 0 4 0a2 2 0 1 0 -4 0',
      'M15 6a3 3 0 1 0 6 0a3 3 0 1 0 -6 0', 'M3 18a3 3 0 1 0 6 0a3 3 0 1 0 -6 0',
      'M9 17l5 -1.5', 'M6.5 8.5l7.81 5.37', 'M7 7l8 -1'],
    points: ['Your final score and time', 'When each biome set was finished', 'When each boss fell'],
  },
  {
    title: 'Map replay',
    icon: ['M3 19a2 2 0 1 0 4 0a2 2 0 0 0 -4 0', 'M19 7a2 2 0 1 0 0 -4a2 2 0 0 0 0 4',
      'M11 19h5.5a3.5 3.5 0 0 0 0 -7h-8a3.5 3.5 0 0 1 0 -7h4.5'],
    points: ['Your path drawn on the map', 'Play, scrub and follow it', 'Trophies, portals and deaths marked'],
  },
  {
    title: 'Faster boats',
    icon: ['M2 20a2.4 2.4 0 0 0 2 1a2.4 2.4 0 0 0 2 -1a2.4 2.4 0 0 1 2 -1a2.4 2.4 0 0 1 2 1a2.4 2.4 0 0 0 2 1a2.4 2.4 0 0 0 2 -1a2.4 2.4 0 0 1 2 -1a2.4 2.4 0 0 1 2 1a2.4 2.4 0 0 0 2 1a2.4 2.4 0 0 0 2 -1',
      'M4 18l-1 -3h18l-1 3', 'M11 12h7l-7 -9v9', 'M8 7l-2 5'],
    points: ['Up to 2x top speed', 'Sailing and paddling', 'Less time at sea, more hunting'],
  },
  {
    title: 'Faster processing',
    icon: ['M6.5 7h11', 'M6.5 17h11', 'M6 20v-2a6 6 0 1 1 12 0v2a1 1 0 0 1 -1 1h-10a1 1 0 0 1 -1 -1z',
      'M6 4v2a6 6 0 1 0 12 0v-2a1 1 0 0 0 -1 -1h-10a1 1 0 0 0 -1 1z'],
    points: ['Up to 10x faster', 'Smelters, kilns, fermenters, sap', 'Crops and trees grow faster too'],
    isNew: true,
  },
  {
    title: 'Events',
    icon: ['M4 7a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2l0 -12',
      'M16 3l0 4', 'M8 3l0 4', 'M4 11l16 0', 'M8 15h2v2h-2l0 -2'],
    points: ['Race others on the same seed', 'Random "god" seeds', 'Join with Discord'],
    soon: true,
  },
];

export default function FunRunFeatures() {
  return (
    <div className="funrun-features">
      {FEATURES.map(f => (
        <div key={f.title} className={'funrun-feature' + (f.soon ? ' soon' : '') + (f.isNew ? ' new' : '')}>
          <span className="funrun-feature-icon">
            <svg viewBox="0 0 24 24" width={32} height={32} fill="none" stroke="currentColor" strokeWidth={1.75}
              strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
              {f.icon.map(d => <path key={d} d={d} />)}
            </svg>
          </span>
          <div>
            <h3>
              {f.title}
              {f.soon && <span className="funrun-soon">Coming soon</span>}
              {f.isNew && <span className="funrun-new">New</span>}
            </h3>
            <ul>{f.points.map(p => <li key={p}>{p}</li>)}</ul>
          </div>
        </div>
      ))}
    </div>
  );
}
