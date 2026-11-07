
-- TCG Tournament System: database schema (Supabase / PostgreSQL)


begin;

-- ---------------------------------------------------------------------
-- Games and card data
-- ---------------------------------------------------------------------

create table if not exists game (
  id   text primary key,                  -- 'pokemon'
  name text not null unique               -- 'Pokémon TCG'
);

insert into game (id, name) values ('pokemon', 'Pokémon TCG')
on conflict (id) do nothing;

-- Already exists from the PoC (ticket #3); created here only on a fresh database.
create table if not exists format (
  id           text primary key,          -- 'standard'
  deck_size    int    not null default 60,
  max_copies   int    not null default 4,
  max_ace_spec int    not null default 1,
  legal_marks  text[] not null default '{}'
);

-- Already exists from the PoC (ticket #3); created here only on a fresh database.
create table if not exists card (
  id              text primary key,       -- 'me5-48'
  name            text   not null,
  supertype       text   not null check (supertype in ('Pokémon', 'Trainer', 'Energy')),
  subtypes        text[] not null default '{}',
  regulation_mark char(1),                -- null for Basic Energy
  set_code        text   not null,
  number          text   not null
);

create index if not exists card_name_idx on card (name);

-- Every card and format belongs to a game. Existing rows become Pokémon.
alter table format add column if not exists game_id text not null default 'pokemon' references game (id);
alter table card   add column if not exists game_id text not null default 'pokemon' references game (id);

-- ---------------------------------------------------------------------
-- Users and collections
-- ---------------------------------------------------------------------

-- "user" is a reserved word in PostgreSQL, hence app_user.
create table if not exists app_user (
  id            bigint generated always as identity primary key,
  username      text not null unique check (char_length(username) between 3 and 30),
  email         text not null unique,
  password_hash text not null,            -- BCrypt hash from T2, never a plain password
  created_at    timestamptz not null default now()
);

-- The cards a user owns. A quantity of 0 means the row is deleted.
create table if not exists collection_entry (
  user_id  bigint not null references app_user (id) on delete cascade,
  card_id  text   not null references card (id),
  quantity int    not null check (quantity > 0),
  primary key (user_id, card_id)
);

-- ---------------------------------------------------------------------
-- Decks
-- ---------------------------------------------------------------------

-- No is_valid column: validity depends on the format and is checked on demand.
create table if not exists deck (
  id         bigint generated always as identity primary key,
  owner_id   bigint not null references app_user (id) on delete cascade,
  name       text   not null check (char_length(name) > 0),
  format_id  text   not null references format (id),
  created_at timestamptz not null default now()
);

create index if not exists deck_owner_idx on deck (owner_id);

-- One row per card line in a deck.
create table if not exists deck_entry (
  deck_id  bigint not null references deck (id) on delete cascade,
  card_id  text   not null references card (id),
  quantity int    not null check (quantity > 0),
  primary key (deck_id, card_id)
);

-- ---------------------------------------------------------------------
-- Tournaments (single elimination: 64 -> 32 -> 16 -> 8 -> 4 -> 2 -> 1)
-- ---------------------------------------------------------------------

create table if not exists tournament (
  id           bigint generated always as identity primary key,
  name         text   not null check (char_length(name) > 0),
  organizer_id bigint not null references app_user (id),
  format_id    text   not null references format (id),
  start_time   timestamptz not null,
  max_players  int    not null default 64 check (max_players in (2, 4, 8, 16, 32, 64)),
  status       text   not null default 'REGISTRATION'
               check (status in ('REGISTRATION', 'RUNNING', 'FINISHED')),
  winner_id    bigint references app_user (id),  -- set when the final is decided
  created_at   timestamptz not null default now()
);

create index if not exists tournament_status_idx on tournament (status);

-- A player and the deck they entered. The deck is validated against the
-- tournament's format by T2 before this row is written.
create table if not exists tournament_registration (
  tournament_id       bigint not null references tournament (id) on delete cascade,
  user_id             bigint not null references app_user (id),
  deck_id             bigint not null references deck (id),
  seed                int    check (seed > 0),            -- set when the bracket is built
  eliminated_in_round int    check (eliminated_in_round > 0),  -- null = still in
  registered_at       timestamptz not null default now(),
  primary key (tournament_id, user_id),
  unique (tournament_id, seed)
);

create index if not exists registration_user_idx on tournament_registration (user_id);

-- Named tournament_round / tournament_match because ROUND and MATCH are SQL words.
create table if not exists tournament_round (
  id            bigint generated always as identity primary key,
  tournament_id bigint not null references tournament (id) on delete cascade,
  round_number  int    not null check (round_number > 0),
  name          text   not null,          -- 'Round of 64' ... 'Final'
  status        text   not null default 'PENDING'
                check (status in ('PENDING', 'RUNNING', 'FINISHED')),
  unique (tournament_id, round_number)
);

-- Always has a winner, no draws (best of 3). Players are null until the
-- previous round's winners move in; player2 null in round 1 = bye.
create table if not exists tournament_match (
  id               bigint generated always as identity primary key,
  round_id         bigint not null references tournament_round (id) on delete cascade,
  bracket_position int    not null check (bracket_position > 0),
  player1_id       bigint references app_user (id),
  player2_id       bigint references app_user (id),
  player1_wins     int    not null default 0 check (player1_wins between 0 and 2),
  player2_wins     int    not null default 0 check (player2_wins between 0 and 2),
  winner_id        bigint references app_user (id),
  next_match_id    bigint references tournament_match (id),  -- null for the final
  status           text   not null default 'PENDING'
                   check (status in ('PENDING', 'BYE', 'FINISHED')),
  unique (round_id, bracket_position),
  check (player1_id is null or player2_id is null or player1_id <> player2_id),
  check (winner_id is null or winner_id = player1_id or winner_id = player2_id)
);

-- ---------------------------------------------------------------------
-- Trading
-- ---------------------------------------------------------------------

create table if not exists trade_listing (
  id         bigint generated always as identity primary key,
  user_id    bigint not null references app_user (id) on delete cascade,
  card_id    text   not null references card (id),
  quantity   int    not null check (quantity > 0),
  value      numeric(10, 2) not null check (value >= 0),  -- stated value, no payments
  type       text   not null check (type in ('HAVE', 'WANT')),
  status     text   not null default 'OPEN' check (status in ('OPEN', 'CLOSED')),
  created_at timestamptz not null default now()
);

create index if not exists listing_card_status_idx on trade_listing (card_id, status);
create index if not exists listing_user_idx        on trade_listing (user_id);

create table if not exists trade (
  id           bigint generated always as identity primary key,
  offerer_id   bigint not null references app_user (id),
  receiver_id  bigint not null references app_user (id),
  status       text   not null default 'PROPOSED'
               check (status in ('PROPOSED', 'ACCEPTED', 'COMPLETED', 'CANCELLED')),
  created_at   timestamptz not null default now(),
  completed_at timestamptz,
  check (offerer_id <> receiver_id),
  check ((status = 'COMPLETED') = (completed_at is not null))
);

create index if not exists trade_offerer_idx  on trade (offerer_id);
create index if not exists trade_receiver_idx on trade (receiver_id);

-- Which cards move in which direction.
create table if not exists trade_item (
  id           bigint generated always as identity primary key,
  trade_id     bigint not null references trade (id) on delete cascade,
  from_user_id bigint not null references app_user (id),
  card_id      text   not null references card (id),
  listing_id   bigint references trade_listing (id),  -- optional: the listing it came from
  quantity     int    not null check (quantity > 0)
);

create index if not exists trade_item_trade_idx on trade_item (trade_id);

-- One rating per user per trade; reputation is computed from these.
create table if not exists trade_rating (
  trade_id   bigint   not null references trade (id) on delete cascade,
  rater_id   bigint   not null references app_user (id),
  rated_id   bigint   not null references app_user (id),
  score      smallint not null check (score between 1 and 5),
  comment    text,
  created_at timestamptz not null default now(),
  primary key (trade_id, rater_id),
  check (rater_id <> rated_id)
);

create index if not exists rating_rated_idx on trade_rating (rated_id);

commit;
