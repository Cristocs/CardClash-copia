# Relational Schema – TCG Tournament System

Logical model (DBS1 notation). Every table is on 3NF: each cell holds one value (1NF), there are no partial dependencies on a composite key (2NF) and no transitive dependencies (3NF).

**game** (id, name)
PK: id
Alternate key: name

**format** (id, deck_size, max_copies, max_ace_spec, game_id)
PK: id
FK: game_id references game(id)

**format_legal_mark** (format_id, mark)
PK: format_id, mark
FK: format_id references format(id) (on delete cascade)

**card** (id, name, supertype, regulation_mark, set_code, number, game_id)
PK: id
FK: game_id references game(id)

**card_subtype** (card_id, subtype)
PK: card_id, subtype
FK: card_id references card(id) (on delete cascade)

**app_user** (id, username, email, password_hash, role, created_at)
PK: id
Alternate keys: username, email

**deck** (id, owner_id, name, format_id, created_at)
PK: id
FK: owner_id references app_user(id) (on delete cascade), format_id references format(id)

**deck_entry** (deck_id, card_id, quantity)
PK: deck_id, card_id
FK: deck_id references deck(id) (on delete cascade), card_id references card(id)

**tournament** (id, name, organizer_id, format_id, start_time, max_players, status, winner_id, created_at)
PK: id
FK: organizer_id references app_user(id), format_id references format(id), winner_id references app_user(id)

**tournament_registration** (tournament_id, user_id, deck_id, registered_at, wins, losses, draws, withdrawn)
PK: tournament_id, user_id
FK: tournament_id references tournament(id) (on delete cascade), user_id references app_user(id), deck_id references deck(id)

**tournament_round** (id, tournament_id, round_number, status)
PK: id
Alternate key: tournament_id, round_number
FK: tournament_id references tournament(id) (on delete cascade)

**tournament_match** (id, round_id, table_number, player1_id, player2_id, player1_wins, player2_wins, winner_id, status)
PK: id
Alternate key: round_id, table_number
FK: round_id references tournament_round(id) (on delete cascade), player1_id, player2_id and winner_id reference app_user(id)

**trade_listing** (id, user_id, card_id, quantity, status, created_at)
PK: id
FK: user_id references app_user(id) (on delete cascade), card_id references card(id)

**trade** (id, offerer_id, receiver_id, status, offerer_confirmed, receiver_confirmed, created_at, completed_at)
PK: id
FK: offerer_id references app_user(id), receiver_id references app_user(id)

**trade_item** (id, trade_id, from_user_id, card_id, listing_id, quantity)
PK: id
FK: trade_id references trade(id) (on delete cascade), from_user_id references app_user(id), card_id references card(id), listing_id references trade_listing(id)
