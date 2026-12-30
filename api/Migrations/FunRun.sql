-- FunRun events (ModuleFunRun): the mod's Wednesday practice and Saturday tournament, hosted and
-- private events, who's in, and how they did. Sign-in reuses char_devices / char_device_links.
START TRANSACTION;

  CREATE TABLE IF NOT EXISTS funrun_events (
    id serial PRIMARY KEY,
    name text NULL,
    start_at timestamptz NOT NULL,
    end_at timestamptz NOT NULL,
    kind text NOT NULL,
    run text NOT NULL,
    rules jsonb NULL,
    host_id integer NULL REFERENCES users (id) ON DELETE CASCADE,
    official_key text NULL UNIQUE,
    code text NULL UNIQUE,
    seed text NULL,
    tournament boolean NULL,
    cancelled boolean NOT NULL DEFAULT false,
    created_at timestamptz NOT NULL
  );
  CREATE INDEX IF NOT EXISTS ix_funrun_events_end_at ON funrun_events (end_at);

  CREATE TABLE IF NOT EXISTS funrun_entries (
    event_id integer NOT NULL REFERENCES funrun_events (id) ON DELETE CASCADE,
    user_id integer NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    joined_at timestamptz NOT NULL,
    left_at timestamptz NULL,
    loaded_at timestamptz NULL,
    done_at timestamptz NULL,
    updated_at timestamptz NULL,
    log jsonb NOT NULL DEFAULT '{}',
    score integer NOT NULL DEFAULT 0,
    count integer NOT NULL DEFAULT 0,
    last_at double precision NOT NULL DEFAULT 0,
    PRIMARY KEY (event_id, user_id)
  );
  CREATE INDEX IF NOT EXISTS ix_funrun_entries_user_id ON funrun_entries (user_id);

  -- Where each player went, 9 bytes a point, about 60 KB for 4 hours.
  CREATE TABLE IF NOT EXISTS funrun_paths (
    event_id integer NOT NULL,
    user_id integer NOT NULL,
    points bytea NOT NULL,
    last_t real NOT NULL,
    PRIMARY KEY (event_id, user_id),
    FOREIGN KEY (event_id, user_id) REFERENCES funrun_entries (event_id, user_id) ON DELETE CASCADE
  );

  CREATE TABLE IF NOT EXISTS funrun_players (
    user_id integer PRIMARY KEY REFERENCES users (id) ON DELETE CASCADE,
    name text NOT NULL
  );

COMMIT;
