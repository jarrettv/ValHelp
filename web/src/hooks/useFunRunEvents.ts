import { useQuery } from '@tanstack/react-query';
import { Event, EventStatus } from '../domain/event';
import { EventsResponse } from './useEvents';

// FunRun's events (api ModuleFunRun/FunRunWatch.cs), for people watching. Joining and hosting happen in the game.

export interface FunRunEvent extends Pick<Event, 'id' | 'name' | 'startAt' | 'endAt' | 'status' | 'seed' | 'isPrivate' | 'players'> {
  kind: 'Trophy' | 'Boss';
  run: string;
  /** Null until it's settled, 48 hours ahead. */
  tournament: boolean | null;
  /** A Boss Run: it ends when everyone is done, or after 2 days. */
  noLimit: boolean;
  /** When the last thing in it happened: the end of its replay. */
  playedTo: Date;
}

async function get<T>(path: string): Promise<T> {
  const response = await fetch(`/api/funrun/${path}`);
  if (!response.ok) throw new Error(String(response.status));
  return response.json();
}

export const useFunRunEvents = () =>
  useQuery({ queryKey: ['funrun-events'], queryFn: () => get<EventsResponse>('watch'), staleTime: 30_000, refetchInterval: 60_000 });

export const useFunRunEvent = (id: number) =>
  useQuery({
    queryKey: ['funrun-event', id],
    queryFn: () => get<FunRunEvent>(`events/${id}/watch`),
    retry: 1,
    refetchInterval: q => !q.state.data || q.state.data.status > EventStatus.Live ? false : q.state.data.status === EventStatus.Live ? 5_000 : 15_000,
  });
