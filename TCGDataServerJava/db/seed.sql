-- TCG Tournament System: test data (Supabase / PostgreSQL)
--
-- Run AFTER schema.sql. Safe to run more than once: rows that already exist are skipped.
-- Pokémon only · Swiss tournaments · casual matchmaking · card-for-card trading.
-- Uses only cards that already exist in the card table (the ones in Demo-Decks):
--   me5-48, me5-101 (Pikachu), sv5-153, sv8pt5-116 (ACE SPEC), sve-7 (Basic Energy)
--
-- All test users have the password: password123
-- Fixed ids so tests can refer to them: user 1 = admin/organizer, users 2-7 = players.

begin;

-- ---------------------------------------------------------------------
-- Users (UC1, UC2)
-- ---------------------------------------------------------------------

insert into app_user (id, username, email, password_hash, role) overriding system value values
  (1, 'organizer', 'organizer@test.dk', '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K', 'ADMIN'),
  (2, 'ash',       'ash@test.dk',       '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K', 'USER'),
  (3, 'misty',     'misty@test.dk',     '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K', 'USER'),
  (4, 'brock',     'brock@test.dk',     '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K', 'USER'),
  (5, 'dawn',      'dawn@test.dk',      '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K', 'USER'),
  (6, 'gary',      'gary@test.dk',      '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K', 'USER'),
  (7, 'serena',    'serena@test.dk',    '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K', 'USER')
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Decks: valid Standard decks (same as Demo-Decks/01-valid.json) for users 2-7,
-- and one invalid deck for user 6 (too many Pikachu, like 02-too-many-copies.json)
-- ---------------------------------------------------------------------

insert into deck (id, owner_id, name, format_id) overriding system value values
  (1, 2, 'Ash Pikachu',    'standard'),
  (2, 3, 'Misty Pikachu',  'standard'),
  (3, 4, 'Brock Pikachu',  'standard'),
  (4, 5, 'Dawn Pikachu',   'standard'),
  (5, 6, 'Gary Too Many',  'standard'),
  (6, 6, 'Gary Pikachu',   'standard'),
  (7, 7, 'Serena Pikachu', 'standard')
on conflict do nothing;

insert into deck_entry (deck_id, card_id, quantity) values
  (1, 'me5-48', 4), (1, 'sv5-153', 1), (1, 'sve-7', 55),
  (2, 'me5-48', 4), (2, 'sv5-153', 1), (2, 'sve-7', 55),
  (3, 'me5-48', 4), (3, 'sv5-153', 1), (3, 'sve-7', 55),
  (4, 'me5-48', 4), (4, 'sv5-153', 1), (4, 'sve-7', 55),
  (5, 'me5-48', 3), (5, 'me5-101', 2), (5, 'sv5-153', 1), (5, 'sve-7', 54),
  (6, 'me5-48', 4), (6, 'sv5-153', 1), (6, 'sve-7', 55),
  (7, 'me5-48', 4), (7, 'sv5-153', 1), (7, 'sve-7', 55)
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Tournaments (Swiss)
--   1: open for registration, 3 players registered, no rounds yet
--   2: finished Swiss tournament, 6 players, 3 rounds. Serena withdrew after round 1,
--      so rounds 2 and 3 have 5 players and one bye each. Round 2 has a draw.
--
--   Final standings (win 3, draw 1, loss 0):
--     ash    2-0-1  7 pts  (winner: same points as misty, better opponents)
--     misty  2-0-1  7 pts
--     gary   2-1-0  6 pts  (one win is a bye)
--     brock  1-2-0  3 pts
--     dawn   1-2-0  3 pts  (her win is a bye)
--     serena 0-1-0  0 pts  withdrawn
-- ---------------------------------------------------------------------

insert into tournament (id, name, organizer_id, format_id, start_time, max_players, status, winner_id)
overriding system value values
  (1, 'Copenhagen Weekly', 1, 'standard', '2026-11-27 18:00:00+00', 8, 'REGISTRATION', null),
  (2, 'Horsens Swiss Cup', 1, 'standard', '2026-11-08 16:00:00+00', 8, 'FINISHED',     2)
on conflict do nothing;

insert into tournament_registration (tournament_id, user_id, deck_id, wins, losses, draws, withdrawn) values
  -- tournament 1: registered, nothing played yet
  (1, 2, 1, 0, 0, 0, false),
  (1, 3, 2, 0, 0, 0, false),
  (1, 4, 3, 0, 0, 0, false),
  -- tournament 2: final records (a bye counts as a win)
  (2, 2, 1, 2, 0, 1, false),
  (2, 3, 2, 2, 0, 1, false),
  (2, 4, 3, 1, 2, 0, false),
  (2, 5, 4, 1, 2, 0, false),
  (2, 6, 6, 2, 1, 0, false),
  (2, 7, 7, 0, 1, 0, true)
on conflict do nothing;

insert into tournament_round (id, tournament_id, round_number, status) overriding system value values
  (1, 2, 1, 'FINISHED'),
  (2, 2, 2, 'FINISHED'),
  (3, 2, 3, 'FINISHED')
on conflict do nothing;

-- Best of 3. A draw = FINISHED with no winner. A bye = no player 2, status BYE, player 1 wins.
insert into tournament_match (id, round_id, table_number, player1_id, player2_id,
                              player1_wins, player2_wins, winner_id, status)
overriding system value values
  -- round 1 (6 players, random pairings)
  (1, 1, 1, 2, 7,    2, 0, 2,    'FINISHED'),  -- ash 2-0 serena
  (2, 1, 2, 3, 6,    2, 1, 3,    'FINISHED'),  -- misty 2-1 gary
  (3, 1, 3, 4, 5,    2, 1, 4,    'FINISHED'),  -- brock 2-1 dawn
  -- serena withdraws (UC7): 5 players left, so one bye per round
  -- round 2: ash and misty (1-0) meet; brock floats down to gary; dawn gets the bye
  (4, 2, 1, 2, 3,    1, 1, null, 'FINISHED'),  -- ash 1-1 misty (draw)
  (5, 2, 2, 6, 4,    2, 0, 6,    'FINISHED'),  -- gary 2-0 brock
  (6, 2, 3, 5, null, 0, 0, 5,    'BYE'),       -- dawn: bye
  -- round 3: no rematches; gary is the lowest without a bye, so he gets it
  (7, 3, 1, 2, 4,    2, 0, 2,    'FINISHED'),  -- ash 2-0 brock
  (8, 3, 2, 3, 5,    2, 1, 3,    'FINISHED'),  -- misty 2-1 dawn
  (9, 3, 3, 6, null, 0, 0, 6,    'BYE')        -- gary: bye
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Casual matchmaking (UC11, UC12)
-- ---------------------------------------------------------------------

-- Ash, misty and brock overlap on Friday 20 Nov evening; dawn only on Saturday.
insert into availability (id, user_id, format_id, start_time, end_time) overriding system value values
  (1, 2, 'standard', '2026-11-20 17:00:00+00', '2026-11-20 21:00:00+00'),
  (2, 3, 'standard', '2026-11-20 18:00:00+00', '2026-11-20 22:00:00+00'),
  (3, 4, 'standard', '2026-11-20 19:00:00+00', '2026-11-20 20:30:00+00'),
  (4, 5, 'standard', '2026-11-21 10:00:00+00', '2026-11-21 13:00:00+00'),
  (5, 2, 'standard', '2026-11-21 11:00:00+00', '2026-11-21 14:00:00+00')
on conflict do nothing;

insert into match_request (id, requester_id, opponent_id, format_id, proposed_time, status) overriding system value values
  (1, 2, 3, 'standard', '2026-11-20 18:30:00+00', 'ACCEPTED'),   -- ash and misty are matched
  (2, 4, 2, 'standard', '2026-11-20 19:30:00+00', 'PENDING'),    -- waiting for ash to answer
  (3, 5, 2, 'standard', '2026-11-21 11:30:00+00', 'DECLINED'),   -- ash said no
  (4, 3, 4, 'standard', '2026-11-20 19:00:00+00', 'CANCELLED')   -- misty withdrew her request
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Trading: card for card, no money (UC13-UC15)
-- ---------------------------------------------------------------------

insert into trade_listing (id, user_id, card_id, quantity, status) overriding system value values
  (1, 2, 'me5-48',     1, 'OPEN'),
  (2, 3, 'sv5-153',    1, 'OPEN'),
  (3, 4, 'sv5-153',    1, 'CLOSED'),   -- traded in trade 1
  (4, 5, 'sv8pt5-116', 1, 'OPEN'),
  (5, 6, 'me5-101',    1, 'OPEN')
on conflict do nothing;

insert into trade (id, offerer_id, receiver_id, status, offerer_confirmed, receiver_confirmed,
                   created_at, completed_at) overriding system value values
  (1, 3, 4, 'COMPLETED', true,  true,  '2026-11-02 12:00:00+00', '2026-11-03 15:30:00+00'),  -- both confirmed
  (2, 5, 2, 'PROPOSED',  false, false, '2026-11-12 10:00:00+00', null),                       -- waiting for ash
  (3, 6, 3, 'ACCEPTED',  true,  false, '2026-11-11 09:00:00+00', null),                       -- 7a: only gary confirmed
  (4, 7, 5, 'DECLINED',  false, false, '2026-11-10 14:00:00+00', null)                        -- 5a: dawn declined
on conflict do nothing;

-- Each trade swaps two cards: the listing's card (listing_id set) and the card offered for it.
insert into trade_item (id, trade_id, from_user_id, card_id, listing_id, quantity) overriding system value values
  (1, 1, 4, 'sv5-153',    3,    1),
  (2, 1, 3, 'me5-101',    null, 1),
  (3, 2, 2, 'me5-48',     1,    1),
  (4, 2, 5, 'sv8pt5-116', null, 1),
  (5, 3, 3, 'sv5-153',    2,    1),
  (6, 3, 6, 'me5-101',    null, 1),
  (7, 4, 5, 'sv8pt5-116', 4,    1),
  (8, 4, 7, 'me5-48',     null, 1)
on conflict do nothing;

-- ---------------------------------------------------------------------
-- The ids above were set by hand, so move every id counter past them.
-- Otherwise the next row the app creates would try to reuse id 1 and fail.
-- ---------------------------------------------------------------------

select setval(pg_get_serial_sequence('app_user', 'id'),         (select max(id) from app_user));
select setval(pg_get_serial_sequence('deck', 'id'),             (select max(id) from deck));
select setval(pg_get_serial_sequence('tournament', 'id'),       (select max(id) from tournament));
select setval(pg_get_serial_sequence('tournament_round', 'id'), (select max(id) from tournament_round));
select setval(pg_get_serial_sequence('tournament_match', 'id'), (select max(id) from tournament_match));
select setval(pg_get_serial_sequence('availability', 'id'),     (select max(id) from availability));
select setval(pg_get_serial_sequence('match_request', 'id'),    (select max(id) from match_request));
select setval(pg_get_serial_sequence('trade_listing', 'id'),    (select max(id) from trade_listing));
select setval(pg_get_serial_sequence('trade', 'id'),            (select max(id) from trade));
select setval(pg_get_serial_sequence('trade_item', 'id'),       (select max(id) from trade_item));

commit;
