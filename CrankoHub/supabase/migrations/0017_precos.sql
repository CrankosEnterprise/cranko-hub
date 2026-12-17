-- CrankoHub: Verificador de Preços (página Preços).
-- Rodar no SQL Editor do Supabase, depois do 0016_resumo_oculto.sql.
-- Enquanto não rodar, o app sincroniza todo o resto e avisa no card da Conta que falta esta migration.
--
-- Passo a passo completo (inclui publicar a Edge Function): Informacoes/finalizados.md, item 25.
-- A última linha deste arquivo mostra o segredo que vai no secret PRECOS_SEGREDO da Edge Function verificar-preco.
--
-- Como funciona
--   precos_produtos   os produtos que o usuário acompanha (sincronizados pelo app, como as outras tabelas).
--   precos_estado     uma linha por produto, escrita só pelo servidor: último preço, última verificação, erro e a próxima vez.
--   precos_historico  só as MUDANÇAS de preço: uma linha por preço, de "desde" até "ate" (a última vez em que ele foi visto).
--                     Preço igual ao anterior só atualiza o "ate" da última linha, então o intervalo não pesa no banco.
--   precos_diario     o que tem mais de 90 dias vira uma linha por dia (mínimo, máximo com o horário, e o último preço do dia).
--   Produto excluído no app (excluido_em) leva junto o estado, o histórico e o resumo (trigger precos_produto_mudou).
--
--   O pg_cron roda precos_rodada() a cada 5 minutos: lê as respostas que chegaram pelo pg_net (cada uma vira
--   precos_aplicar) e pede à Edge Function verificar-preco os produtos cuja hora chegou. Uma vez por dia roda
--   precos_compactar() (resumo diário e limpeza do log do pg_cron).

create extension if not exists pg_net with schema extensions;
create extension if not exists pg_cron with schema pg_catalog;

-- ---------------------------------------------------------------------------
-- Tabelas
-- ---------------------------------------------------------------------------
create table public.precos_produtos (
  user_id uuid not null default auth.uid() references auth.users on delete cascade,
  id text not null,
  nome text not null default '',
  url text not null default '',
  intervalo integer not null default 60,  -- minutos entre as verificações (o app oferece de 30 min a 24 h)
  ativo boolean not null default true,    -- pausado: não é verificado, mas o histórico fica
  criado date not null default current_date,
  atualizado_em timestamptz not null default now(),
  excluido_em timestamptz,
  primary key (user_id, id)
);
alter table public.precos_produtos enable row level security;

create table public.precos_estado (
  user_id uuid not null,
  produto_id text not null,
  preco numeric(12,2),                    -- último preço lido
  titulo text,                            -- nome do produto na página da loja
  disponivel boolean,                     -- false = esgotado (quando a loja informa)
  verificado_em timestamptz,              -- última tentativa
  ok_em timestamptz,                      -- última leitura com preço
  erro text,                              -- motivo da última falha (null = deu certo)
  erros_seguidos integer not null default 0,
  proxima_em timestamptz not null default now(),
  requisicao bigint,                      -- id do pg_net em andamento
  requisicao_em timestamptz,
  primary key (user_id, produto_id),
  foreign key (user_id, produto_id) references public.precos_produtos (user_id, id) on delete cascade
);
alter table public.precos_estado enable row level security;

create table public.precos_historico (
  user_id uuid not null,
  produto_id text not null,
  desde timestamptz not null,             -- primeira vez em que este preço foi visto
  ate timestamptz not null,               -- última vez em que ele foi visto
  preco numeric(12,2) not null,
  primary key (user_id, produto_id, desde),
  foreign key (user_id, produto_id) references public.precos_produtos (user_id, id) on delete cascade
);
alter table public.precos_historico enable row level security;

create table public.precos_diario (
  user_id uuid not null,
  produto_id text not null,
  dia date not null,                      -- dia no horário de Brasília
  minimo numeric(12,2) not null,
  minimo_em timestamptz not null,
  maximo numeric(12,2) not null,
  maximo_em timestamptz not null,
  fechamento numeric(12,2) not null,      -- último preço do dia
  primary key (user_id, produto_id, dia),
  foreign key (user_id, produto_id) references public.precos_produtos (user_id, id) on delete cascade
);
alter table public.precos_diario enable row level security;

-- ---------------------------------------------------------------------------
-- Permissões: precos_produtos igual às outras tabelas do app (ver 0001); as outras três o app só lê
-- ---------------------------------------------------------------------------
create trigger definir_atualizado_em before insert or update on public.precos_produtos
  for each row execute function public.definir_atualizado_em();
create index precos_produtos_cursor on public.precos_produtos (user_id, atualizado_em);

create policy "dono le" on public.precos_produtos for select to authenticated
  using ((select auth.uid()) = user_id);
create policy "dono insere" on public.precos_produtos for insert to authenticated
  with check ((select auth.uid()) = user_id);
create policy "dono altera" on public.precos_produtos for update to authenticated
  using ((select auth.uid()) = user_id)
  with check ((select auth.uid()) = user_id);
revoke all on public.precos_produtos from anon, authenticated;
grant select, insert, update on public.precos_produtos to authenticated;

do $$
declare
  t text;
begin
  foreach t in array array['precos_estado', 'precos_historico', 'precos_diario']
  loop
    execute format(
      'create policy "dono le" on public.%I for select to authenticated
         using ((select auth.uid()) = user_id)', t);
    execute format('revoke all on public.%I from anon, authenticated', t);
    execute format('grant select on public.%I to authenticated', t);
  end loop;
end;
$$;

-- ---------------------------------------------------------------------------
-- Registrar uma leitura (vinda do pg_net ou do app)
--   p_res: a resposta da Edge Function, { preco, titulo, disponivel } ou { erro, titulo }.
--   Só grava no histórico quando o preço muda; igual ao anterior, só estica o "ate".
-- ---------------------------------------------------------------------------
create or replace function public.precos_aplicar(p_user uuid, p_produto text, p_res jsonb, p_quando timestamptz default now())
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  v_intervalo integer;
  v_preco numeric(12,2);
  v_ult_desde timestamptz;
  v_ult_preco numeric(12,2);
  v_titulo text := nullif(left(btrim(p_res->>'titulo'), 200), '');
  v_disponivel boolean;
begin
  select greatest(p.intervalo, 15) into v_intervalo
    from public.precos_produtos p
   where p.user_id = p_user and p.id = p_produto and p.excluido_em is null;
  if not found then return; end if;

  insert into public.precos_estado (user_id, produto_id) values (p_user, p_produto)
  on conflict do nothing;

  begin
    v_preco := round((p_res->>'preco')::numeric, 2);
    if v_preco <= 0 or v_preco >= 1e10 then v_preco := null; end if;
  exception when others then
    v_preco := null;
  end;
  begin
    v_disponivel := (p_res->>'disponivel')::boolean;
  exception when others then
    v_disponivel := null;
  end;

  if v_preco is null then
    -- Falhou: guarda o motivo e tenta de novo mais tarde (dobra o intervalo a cada falha seguida, até 24 h)
    update public.precos_estado e set
      verificado_em = p_quando,
      erro = coalesce(nullif(left(btrim(p_res->>'erro'), 300), ''), 'Não achei o preço nesta página.'),
      erros_seguidos = e.erros_seguidos + 1,
      titulo = coalesce(v_titulo, e.titulo),
      proxima_em = p_quando + make_interval(mins => greatest(v_intervalo, least(v_intervalo * (2 ^ least(e.erros_seguidos, 5))::integer, 1440))),
      requisicao = null,
      requisicao_em = null
    where e.user_id = p_user and e.produto_id = p_produto;
    return;
  end if;

  select h.desde, h.preco into v_ult_desde, v_ult_preco
    from public.precos_historico h
   where h.user_id = p_user and h.produto_id = p_produto
   order by h.desde desc
   limit 1;

  if v_ult_preco = v_preco and p_quando >= v_ult_desde then
    update public.precos_historico set ate = greatest(ate, p_quando)
     where user_id = p_user and produto_id = p_produto and desde = v_ult_desde;
  elsif v_ult_desde is null or p_quando > v_ult_desde then
    insert into public.precos_historico (user_id, produto_id, desde, ate, preco)
    values (p_user, p_produto, p_quando, p_quando, v_preco)
    on conflict (user_id, produto_id, desde) do update set preco = excluded.preco, ate = excluded.ate;
  end if;
  -- (p_quando anterior à última mudança: resposta atrasada, já superada por uma leitura mais nova; não mexe no histórico)

  update public.precos_estado e set
    preco = v_preco,
    titulo = coalesce(v_titulo, e.titulo),
    disponivel = v_disponivel,
    verificado_em = p_quando,
    ok_em = p_quando,
    erro = null,
    erros_seguidos = 0,
    proxima_em = p_quando + make_interval(mins => v_intervalo),
    requisicao = null,
    requisicao_em = null
  where e.user_id = p_user and e.produto_id = p_produto;
end;
$$;

-- O app grava o resultado do "Verificar agora" (ele chama a Edge Function com o token do usuário)
create or replace function public.precos_registrar(p_produto text, p_resultado jsonb)
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  if auth.uid() is null then
    raise exception 'Sem sessão.';
  end if;
  perform public.precos_aplicar(auth.uid(), p_produto, p_resultado, now());
end;
$$;

-- ---------------------------------------------------------------------------
-- Rodada do pg_cron (a cada 5 minutos)
-- ---------------------------------------------------------------------------
create or replace function public.precos_rodada()
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  v_funcao constant text := 'https://rvvxnqucwjidbzyvcgmb.supabase.co/functions/v1/verificar-preco';
  v_segredo text;
  r record;
  v_status integer;
  v_conteudo text;
  v_estourou boolean;
  v_erro_rede text;
  v_quando timestamptz;
  v_res jsonb;
begin
  -- 1. Respostas que chegaram (o pg_net guarda cada uma por 6 horas)
  for r in
    select e.user_id, e.produto_id, e.requisicao, e.requisicao_em
      from public.precos_estado e
     where e.requisicao is not null
  loop
    select resp.status_code, resp.content, coalesce(resp.timed_out, false), resp.error_msg, resp.created
      into v_status, v_conteudo, v_estourou, v_erro_rede, v_quando
      from net._http_response resp
     where resp.id = r.requisicao;
    if not found then
      if r.requisicao_em < now() - interval '15 minutes' then
        perform public.precos_aplicar(r.user_id, r.produto_id, jsonb_build_object('erro', 'A verificação não respondeu.'), r.requisicao_em);
      end if;
      continue;
    end if;

    v_res := null;
    begin
      v_res := v_conteudo::jsonb;
    exception when others then
      v_res := null;
    end;

    if v_estourou or v_status is null then
      v_res := jsonb_build_object('erro', coalesce('A verificação falhou: ' || v_erro_rede, 'A verificação demorou demais.'));
    elsif v_status = 401 then
      v_res := jsonb_build_object('erro', 'A função verificar-preco recusou o segredo (confira o PRECOS_SEGREDO).');
    elsif v_status = 404 and (v_res is null or not v_res ? 'erro') then
      v_res := jsonb_build_object('erro', 'A Edge Function verificar-preco não foi publicada.');
    elsif v_res is null or jsonb_typeof(v_res) <> 'object' then
      v_res := jsonb_build_object('erro', format('A função verificar-preco respondeu com erro (HTTP %s).', v_status));
    end if;
    perform public.precos_aplicar(r.user_id, r.produto_id, v_res, coalesce(v_quando, now()));
  end loop;

  -- 2. Pede os produtos cuja hora chegou (até 50 por rodada; o resto vai na próxima)
  select s.decrypted_secret into v_segredo from vault.decrypted_secrets s where s.name = 'precos_segredo';
  if v_segredo is null then
    return;
  end if;

  insert into public.precos_estado (user_id, produto_id)
  select p.user_id, p.id
    from public.precos_produtos p
   where p.excluido_em is null and p.ativo and p.url ~* '^https?://'
  on conflict do nothing;

  for r in
    select e.user_id, e.produto_id, p.url
      from public.precos_estado e
      join public.precos_produtos p on p.user_id = e.user_id and p.id = e.produto_id
     where p.excluido_em is null and p.ativo and p.url ~* '^https?://'
       and e.requisicao is null and e.proxima_em <= now()
     order by e.proxima_em
     limit 50
  loop
    update public.precos_estado set
      requisicao = net.http_post(
        url := v_funcao,
        body := jsonb_build_object('url', r.url),
        headers := jsonb_build_object('Content-Type', 'application/json', 'x-crankohub-segredo', v_segredo),
        timeout_milliseconds := 30000),
      requisicao_em = now()
    where user_id = r.user_id and produto_id = r.produto_id;
  end loop;
end;
$$;

-- ---------------------------------------------------------------------------
-- Resumo diário (uma vez por dia)
--   Mudanças com mais de p_dias dias viram uma linha por dia em precos_diario e saem do histórico.
--   A última mudança de cada produto nunca sai: ela é o preço atual (pode estar parado há mais de 90 dias).
--   Também limpa o log do pg_cron (cron.job_run_details), que senão cresceria uma linha a cada 5 minutos.
-- ---------------------------------------------------------------------------
create or replace function public.precos_compactar(p_dias integer default 90)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  -- Começo do dia (horário de Brasília) de p_dias dias atrás: os dias entram inteiros no resumo
  v_corte timestamptz := (date_trunc('day', now() at time zone 'America/Sao_Paulo') - make_interval(days => p_dias)) at time zone 'America/Sao_Paulo';
begin
  with velhas as (
    delete from public.precos_historico h
     where h.desde < v_corte
       and h.desde < (select max(u.desde) from public.precos_historico u
                       where u.user_id = h.user_id and u.produto_id = h.produto_id)
    returning h.user_id, h.produto_id, h.desde, h.preco
  ),
  por_dia as (
    select v.user_id, v.produto_id, (v.desde at time zone 'America/Sao_Paulo')::date as dia,
           min(v.preco) as minimo,
           (array_agg(v.desde order by v.preco asc, v.desde asc))[1] as minimo_em,
           max(v.preco) as maximo,
           (array_agg(v.desde order by v.preco desc, v.desde asc))[1] as maximo_em,
           (array_agg(v.preco order by v.desde desc))[1] as fechamento
      from velhas v
     group by 1, 2, 3
  )
  insert into public.precos_diario as d (user_id, produto_id, dia, minimo, minimo_em, maximo, maximo_em, fechamento)
  select user_id, produto_id, dia, minimo, minimo_em, maximo, maximo_em, fechamento from por_dia
  on conflict (user_id, produto_id, dia) do update set
    -- O mesmo dia de novo: a última mudança (que ficou de fora antes) entrou agora, e é a mais recente do dia
    minimo_em = case when excluded.minimo < d.minimo then excluded.minimo_em else d.minimo_em end,
    minimo = least(d.minimo, excluded.minimo),
    maximo_em = case when excluded.maximo > d.maximo then excluded.maximo_em else d.maximo_em end,
    maximo = greatest(d.maximo, excluded.maximo),
    fechamento = excluded.fechamento;

  delete from cron.job_run_details where end_time < now() - interval '7 days';
end;
$$;

-- ---------------------------------------------------------------------------
-- Produto excluído no app: apaga o estado, o histórico e o resumo. Link trocado: verifica de novo já.
-- ---------------------------------------------------------------------------
create or replace function public.precos_produto_mudou()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if new.excluido_em is not null and old.excluido_em is null then
    delete from public.precos_estado where user_id = new.user_id and produto_id = new.id;
    delete from public.precos_historico where user_id = new.user_id and produto_id = new.id;
    delete from public.precos_diario where user_id = new.user_id and produto_id = new.id;
  elsif new.url is distinct from old.url or (new.ativo and not old.ativo) then
    update public.precos_estado set proxima_em = now(), erros_seguidos = 0
     where user_id = new.user_id and produto_id = new.id;
  end if;
  return new;
end;
$$;

create trigger precos_produto_mudou after update on public.precos_produtos
  for each row execute function public.precos_produto_mudou();

-- Funções internas: só o pg_cron (postgres) e as outras funções chamam. O app só chama precos_registrar.
revoke execute on function public.precos_aplicar(uuid, text, jsonb, timestamptz) from public, anon, authenticated;
revoke execute on function public.precos_rodada() from public, anon, authenticated;
revoke execute on function public.precos_compactar(integer) from public, anon, authenticated;
revoke execute on function public.precos_produto_mudou() from public, anon, authenticated;
revoke execute on function public.precos_registrar(text, jsonb) from public, anon;
grant execute on function public.precos_registrar(text, jsonb) to authenticated;

-- ---------------------------------------------------------------------------
-- Agendamento (cron.schedule com o mesmo nome substitui o anterior)
-- ---------------------------------------------------------------------------
select cron.schedule('crankohub-precos', '*/5 * * * *', 'select public.precos_rodada()');
select cron.schedule('crankohub-precos-resumo', '20 6 * * *', 'select public.precos_compactar()'); -- 03:20 em Brasília

-- ---------------------------------------------------------------------------
-- Segredo entre o pg_cron e a Edge Function (gerado aqui, guardado no Vault)
-- ---------------------------------------------------------------------------
select vault.create_secret(
  replace(gen_random_uuid()::text || gen_random_uuid()::text, '-', ''),
  'precos_segredo',
  'CrankoHub: segredo do Verificador de Preços (vai também no secret PRECOS_SEGREDO da Edge Function verificar-preco)')
where not exists (select 1 from vault.secrets where name = 'precos_segredo');

-- Copie o valor abaixo para Edge Functions → Secrets → PRECOS_SEGREDO
select decrypted_secret as "PRECOS_SEGREDO" from vault.decrypted_secrets where name = 'precos_segredo';
