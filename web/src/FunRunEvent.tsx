import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import EventMap from './components/EventMap';
import EventPlayers from './components/EventPlayers';
import EventStandings from './components/EventStandings';
import LiveMapGate from './components/LiveMapGate';
import SEO from './components/SEO';
import Spinner from './components/Spinner';
import TimeAgo from './components/TimeAgo';
import TimeUntil from './components/TimeUntil';
import Trophy from './components/Trophy';
import { useAuth } from './contexts/AuthContext';
import { EventStatus } from './domain/event';
import { useFunRunEvent } from './hooks/useFunRunEvents';
import { getFriendlyDateRange, getFriendlyStart, getShortDateRange } from './utils/date';

// /events/funrun/:id: a FunRun event for people watching: the standings, and everyone on the map as they play.

export default function FunRunEvent() {
  const id = Number(useParams().id);
  const { status } = useAuth();
  const { data, isPending } = useFunRunEvent(id);
  const [tab, setTab] = useState<'standings' | 'map'>('standings');
  const [agreed, setAgreed] = useState(false);
  const [finished, setFinished] = useState(false);

  useEffect(() => {
    if (tab !== 'map') return;
    document.body.classList.add('map-open');
    return () => document.body.classList.remove('map-open');
  }, [tab]);

  if (isPending) return <Spinner />;
  if (!data) return (
    <div className="card" style={{ textAlign: 'center', padding: '3rem 2rem' }}>
      <h3>Event not found</h3>
      <p>It was cancelled, or it&apos;s private: those show only to the people in them, when they&apos;re logged in.</p>
      <Link to="/events/all/funrun">All FunRun events</Link>
    </div>
  );

  const start = new Date(data.startAt), end = new Date(data.endAt);
  const live = data.status === EventStatus.Live;
  const map = <EventMap event={{ ...data, endAt: data.playedTo }} pathsUrl={`/api/funrun/events/${id}/paths`} onClose={() => setTab('standings')} />;
  return (
    <div className={live ? 'competition live' : 'competition'}>
      <SEO title={data.name} path={`/events/funrun/${id}`} noindex={data.isPrivate} description={`FunRun ${data.kind === 'Boss' ? 'Boss Run' : 'Trophy Run'}, ${data.run}: standings and live map.`} />
      <div style={{ display: 'flex' }}>
        <Trophy private={data.isPrivate} />
        <div className="competition-info">
          <h3 style={{ fontSize: '1.5rem' }}>{data.name}</h3>
          <div className="timing wide">{data.noLimit ? getFriendlyStart(start) : getFriendlyDateRange(start, end)}</div>
          <div className="timing mobile">{data.noLimit ? getFriendlyStart(start, true) : getShortDateRange(start, end)}</div>
          <div className="timing">
            {data.kind === 'Boss' ? 'Boss Run' : 'Trophy Run'} · {data.run}{data.tournament !== null && <> · {data.tournament ? 'Tournament' : 'Practice'}</>}{data.noLimit && <> · No time limit</>}
          </div>
        </div>
        {data.seed && <div className="seed"><div style={{ opacity: 0.6 }}>Seed</div><div style={{ marginTop: '-0.3rem' }}>{data.seed}</div></div>}
      </div>

      {data.status === EventStatus.New && <div className="status info">Starts in <TimeUntil targetTime={start} />. Sign up in the game, with <Link to="/mods/funrun">FunRun</Link>.</div>}
      {live && <div className="status active">{data.noLimit ? <>LIVE for <TimeAgo targetTime={start} /></> : <>LIVE for another <TimeUntil targetTime={end} /></>}</div>}
      {data.status === EventStatus.Over && <div className="status info">Event ended <TimeAgo targetTime={end} /> ago</div>}

      {data.status === EventStatus.New ? <EventPlayers players={data.players} /> : (
        <>
          <div className="event-tabs">
            <button className={tab === 'standings' ? 'active' : ''} onClick={() => setTab('standings')}>Standings</button>
            <button className={tab === 'map' ? 'active' : ''} onClick={() => setTab('map')}>Map</button>
          </div>
          {tab === 'standings' ? <EventStandings players={data.players} /> : !live ? map : (
            <LiveMapGate
              isParticipant={data.players.some(p => p.userId === status?.id)}
              participantAcknowledged={finished}
              onParticipantAcknowledge={() => setFinished(true)}
              mapAgreed={agreed}
              onAgree={() => setAgreed(true)}
            >
              {map}
            </LiveMapGate>
          )}
        </>
      )}
      {data.players.length === 0 && <div className="card">No players yet</div>}
    </div>
  );
}
