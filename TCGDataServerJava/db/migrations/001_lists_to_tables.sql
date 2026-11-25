-- Run on a database made with the old schema.sql.
-- Moves format.legal_marks and card.subtypes (text[] lists) into their own tables,
-- so every cell holds one value (1NF), and drops the old matchmaking tables.
-- Safe to run more than once: if the lists were already moved, nothing happens.
begin;

create table if not exists format_legal_mark (
  format_id text not null references format (id) on delete cascade,
  mark      text not null check (char_length(mark) = 1),
  primary key (format_id, mark)
);

create table if not exists card_subtype (
  card_id text not null references card (id) on delete cascade,
  subtype text not null,
  primary key (card_id, subtype)
);

-- only copy the lists if the old columns are still there
do $$
begin
  if exists (select 1 from information_schema.columns
             where table_name = 'format' and column_name = 'legal_marks') then
    insert into format_legal_mark (format_id, mark)
    select id, unnest(legal_marks) from format
    on conflict do nothing;
  end if;

  if exists (select 1 from information_schema.columns
             where table_name = 'card' and column_name = 'subtypes') then
    insert into card_subtype (card_id, subtype)
    select id, unnest(subtypes) from card
    on conflict do nothing;
  end if;
end $$;

alter table format drop column if exists legal_marks;
alter table card drop column if exists subtypes;

drop table if exists match_request, availability;

commit;
