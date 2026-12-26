import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import './HomeFunRunCard.css';

// The FunRun mod on the home page: its icon, what it is in a line, the latest version and a link to its page.
export default function HomeFunRunCard() {
  const release = useQuery({
    queryKey: ['funrun-release'],
    queryFn: async () => {
      const r = await fetch('/funrun/funrun.json', { cache: 'no-cache' });
      return r.ok ? await r.json() as { version: string } : null;
    },
    staleTime: 5 * 60_000,
  });
  return (
    <Link to="/mods/funrun" className="home-funrun">
      <img src="/funrun/icon.png" alt="" width={72} height={72} />
      <div className="home-funrun-text">
        <h2>FunRun mod <span className="home-funrun-new">New: Faster processing</span></h2>
        <ul>
          <li>Speedrun Valheim against the clock</li>
          <li>Boss Runs and Trophy Runs, live HUD</li>
          <li>Faster boats and processing, map markers, map replay</li>
        </ul>
      </div>
      <span className="home-funrun-go">
        Get FunRun{release.data ? ` ${release.data.version}` : ''}
      </span>
    </Link>
  );
}
