// CrankoHub: Verificador de Preços. Edge Function "verificar-preco" (ver supabase/migrations/0017_precos.sql).
//
// Recebe { "url": "https://..." }, abre a página da loja e devolve o preço que achou:
//   { "preco": 189.99, "titulo": "Mouse ...", "disponivel": true, "fonte": "json-ld" }
//   { "erro": "A loja bloqueou a verificação (HTTP 403)." }
// Não grava nada: quem grava é o banco (precos_rodada, chamada pelo pg_cron, lê a resposta pelo pg_net)
// ou o app (precos_registrar, depois do "Testar link").
//
// Quem pode chamar (a função fica com "Verify JWT" desligado):
//   - o pg_cron, com o header x-crankohub-segredo igual ao secret PRECOS_SEGREDO;
//   - o app, com o token do usuário logado (Authorization: Bearer ...), conferido no Auth.
//
// Onde procura o preço, nesta ordem:
//   1. JSON-LD (schema.org Product → offers.price / lowPrice): Kabum, VTEX, Shopify, WooCommerce e a maioria das lojas;
//   2. meta tags (product:price:amount, og:price:amount, itemprop="price");
//   3. Amazon ("priceAmount" e .a-offscreen).

export interface Resultado {
  preco?: number;
  titulo?: string;
  disponivel?: boolean;
  fonte?: string;
  erro?: string;
}

const UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36";
const TEMPO_LIMITE_MS = 12_000; // o app espera até 15 s pela função

// ---------------------------------------------------------------------------
// Leitura do preço no HTML (exportada para os testes)
// ---------------------------------------------------------------------------

/** "1.299,90" (pt-BR), "1,299.90" (en) ou "1299.9" → 1299.9. */
export function numero(texto: unknown, decimalComPonto = false): number | undefined {
  if (typeof texto === "number") return Number.isFinite(texto) && texto > 0 ? arredondar(texto) : undefined;
  if (typeof texto !== "string") return undefined;
  let s = texto.replace(/&nbsp;| /g, " ").replace(/[^\d.,]/g, "");
  if (!/\d/.test(s)) return undefined;
  const ponto = s.lastIndexOf("."), virgula = s.lastIndexOf(",");
  if (ponto >= 0 && virgula >= 0) {
    // Os dois: o que vem por último é o decimal
    s = virgula > ponto ? s.replace(/\./g, "").replace(",", ".") : s.replace(/,/g, "");
  } else if (virgula >= 0) {
    s = s.replace(/\./g, "").replace(",", ".");
  } else if (ponto >= 0 && !decimalComPonto && /^\d{1,3}(\.\d{3})+$/.test(s)) {
    s = s.replace(/\./g, ""); // "1.299" em texto pt-BR é mil duzentos e noventa e nove
  }
  const n = Number(s);
  return Number.isFinite(n) && n > 0 ? arredondar(n) : undefined;
}

const arredondar = (n: number) => Math.round(n * 100) / 100;

function decodificarEntidades(s: string): string {
  return s
    .replace(/&quot;/g, '"').replace(/&#0?39;|&apos;/g, "'").replace(/&lt;/g, "<").replace(/&gt;/g, ">")
    .replace(/&#(\d+);/g, (_, n) => String.fromCodePoint(Number(n)))
    .replace(/&#x([0-9a-f]+);/gi, (_, n) => String.fromCodePoint(parseInt(n, 16)))
    .replace(/&nbsp;/g, " ").replace(/&amp;/g, "&");
}

function limparTitulo(s: string | undefined): string | undefined {
  if (!s) return undefined;
  const t = decodificarEntidades(s).replace(/\s+/g, " ").trim();
  return t.length > 0 ? t.slice(0, 200) : undefined;
}

function temTipo(o: Record<string, unknown>, tipo: string): boolean {
  const t = o["@type"];
  return Array.isArray(t) ? t.some((x) => String(x).toLowerCase() === tipo) : String(t ?? "").toLowerCase() === tipo;
}

/** Todos os objetos dentro de um JSON (para achar o Product em @graph, listas etc.). */
function objetos(no: unknown, saida: Record<string, unknown>[] = []): Record<string, unknown>[] {
  if (Array.isArray(no)) no.forEach((x) => objetos(x, saida));
  else if (no && typeof no === "object") {
    saida.push(no as Record<string, unknown>);
    Object.values(no).forEach((x) => objetos(x, saida));
  }
  return saida;
}

function precoDaOferta(ofertas: unknown): { preco?: number; disponivel?: boolean } {
  for (const o of objetos(ofertas)) {
    const preco = numero(o.price, true) ?? numero(o.lowPrice, true) ??
      numero((o.priceSpecification as Record<string, unknown> | undefined)?.price, true);
    if (preco !== undefined) {
      const disp = typeof o.availability === "string" ? !/OutOfStock|SoldOut|Discontinued/i.test(o.availability) : undefined;
      return { preco, disponivel: disp };
    }
  }
  return {};
}

function jsonLd(html: string): Resultado | undefined {
  const blocos = [...html.matchAll(/<script[^>]*type\s*=\s*["']?application\/ld\+json["']?[^>]*>([\s\S]*?)<\/script>/gi)];
  let titulo: string | undefined;
  for (const [, conteudo] of blocos) {
    let json: unknown;
    const texto = conteudo.trim().replace(/^<!\[CDATA\[|\]\]>$/g, "").replace(/^\/\*[\s\S]*?\*\//, "");
    try { json = JSON.parse(texto); } catch {
      try { json = JSON.parse(texto.replace(/[\u0000-\u001f]+/g, " ")); } catch { continue; }
    }
    const todos = objetos(json);
    // Primeiro o Product (com offers); depois qualquer objeto com offers
    const produtos = todos.filter((o) => temTipo(o, "product") || temTipo(o, "productgroup"));
    for (const p of [...produtos, ...todos.filter((o) => "offers" in o && !produtos.includes(o))]) {
      titulo ??= typeof p.name === "string" ? p.name : undefined;
      const { preco, disponivel } = precoDaOferta(p.offers ?? p.hasVariant);
      if (preco !== undefined) return { preco, disponivel, titulo: limparTitulo(typeof p.name === "string" ? p.name : titulo), fonte: "json-ld" };
    }
  }
  return titulo ? { titulo: limparTitulo(titulo) } : undefined;
}

function atributo(tag: string, nome: string): string | undefined {
  const m = tag.match(new RegExp(`\\b${nome}\\s*=\\s*(?:"([^"]*)"|'([^']*)'|([^\\s>]+))`, "i"));
  return m ? (m[1] ?? m[2] ?? m[3]) : undefined;
}

function metaTags(html: string): Resultado | undefined {
  for (const tag of html.match(/<meta\b[^>]*>/gi) ?? []) {
    const chave = (atributo(tag, "property") ?? atributo(tag, "itemprop") ?? atributo(tag, "name") ?? "").toLowerCase();
    if (!["product:price:amount", "og:price:amount", "price", "twitter:data1"].includes(chave)) continue;
    const preco = numero(atributo(tag, "content"), chave !== "twitter:data1");
    if (preco !== undefined) return { preco, fonte: "meta" };
  }
  // <span itemprop="price" content="189.99">
  const micro = html.match(/<[^>]+itemprop\s*=\s*["']price["'][^>]*>/i);
  const preco = micro ? numero(atributo(micro[0], "content"), true) : undefined;
  return preco !== undefined ? { preco, fonte: "microdata" } : undefined;
}

function amazon(html: string): Resultado | undefined {
  const titulo = html.match(/id="productTitle"[^>]*>([^<]+)/)?.[1];
  const valor = html.match(/"priceAmount"\s*:\s*([\d.]+)/)?.[1];
  let preco = numero(valor, true);
  if (preco === undefined) {
    // O primeiro preço do bloco principal (corePrice); fora dele, o primeiro .a-offscreen da página
    const bloco = html.match(/id="corePrice[^"]*"[\s\S]{0,4000}?a-offscreen">([^<]+)/)?.[1]
      ?? html.match(/class="a-offscreen">([^<]+)/)?.[1];
    preco = numero(bloco);
  }
  if (preco === undefined) return titulo ? { titulo: limparTitulo(titulo) } : undefined;
  return { preco, titulo: limparTitulo(titulo), fonte: "amazon" };
}

function tituloDaPagina(html: string): string | undefined {
  for (const tag of html.match(/<meta\b[^>]*>/gi) ?? []) {
    const chave = (atributo(tag, "property") ?? atributo(tag, "name") ?? "").toLowerCase();
    if (chave === "og:title" || chave === "twitter:title") {
      const t = limparTitulo(atributo(tag, "content"));
      if (t) return t;
    }
  }
  return limparTitulo(html.match(/<title[^>]*>([^<]*)<\/title>/i)?.[1]);
}

/** Lê o preço de uma página de produto. Sem preço, devolve o erro (e o título, se achou). */
export function extrair(html: string, url = ""): Resultado {
  const ehAmazon = /(^|\.)amazon\.[a-z.]+$/i.test(hostDe(url));
  const achados = (ehAmazon ? [amazon(html), jsonLd(html), metaTags(html)] : [jsonLd(html), metaTags(html), amazon(html)])
    .filter((r): r is Resultado => r !== undefined);
  const comPreco = achados.find((r) => r.preco !== undefined);
  const titulo = achados.find((r) => r.titulo)?.titulo ?? tituloDaPagina(html);
  if (comPreco) return { ...comPreco, titulo: comPreco.titulo ?? titulo };
  if (/captcha|robot check|are you a human|access denied|negative_traffic/i.test(html))
    return { titulo, erro: "A loja pediu uma verificação anti-robô (captcha)." };
  return { titulo, erro: "Não achei o preço nesta página." };
}

function hostDe(url: string): string {
  try { return new URL(url).hostname; } catch { return ""; }
}

// ---------------------------------------------------------------------------
// Download da página
// ---------------------------------------------------------------------------

function charsetDe(tipo: string | null, bytes: Uint8Array): string {
  const doHeader = tipo?.match(/charset=([\w-]+)/i)?.[1];
  if (doHeader) return doHeader;
  const inicio = new TextDecoder("latin1").decode(bytes.subarray(0, 4096));
  return inicio.match(/<meta[^>]+charset=["']?([\w-]+)/i)?.[1] ?? "utf-8";
}

export async function verificar(url: string): Promise<Resultado> {
  let endereco: URL;
  try { endereco = new URL(url); } catch { return { erro: "Link inválido." }; }
  if (!/^https?:$/.test(endereco.protocol)) return { erro: "O link precisa começar com http:// ou https://." };

  let resp: Response;
  try {
    resp = await fetch(endereco, {
      redirect: "follow",
      signal: AbortSignal.timeout(TEMPO_LIMITE_MS),
      headers: {
        "User-Agent": UA,
        "Accept": "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
        "Accept-Language": "pt-BR,pt;q=0.9,en;q=0.6",
      },
    });
  } catch (e) {
    const tempo = e instanceof DOMException && (e.name === "TimeoutError" || e.name === "AbortError");
    return { erro: tempo ? "A loja demorou demais para responder." : "Não consegui abrir a página." };
  }

  const bytes = new Uint8Array(await resp.arrayBuffer());
  let html: string;
  try { html = new TextDecoder(charsetDe(resp.headers.get("content-type"), bytes)).decode(bytes); }
  catch { html = new TextDecoder().decode(bytes); }

  if (!resp.ok) {
    const r = extrair(html, resp.url || url); // algumas lojas mandam a página com 404 em produto esgotado
    if (r.preco !== undefined) return r;
    return {
      titulo: r.titulo,
      erro: resp.status === 403 || resp.status === 429 || resp.status === 503
        ? `A loja bloqueou a verificação (HTTP ${resp.status}).`
        : resp.status === 404 ? "A página do produto não existe mais (HTTP 404)." : `A loja respondeu com erro (HTTP ${resp.status}).`,
    };
  }
  return extrair(html, resp.url || url);
}

// ---------------------------------------------------------------------------
// Servidor
// ---------------------------------------------------------------------------

// Deno pelo globalThis: o mesmo arquivo roda nos testes do Node (sem Deno, só as funções exportadas)
interface Ambiente {
  env: { get(nome: string): string | undefined };
  serve(f: (req: Request) => Promise<Response>): void;
}
const deno = (globalThis as unknown as { Deno?: Ambiente }).Deno;

async function autorizado(req: Request, Deno: Ambiente): Promise<boolean> {
  const segredo = Deno.env.get("PRECOS_SEGREDO");
  if (segredo && req.headers.get("x-crankohub-segredo") === segredo) return true;

  const token = req.headers.get("authorization")?.match(/^Bearer\s+(.+)$/i)?.[1];
  const base = Deno.env.get("SUPABASE_URL");
  const chave = req.headers.get("apikey") ?? Deno.env.get("SUPABASE_ANON_KEY");
  if (!token || !base || !chave) return false;
  const r = await fetch(`${base}/auth/v1/user`, { headers: { Authorization: `Bearer ${token}`, apikey: chave } });
  return r.ok;
}

const json = (corpo: unknown, status = 200) =>
  new Response(JSON.stringify(corpo), { status, headers: { "Content-Type": "application/json; charset=utf-8" } });

if (deno) {
  deno.serve(async (req) => {
    if (req.method !== "POST") return json({ erro: "Use POST." }, 405);
    if (!(await autorizado(req, deno))) return json({ erro: "Não autorizado." }, 401);
    let url: unknown;
    try { url = (await req.json())?.url; } catch { /* corpo inválido */ }
    if (typeof url !== "string" || url.length === 0 || url.length > 2000) return json({ erro: "Informe o link do produto." }, 400);
    return json(await verificar(url));
  });
}
