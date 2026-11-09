-- TCG Tournament System: test data (Supabase / PostgreSQL)
--
-- Run AFTER schema.sql. Safe to run more than once: rows that already exist are skipped.
-- Uses only cards that already exist in the card table (the ones in Demo-Decks):
--   me5-48, me5-101 (Pikachu), sv5-153, sv8pt5-116 (ACE SPEC), sve-7 (Basic Energy)
--
-- All test users have the password: password123
-- Fixed ids are used so tests can refer to them (user 1 = organizer, users 2-6 = players).

begin;

-- ---------------------------------------------------------------------
-- Users
-- ---------------------------------------------------------------------

insert into app_user (id, username, email, password_hash) overriding system value values
  (1, 'organizer', 'organizer@test.dk', '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K'),
  (2, 'ash',       'ash@test.dk',       '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K'),
  (3, 'misty',     'misty@test.dk',     '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K'),
  (4, 'brock',     'brock@test.dk',     '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K'),
  (5, 'dawn',      'dawn@test.dk',      '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K'),
  (6, 'gary',      'gary@test.dk',      '$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K')
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Collections (the cards each user owns)
-- ---------------------------------------------------------------------

insert into collection_entry (user_id, card_id, quantity) values
  (2, 'me5-48', 4), (2, 'sv5-153', 1), (2, 'sve-7', 60),
  (3, 'me5-48', 4), (3, 'me5-101', 1), (3, 'sv5-153', 1), (3, 'sve-7', 50),
  (4, 'me5-48', 4), (4, 'sv5-153', 3), (4, 'sve-7', 60),
  (5, 'me5-48', 4), (5, 'sv8pt5-116', 1), (5, 'sv5-153', 1), (5, 'sve-7', 60),
  (6, 'me5-101', 2), (6, 'sve-7', 20)
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Decks: one valid Standard deck (same as Demo-Decks/01-valid.json) for users 2-5,
-- and one invalid deck for user 6 (too many Pikachu, like 02-too-many-copies.json)
-- ---------------------------------------------------------------------

insert into deck (id, owner_id, name, format_id) overriding system value values
  (1, 2, 'Ash Pikachu',   'standard'),
  (2, 3, 'Misty Pikachu', 'standard'),
  (3, 4, 'Brock Pikachu', 'standard'),
  (4, 5, 'Dawn Pikachu',  'standard'),
  (5, 6, 'Gary Too Many', 'standard')
on conflict do nothing;

insert into deck_entry (deck_id, card_id, quantity) values
  (1, 'me5-48', 4), (1, 'sv5-153', 1), (1, 'sve-7', 55),
  (2, 'me5-48', 4), (2, 'sv5-153', 1), (2, 'sve-7', 55),
  (3, 'me5-48', 4), (3, 'sv5-153', 1), (3, 'sve-7', 55),
  (4, 'me5-48', 4), (4, 'sv5-153', 1), (4, 'sve-7', 55),
  (5, 'me5-48', 3), (5, 'me5-101', 2), (5, 'sv5-153', 1), (5, 'sve-7', 54)
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Tournaments
--   1: open for registration, 3 players registered, no bracket yet
--   2: finished 4-player tournament with its full bracket (2 semifinals + final)
-- ---------------------------------------------------------------------

insert into tournament (id, name, organizer_id, format_id, start_time, max_players, status, winner_id)
overriding system value values
  (1, 'Copenhagen Weekly',  1, 'standard', '2026-11-20 18:00:00+00', 8, 'REGISTRATION', null),
  (2, 'Horsens Mini Cup',   1, 'standard', '2026-11-01 16:00:00+00', 4, 'FINISHED',     2)
on conflict do nothing;

insert into tournament_registration (tournament_id, user_id, deck_id, seed, eliminated_in_round) values
  -- tournament 1: registered, not seeded yet
  (1, 2, 1, null, null),
  (1, 3, 2, null, null),
  (1, 4, 3, null, null),
  -- tournament 2: seeded; ash (2) won, misty (3) lost the final, brock (4) and dawn (5) lost the semifinals
  (2, 2, 1, 1, null),
  (2, 3, 2, 2, 2),
  (2, 4, 3, 3, 1),
  (2, 5, 4, 4, 1)
on conflict do nothing;

insert into tournament_round (id, tournament_id, round_number, name, status) overriding system value values
  (1, 2, 1, 'Semifinal', 'FINISHED'),
  (2, 2, 2, 'Final',     'FINISHED')
on conflict do nothing;

-- The final is inserted first because the semifinals point to it (next_match_id).
insert into tournament_match (id, round_id, bracket_position, player1_id, player2_id,
                              player1_wins, player2_wins, winner_id, next_match_id, status)
overriding system value values
  (3, 2, 1, 2, 3, 2, 1, 2, null, 'FINISHED'),  -- final:      ash 2-1 misty
  (1, 1, 1, 2, 5, 2, 0, 2, 3,    'FINISHED'),  -- semifinal:  seed 1 ash 2-0 seed 4 dawn
  (2, 1, 2, 3, 4, 2, 1, 3, 3,    'FINISHED')   -- semifinal:  seed 2 misty 2-1 seed 3 brock
on conflict do nothing;

-- ---------------------------------------------------------------------
-- Trading
-- ---------------------------------------------------------------------

insert into trade_listing (id, user_id, card_id, quantity, value, type, status) overriding system value values
  (1, 2, 'me5-48',     1, 12.50, 'HAVE', 'OPEN'),
  (2, 3, 'me5-48',     1, 12.00, 'WANT', 'OPEN'),
  (3, 4, 'sv5-153',    1,  3.00, 'HAVE', 'CLOSED'),   -- traded in trade 1
  (4, 5, 'sv8pt5-116', 1,  8.00, 'HAVE', 'OPEN'),
  (5, 6, 'me5-48',     2, 11.00, 'WANT', 'OPEN')
on conflict do nothing;

insert into trade (id, offerer_id, receiver_id, status, created_at, completed_at) overriding system value values
  (1, 3, 4, 'COMPLETED', '2026-11-02 12:00:00+00', '2026-11-03 15:30:00+00'),
  (2, 5, 2, 'PROPOSED',  '2026-11-08 10:00:00+00', null),
  (3, 6, 3, 'CANCELLED', '2026-11-05 09:00:00+00', null)
on conflict do nothing;

insert into trade_item (id, trade_id, from_user_id, card_id, listing_id, quantity) overriding system value values
  -- trade 1 (completed): brock gives his ACE SPEC listing, misty gives 10 energy
  (1, 1, 4, 'sv5-153', 3,    1),
  (2, 1, 3, 'sve-7',   null, 10),
  -- trade 2 (proposed): dawn offers 4 energy for ash's listed Pikachu
  (3, 2, 5, 'sve-7',   null, 4),
  (4, 2, 2, 'me5-48',  1,    1),
  -- trade 3 (cancelled)
  (5, 3, 6, 'me5-101', null, 1),
  (6, 3, 3, 'sve-7',   null, 5)
on conflict do nothing;

-- Both sides rated the completed trade
insert into trade_rating (trade_id, rater_id, rated_id, score, comment) values
  (1, 3, 4, 5, 'Fast and friendly trade'),
  (1, 4, 3, 4, null)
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
select setval(pg_get_serial_sequence('trade_listing', 'id'),    (select max(id) from trade_listing));
select setval(pg_get_serial_sequence('trade', 'id'),            (select max(id) from trade));
select setval(pg_get_serial_sequence('trade_item', 'id'),       (select max(id) from trade_item));

commit;
