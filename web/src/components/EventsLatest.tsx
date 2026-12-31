import EventHighlight from './EventHighlight';
import { useHomeLatest } from '../hooks/useHomeEvents';

export default function EventsLatest() {
  const { events, isError, isPending } = useHomeLatest();

  if (isPending) {
    return <div>Loading...</div>;
  }

  if (isError) {
    return <div>Problem loading latest events</div>;
  }

  return (
    <div>
      {events.map(event => (
        <EventHighlight key={event.to} event={event} to={event.to} />
      ))}
      {events.length === 0 && <section className="competition empty">No recent events</section>}
    </div>
  );
};
