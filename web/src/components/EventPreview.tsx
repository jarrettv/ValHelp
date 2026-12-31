import { Link } from "react-router";
import Trophy from "./Trophy";
import { EventRow } from "../hooks/useEvents";
import { useEffect, useState } from "react";
import { getFriendlyDateRange, getFriendlyStart, getShortDateRange } from "../utils/date";

interface EventPreviewProps {
  event: EventRow;
  to?: string;
}

export default function EventPreview({ event, to = `/events/${event.id}` }: EventPreviewProps) {
  const [isStartingSoon, setIsStartingSoon] = useState(false);

  useEffect(() => {
    const startAt = new Date(event.startAt);
    const now = new Date();
    const diff = startAt.getTime() - now.getTime();
    setIsStartingSoon(diff < 1000 * 60 * 60);
  }, [event.startAt]);
  
  return (
    <div className="competition row">
      <div style={{ display: "flex" }}>
        <Trophy private={event.isPrivate} />
        <div className="competition-info">
          <h3>
            {event.name} 
            <small>by {event.createdBy}</small>
          </h3>
          <div className="timing wide">
            {event.noLimit ? getFriendlyStart(new Date(event.startAt)) : getFriendlyDateRange(new Date(event.startAt), new Date(event.endAt))}
          </div>
          <div className="timing mobile">
            {event.noLimit ? getFriendlyStart(new Date(event.startAt), true) : getShortDateRange(new Date(event.startAt), new Date(event.endAt))}
          </div>
        </div>
        <Link to={to}>View</Link>
      </div>
      {isStartingSoon && <div className="status active">✨ Starting soon ✨</div>}
      <div style={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: "0.25rem", margin: "0.3rem 0 0 3rem" }}>
        {event.players.map(player => (
          <img
            key={player.id}
            src={player.avatarUrl}
            alt={player.name}
            title={player.name}
            style={{ width: "2rem", height: "2rem", borderRadius: "50%", border: "2px solid white" }}
          />
        ))}
      </div>
    </div>
  );
}