import { EventStatus } from '../domain/event';
import { EventRow, useEventsLatest, useEventsUpcoming } from './useEvents';
import { useFunRunEvents } from './useFunRunEvents';

// The home page's events: the site's own and FunRun's in one list. The two are numbered apart, so each says where its page is.

export type HomeEvent = EventRow & { to: string };

const site = (rows?: EventRow[]): HomeEvent[] => (rows ?? []).map(e => ({ ...e, to: `/events/${e.id}` }));
const funRun = (rows?: EventRow[]): HomeEvent[] => (rows ?? []).map(e => ({ ...e, to: `/events/funrun/${e.id}` }));
const start = (e: EventRow) => new Date(e.startAt).getTime();
const soonest = (a: EventRow, b: EventRow) => start(a) - start(b);
/** Live ones first, then the newest. */
const newest = (a: EventRow, b: EventRow) => a.status - b.status || start(b) - start(a);

/** The site's two latest events and FunRun's two. If FunRun's can't load, the site's still show. */
export function useHomeLatest() {
  const { data, isError, isPending } = useEventsLatest();
  const { data: fun } = useFunRunEvents();
  const ours = funRun(fun?.data).filter(e => e.status >= EventStatus.Live).sort(newest).slice(0, 2);
  return { events: [...site(data?.data), ...ours].sort(newest), isError, isPending };
}

/** What the site has coming up, and FunRun's next three. */
export function useHomeUpcoming() {
  const { data, isError, isPending } = useEventsUpcoming();
  const { data: fun } = useFunRunEvents();
  const ours = funRun(fun?.data).filter(e => e.status < EventStatus.Live).sort(soonest).slice(0, 3);
  return { events: [...site(data?.data), ...ours].sort(soonest), isError, isPending };
}
