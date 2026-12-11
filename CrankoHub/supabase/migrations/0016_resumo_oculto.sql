-- CrankoHub: esconder o resumo do topo das seções (engrenagem das Tarefas e do Entretenimento).
-- Rodar no SQL Editor do Supabase, depois do 0015_abastecimento_meio_oitavo.sql.
-- Enquanto não rodar, o app sincroniza todo o resto (a opção fica só no aparelho) e avisa no card da Conta.
--
-- "resumo_oculto" são os ids das seções com o resumo escondido (números, gráficos e cards antes do principal).

alter table public.perfis
  add column if not exists resumo_oculto text[];   -- ["tarefas", "entretenimento"]
