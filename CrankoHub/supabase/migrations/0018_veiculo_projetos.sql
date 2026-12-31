-- CrankoHub: projetos de motor do veículo (aba Motor do Carro: bloco, cabeçote, comando, turbo, injeção, câmbio...).
-- Rodar no SQL Editor do Supabase, depois do 0017_precos.sql.
-- Enquanto não rodar, o app sincroniza todo o resto (os projetos ficam só no aparelho) e avisa no card da Conta.
--
-- Sem "default": o vazio (null) é como o app sabe que este servidor ainda não tem os projetos do aparelho.

alter table public.veiculos
  add column if not exists projetos jsonb;   -- lista de ProjetoMotor (Models/Carro/ProjetoMotor.cs)
