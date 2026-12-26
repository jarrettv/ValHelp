import { useEffect, useState } from 'react';
import { worldPicture, type PictureSpec, type WorldPicture } from './worldPictures';

export interface PictureState { picture?: WorldPicture; loading: boolean; error?: string }

/** The picture for a spec, once drawn; none while another is being drawn. */
export function useWorldPicture(spec: PictureSpec | null): PictureState {
  const key = spec && JSON.stringify(spec);
  const [done, setDone] = useState<{ key: string; picture?: WorldPicture; error?: string } | null>(null);
  useEffect(() => {
    if (!key) return;
    let current = true;
    worldPicture(JSON.parse(key) as PictureSpec).then(
      picture => { if (current) setDone({ key, picture }); },
      e => { if (current) setDone({ key, error: e instanceof Error ? e.message : String(e) }); });
    return () => { current = false; };
  }, [key]);
  return done && done.key === key ? { picture: done.picture, error: done.error, loading: false } : { loading: !!key };
}

/** A value once it has stopped changing for `ms`. */
export function useSettled<T>(value: T, ms: number): T {
  const [settled, setSettled] = useState(value);
  useEffect(() => {
    const t = setTimeout(() => setSettled(value), ms);
    return () => clearTimeout(t);
  }, [value, ms]);
  return settled;
}
