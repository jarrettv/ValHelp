import { Link, useParams, Navigate, useSearchParams } from "react-router";
import { useEvent, useEventByPassword } from "./hooks/useEvent";
import Spinner from "./components/Spinner";
import Trophy from "./components/Trophy";
import TimeUntil from "./components/TimeUntil";
import TimeAgo from "./components/TimeAgo";
import { getFriendlyDateRange, getShortDateRange } from "./utils/date";
import React from "react";
import { Scoring } from "./components/Scoring";
import EventStandings from "./components/EventStandings";
import EventMap from "./components/EventMap";
import { useAuth } from "./contexts/AuthContext";
import Register from "./components/Register";
import { Event as Ev, EventStatus, GetEventState } from "./domain/event";
import EventPlayers from "./components/EventPlayers";
import Lock from "./components/Lock";
import LiveMapGate from "./components/LiveMapGate";

export default function Event() {
  const { id, password } = useParams();
  const [searchParams] = useSearchParams();
  const { status } = useAuth();
  
  // Determine if we're accessing by password or ID
  const isPasswordAccess = password !== undefined;
  const eventId = isPasswordAccess ? 0 : parseInt(id!);
  const queryPassword = searchParams.get('password');
  
  const { data: eventById, isPending: isPendingById, isError: isErrorById } = useEvent(eventId, queryPassword || undefined);
  const { data: eventByPassword, isPending: isPendingByPassword, isError: isErrorByPassword } = useEventByPassword(password || "");
  
  const data = isPasswordAccess ? eventByPassword : eventById;
  const isPending = isPasswordAccess ? isPendingByPassword : isPendingById;
  const isError = isPasswordAccess ? isErrorByPassword : isErrorById;

  const [tab, setTab] = React.useState<'standings' | 'map'>('standings');
  const [mapAgreed, setMapAgreed] = React.useState(false);
  const [participantAcknowledged, setParticipantAcknowledged] = React.useState(false);
  // Your registration form, opened from "Edit entry" on your own player row.
  const [editingEntry, setEditingEntry] = React.useState(false);

  React.useEffect(() => {
    if (tab === 'map') {
      document.body.classList.add('map-open');
      return () => document.body.classList.remove('map-open');
    }
  }, [tab]);

  // Redirect to ID-based URL if accessing via password and we have the data
  if (isPasswordAccess && data && !isPending) {
    return <Navigate to={`/events/${data.id}?password=${password}`} replace />;
  }

  function showRegistration(event: Ev) {
    if (event.status === EventStatus.New) return true;
    if (event.status >= EventStatus.Live && event.players.find(x => x.userId === status?.id)) return true;
    return false;
  }

  return (<>
    {isPending && <div><Spinner /></div>}
    {!isPending && isError && (
      <div className="card" style={{textAlign: "center", padding: "3rem 2rem"}}>
        <Lock style={{width: "3rem", height: "3rem", margin: "0 auto 1rem"}} />
        <h3>Event not found</h3>
        <p style={{opacity: 0.7}}>This event doesn't exist or is private. If it's a private event, you'll need the invite link from the organizer.</p>
        <Link to="/events">Browse public events</Link>
      </div>
    )}
    {!isPending && data && (

      <div className={data.status === EventStatus.Live ? "competition live" : "competition"}>
        {/* Edits the whole event. Worded and styled apart from "Edit entry" in
            <Register>, which only changes your own registration. */}
        { status && (status.id === data.ownerId || status.id === 1) && <div className="alert info event-admin-bar"><div>Event last updated <TimeAgo targetTime={new Date(data.updatedAt)} /> ago by {data.updatedBy}</div>

        <Link className="event-edit-link" to={`/events/${data.id}/edit`}>✎ Edit event</Link>
        </div>}
        <div style={{ display: "flex" }}>
          <Trophy style={{opacity:data.status === EventStatus.Draft ? 0.2 : 1}} private={data.isPrivate} />
          <div className="competition-info">
            <h3 style={{fontSize:"1.5rem"}}>{data.name}</h3>
            <div className="timing wide">
              {getFriendlyDateRange(new Date(data.startAt), new Date(data.endAt))}
            </div>
            <div className="timing mobile">
              {getShortDateRange(new Date(data.startAt), new Date(data.endAt))}
            </div>
          </div>
          <div className="seed">
            <div style={{opacity:0.6}}>Seed</div>
            <div style={{marginTop:"-0.3rem"}}>{data.seed}</div>
          </div>
        </div>

        <EventStatusArea event={data} />

        {showRegistration(data) && <Register eventId={data.id} player={data.players.find(x => x.userId === status?.id)} editing={editingEntry} onEditingChange={setEditingEntry} />}

        {data.status >= EventStatus.Live && (
          <div className="event-tabs">
            <button className={tab === 'standings' ? 'active' : ''} onClick={() => setTab('standings')}>Standings</button>
            <button className={tab === 'map' ? 'active' : ''} onClick={() => setTab('map')}>Map</button>
          </div>
        )}

        {data.status < EventStatus.Live && <EventPlayers players={data.players} onEditSelf={showRegistration(data) ? () => setEditingEntry(true) : undefined} /> }
        {data.status >= EventStatus.Live && tab === 'standings' && <EventStandings players={data.players} onEditSelf={showRegistration(data) ? () => setEditingEntry(true) : undefined} /> }
        {data.status >= EventStatus.Live && tab === 'map' && (
          data.status === EventStatus.Live ? (
            <LiveMapGate
              isParticipant={!!data.players.find(x => x.userId === status?.id && x.status >= 0)}
              participantAcknowledged={participantAcknowledged}
              onParticipantAcknowledge={() => setParticipantAcknowledged(true)}
              mapAgreed={mapAgreed}
              onAgree={() => setMapAgreed(true)}
            >
              <EventMap event={data} onClose={() => setTab('standings')} />
            </LiveMapGate>
          ) : (
            <EventMap event={data} onClose={() => setTab('standings')} />
          )
        )}

        {data.players.length === 0 && tab === 'standings' && <div className="card">No players yet</div>}
        
        {data.isPrivate && data.privatePassword && (
          <div className="card" style={{marginBottom: "1rem"}}>
            <div style={{display: "flex", alignItems: "center", gap: "0.5rem"}}>
              <Lock style={{width: "1.5rem", height: "1.5rem"}} />
              <input 
                type="text" 
                value={`${window.location.origin}/events/private/${data.privatePassword}`}
                readOnly
                style={{flex: 1, padding: "0.5rem", fontFamily: "monospace"}}
              />
              <button 
                onClick={() => navigator.clipboard.writeText(`${window.location.origin}/events/private/${data.privatePassword}`)}
                style={{padding: "0.5rem 1rem"}}
              >
                Copy
              </button>
            </div>
          </div>
        )}

        <p>
          {data.desc.split('\n').map((item, idx) => (
            <React.Fragment key={idx}>
              {item}
              <br />
            </React.Fragment>
          ))}
        </p>
        <Scoring scoring={data.scoring} />

      </div>
    )}
  </>
  );
}

function EventStatusArea({ event }: { event: Ev}) {


  const [state, setState] = React.useState(GetEventState(event));

  React.useEffect(() => {
    const interval = setInterval(() => {
      setState(GetEventState(event));
    }, 1000);

    return () => clearInterval(interval);
  }, [event]);

  return (
    <>
      {state === "draft" && <div className="status info">Draft events aren't visible until you mark them ready</div>}
      {state === "wait" && <div className="status info">Event scheduled <TimeUntil targetTime={new Date(event.startAt)} /> from now</div>}
      {state === "rand" && <div className="status active">✨ Seed will roll in <TimeUntil targetTime={new Date(new Date(event.startAt).getTime() - 1000 * 60 * 5)} /> ✨</div>}
      {state === "roll" && <div className="status active">✨ Rolling a random seed... ✨</div>}
      {state === "seed" && <div className="status active">✨ Seed available, starting in <TimeUntil targetTime={new Date(event.startAt)} /> ✨</div>}
      {state === "soon" && <div className="status active">✨ Starting in <TimeUntil targetTime={new Date(event.startAt)} /> ✨</div>}
      {state === "start" && <div className="status active">✨ Starting NOW ✨</div>}
      {state === "live" && <div className="status active">LIVE for another <TimeUntil targetTime={new Date(event.endAt)} /></div>}
      {state === "over" && <div className="status info">Event ended <TimeAgo targetTime={new Date(event.endAt)} /> ago</div>}
      {state === "old" && <div className="status info">Event ended a long time ago</div>}
    </>
  );
}