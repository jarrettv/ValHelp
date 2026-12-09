/**
 * How often the runs pages check for new saves. The tracker uploads on every game save
 * (autosave or logout) and nothing pushes them to the browser, so open pages poll, as the
 * OBS boss overlay does. react-query pauses the polling while the tab is hidden.
 */
export const LIVE_POLL_MS = 10_000;
