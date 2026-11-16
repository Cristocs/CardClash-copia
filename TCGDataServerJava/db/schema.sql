-- =====================================================================
-- TCG Tournament System: database schema (Supabase / PostgreSQL)
-- Pokémon only · Swiss tournaments · casual matchmaking · card-for-card trading
--
-- Builds the whole database on an empty Supabase project. Safe to run again:
-- existing tables are kept. To change an existing database, write a migration;
-- this file is the reference for what the tables look like.
--
-- The Java data server uses spring.jpa.hibernate.ddl-auto=validate,
-- so this script (not Hibernate) defines the tables.
-- =====================================================================

begin;

-- ---------------------------------------------------------------------
-- Cards and formats
-- ---------------------------------------------------------------------

-- Only Pokémon is supported; game_id is kept so a second game could be added later.
create table if not exists game (
  id   text primary key,                  -- 'pokemon'
  name text not null unique               -- 'Pokémon TCG'
);

insert into game (id, name) values ('pokemon', 'Pokémon TCG')
on conflict (id) do nothing;

-- Managed by admins (UC3)
create table if not exists format (
  id           text primary key,          -- 'standard'
  deck_size    int    not null default 60,
  max_copies   int    not null default 4,
  max_ace_spec int    not null default 1,
  legal_marks  text[] not null default '{}',  -- e.g. {H,I,J}
  game_id      text   not null default 'pokemon' references game (id)
);

create table if not exists card (
  id              text primary key,       -- 'me5-48'
  name            text   not null,
  supertype       text   not null check (supertype in ('Pokémon', 'Trainer', 'Energy')),
  subtypes        text[] not null default '{}',
  regulation_mark char(1),                -- null for Basic Energy
  set_code        text   not null,
  number          text   not null,
  game_id         text   not null default 'pokemon' references game (id)
);

create index if not exists card_name_idx on card (name);  -- copy limit groups by name

-- ---------------------------------------------------------------------
-- Users (UC1, UC2)
-- ---------------------------------------------------------------------

-- "user" is a reserved word in PostgreSQL, hence app_user.
create table if not exists app_user (
  id            bigint generated always as identity primary key,
  username      text not null unique check (char_length(username) between 3 and 30),
  email         text not null unique,
  password_hash text not null,            -- BCrypt hash from T2, never a plain password
  role          text not null default 'USER' check (role in ('USER', 'ADMIN')),
  created_at    timestamptz not null default now()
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
-- Tournaments (Swiss: random round 1, then same-record pairings,
-- no rematches, nobody knocked out). Pairings and standings are worked
-- out in T2; these tables only store them.
-- ---------------------------------------------------------------------

create table if not exists tournament (
  id           bigint generated always as identity primary key,
  name         text   not null check (char_length(name) > 0),
  organizer_id bigint not null references app_user (id),
  format_id    text   not null references format (id),
  start_time   timestamptz not null,
  max_players  int    not null default 64 check (max_players >= 2),
  status       text   not null default 'REGISTRATION'
               check (status in ('REGISTRATION', 'RUNNING', 'FINISHED')),
  winner_id    bigint references app_user (id),  -- top of the final standings
  created_at   timestamptz not null default now()
);

create index if not exists tournament_status_idx on tournament (status);

-- A player, the deck they entered (validated by T2 first) and their record.
-- Points are not stored: T2 computes them (win 3, draw 1, loss 0).
create table if not exists tournament_registration (
  tournament_id bigint  not null references tournament (id) on delete cascade,
  user_id       bigint  not null references app_user (id),
  deck_id       bigint  not null references deck (id),
  registered_at timestamptz not null default now(),
  wins          int     not null default 0,  -- a bye counts as a win
  losses        int     not null default 0,
  draws         int     not null default 0,
  withdrawn     boolean not null default false,  -- UC7: not paired again
  primary key (tournament_id, user_id),
  constraint tournament_registration_record_check check (wins >= 0 and losses >= 0 and draws >= 0)
);

create index if not exists registration_user_idx on tournament_registration (user_id);

-- Named tournament_round / tournament_match because ROUND and MATCH are SQL words.
create table if not exists tournament_round (
  id            bigint generated always as identity primary key,
  tournament_id bigint not null references tournament (id) on delete cascade,
  round_number  int    not null check (round_number > 0),  -- shown as "Round 1"
  status        text   not null default 'PENDING'
                check (status in ('PENDING', 'RUNNING', 'FINISHED')),
  unique (tournament_id, round_number)
);

-- Best of 3. winner_id null on a FINISHED match = a draw.
-- No player 2 = a bye (any round): saved with status BYE and player 1 as the winner.
create table if not exists tournament_match (
  id           bigint generated always as identity primary key,
  round_id     bigint not null references tournament_round (id) on delete cascade,
  table_number int    not null,
  player1_id   bigint not null references app_user (id),
  player2_id   bigint references app_user (id),
  player1_wins int    not null default 0 check (player1_wins between 0 and 2),
  player2_wins int    not null default 0 check (player2_wins between 0 and 2),
  winner_id    bigint references app_user (id),
  status       text   not null default 'PENDING'
               check (status in ('PENDING', 'BYE', 'FINISHED')),
  constraint tournament_match_table_number_check check (table_number > 0),
  constraint tournament_match_round_id_table_number_key unique (round_id, table_number),
  constraint tournament_match_check check (player1_id is null or player2_id is null or player1_id <> player2_id),
  constraint tournament_match_check1 check (winner_id is null or winner_id = player1_id or winner_id = player2_id),
  constraint tournament_match_bye_check check ((status = 'BYE') = (player2_id is null))
);

-- ---------------------------------------------------------------------
-- Casual matchmaking (UC11, UC12)
-- ---------------------------------------------------------------------

-- When a user is free to play, and in which format.
create table if not exists availability (
  id         bigint generated always as identity primary key,
  user_id    bigint not null references app_user (id) on delete cascade,
  format_id  text   not null references format (id),
  start_time timestamptz not null,
  end_time   timestamptz not null,
  check (end_time > start_time)
);

create index if not exists availability_user_idx   on availability (user_id);
create index if not exists availability_format_idx on availability (format_id, start_time);

-- A request to play a casual game. When and where to meet is up to the players.
create table if not exists match_request (
  id            bigint generated always as identity primary key,
  requester_id  bigint not null references app_user (id) on delete cascade,
  opponent_id   bigint not null references app_user (id) on delete cascade,
  format_id     text   not null references format (id),
  proposed_time timestamptz not null,
  status        text   not null default 'PENDING'
                check (status in ('PENDING', 'ACCEPTED', 'DECLINED', 'CANCELLED')),
  created_at    timestamptz not null default now(),
  check (requester_id <> opponent_id)
);

create index if not exists match_request_requester_idx on match_request (requester_id);
create index if not exists match_request_opponent_idx  on match_request (opponent_id);

-- ---------------------------------------------------------------------
-- Trading: card for card, no money. Both users confirm after swapping.
-- ---------------------------------------------------------------------

create table if not exists trade_listing (
  id         bigint generated always as identity primary key,
  user_id    bigint not null references app_user (id) on delete cascade,
  card_id    text   not null references card (id),
  quantity   int    not null check (quantity > 0),
  status     text   not null default 'OPEN' check (status in ('OPEN', 'CLOSED')),
  created_at timestamptz not null default now()
);

create index if not exists listing_card_status_idx on trade_listing (card_id, status);
create index if not exists listing_user_idx        on trade_listing (user_id);

create table if not exists trade (
  id                 bigint generated always as identity primary key,
  offerer_id         bigint not null references app_user (id),
  receiver_id        bigint not null references app_user (id),  -- the listing's owner
  status             text   not null default 'PROPOSED'
                     check (status in ('PROPOSED', 'ACCEPTED', 'DECLINED', 'CANCELLED', 'COMPLETED')),
  offerer_confirmed  boolean not null default false,
  receiver_confirmed boolean not null default false,
  created_at         timestamptz not null default now(),
  completed_at       timestamptz,          -- set when both have confirmed
    check ((status = 'COMPLETED') = (completed_at is not null)),
    constraint trade_completed_needs_both
    check ((status = 'COMPLETED') = (offerer_confirmed and receiver_confirmed))
);

create index if not exists trade_offerer_idx  on trade (offerer_id);
create index if not exists trade_receiver_idx on trade (receiver_id);

-- The two cards that change hands: the listing's card and the offered card.
create table if not exists trade_item (
  id           bigint generated always as identity primary key,
  trade_id     bigint not null references trade (id) on delete cascade,
  from_user_id bigint not null references app_user (id),
  card_id      text   not null references card (id),
  listing_id   bigint references trade_listing (id),  -- set on the listing's card
  quantity     int    not null check (quantity > 0)
);

create index if not exists trade_item_trade_idx on trade_item (trade_id);

commit;
