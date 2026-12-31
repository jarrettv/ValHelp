import { useHomeUpcoming } from '../hooks/useHomeEvents';
import EventPreview from './EventPreview';

export default function EventsUpcoming() {
  const { events, isError, isPending } = useHomeUpcoming();

  if (isPending) {
    return <div>Loading...</div>;
  }

  if (isError) {
    return <div>Problem loading upcoming events</div>;
  }

  return (
    <div>
      {events.map(event => (
        <EventPreview key={event.to} event={event} to={event.to} />
      ))}
      {events.length === 0 && <section className="competition empty">No upcoming events</section>}
    </div>
  );
};
