# CrankoHub — Painel Pessoal de Parâmetros

[![.NET 10](https://img.shields.io/badge/.NET-10.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Plataforma](https://img.shields.io/badge/Plataforma-Windows%2010%20%7C%2011%20%7C%20Linux%20Mint-0078D6.svg)](https://github.com/CrankosEnterprise/cranko-hub/releases/latest)
[![Arquitetura](https://img.shields.io/badge/Arquitetura-x64-green.svg)]()
[![UI](https://img.shields.io/badge/UI-Blazor%20Hybrid-purple.svg)]()
[![Release](https://img.shields.io/github/v/release/CrankosEnterprise/cranko-hub?label=Vers%C3%A3o%20Oficial&color=8B5CF6)](https://github.com/CrankosEnterprise/cranko-hub/releases/latest)

O **CrankoHub** é um aplicativo desktop para Windows e Linux que reúne num só lugar os parâmetros do dia a dia: dieta e peso, carro (abastecimentos, consumo, manutenção e documentos), assinaturas, entretenimento, tarefas, agenda e o histórico de preço dos produtos que você acompanha. A interface é feita em Blazor Hybrid, e os dados ficam numa conta (Supabase) sincronizada entre os aparelhos, com uma cópia local para funcionar offline. Junto vêm alertas inteligentes, notificações do sistema e atualização automática pelo GitHub Releases.

---

## 📥 Download

Baixe a versão oficial do **CrankoHub**:

[![Baixar CrankoHub para Windows](https://img.shields.io/badge/⬇%EF%B8%8F%20Baixar-CrankoHub%20para%20Windows-8B5CF6?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub.exe)
[![Baixar CrankoHub para Linux](https://img.shields.io/badge/⬇%EF%B8%8F%20Baixar-CrankoHub%20para%20Linux-22C55E?style=for-the-badge&logo=linux&logoColor=white)](https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub-linux-x64.tar.gz)
[![Baixar CrankoHub para Android](https://img.shields.io/badge/⬇%EF%B8%8F%20Baixar-CrankoHub%20para%20Android-3DDC84?style=for-the-badge&logo=android&logoColor=white)](https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub-android.apk)

> **Windows:** [`CrankoHub.exe`](https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub.exe)  
> Executável único e autossuficiente (*self-contained* x64), com o .NET 10 embutido. Não precisa instalar: é só baixar e abrir.
>
> **Linux:** [`CrankoHub-linux-x64.tar.gz`](https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub-linux-x64.tar.gz)  
> Extraia o pacote e rode `./instalar.sh`. Ele copia o app para `~/.local/share/CrankoHub/app` e cria o atalho no menu.
>
> **Android:** [`CrankoHub-android.apk`](https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub-android.apk)  
> Abra o arquivo baixado no celular e permita "instalar apps desconhecidos" para o navegador ou o app de arquivos. Não está na Play Store, então o Android pode mostrar um aviso de segurança na primeira vez.
>
> **Compatibilidade do Sistema:**
> - **Windows:** Windows 10 (versão 1809 ou superior) e Windows 11, com o WebView2 (já vem no Windows 11).
> - **Linux:** Linux Mint 21/22 (Cinnamon) ou distribuições com `libwebkit2gtk-4.1-0`.
> - **Android:** Android 7.0 ou superior.
> - **Arquitetura:** x64 (64 bits) no Windows e no Linux; ARM e x86 no Android.
>
> 📦 **Versões Disponíveis:**
> - [Última Versão Estável (Latest)](https://github.com/CrankosEnterprise/cranko-hub/releases/latest)
> - [Todas as Releases Publicadas](https://github.com/CrankosEnterprise/cranko-hub/releases)

---

## 🎯 Principais Funcionalidades

### 1. Início e Alertas
- **Painel inicial** com cards de resumo de cada módulo e a atividade recente.
- **"Precisa de atenção":** uma lista única de pendências, como documento do carro vencendo, manutenção próxima, assinatura para renovar e tarefas atrasadas.
- **Notificações do sistema:** os mesmos alertas aparecem como notificação. Clicar nela abre a tela certa.

### 2. Dieta
- Perfil e meta de peso, registros de peso e medidas corporais.
- Gráficos de **evolução do peso** e de **variação semanal**, além do histórico completo.

### 3. Carro
- **Vários veículos**, organizados em abas: abastecimentos, consumo, manutenção, documentos, motor e calculadoras.
- **Consumo:** km/l e custo por km por período, com gráficos.
- **Manutenção:** histórico, mais lembretes por km ou por data, com o **orçamento e a nota fiscal** (PDF ou foto) anexados a cada serviço.
- **Documentos:** IPVA, licenciamento, seguro e CNH, com vencimento e opção de marcar como pago.
- **Motor:** projetos de preparação com foco no **VW AP** (1.6, 1.8, 2.0, GTI 16V, Golf fluxo cruzado e 1.8 20V Turbo). Troque bloco, taxa, cabeçote, comando (com duração, levante e lobe), turbina (A/R e rotor das caixas quente e fria), injeção, escape, nitro e câmbio, e veja a estimativa de cv e torque sobre o original, a curva e os pontos que não aguentam.
- **Calculadoras:** *Custo de viagem*.

### 4. Assinaturas
- Streaming, softwares e serviços com ciclo de cobrança (mensal, anual...), próximo vencimento e custo total por mês.

### 5. Entretenimento
- Estante de **filmes, séries, animações, animes, jogos e livros**, com status (*Concluído*, *Em andamento*, *Quero ver*), nota e data.
- **Busca automática** de título, capa, sinopse e gêneros em TMDB, AniList, RAWG e Open Library.
- **Roleta** para quando não sabe o que ver: um quiz rápido (tipo, tempo e clima, mais filtros avançados) e três capas girando com sugestões novas, puxadas pelo seu gosto. A escolhida entra como *Quero ver*.

### 6. Tarefas
- Quadros estilo **Kanban** (Trabalho, Faculdade, Pessoal...) com colunas e cards arrastáveis, prazo (com horário de entrega opcional), prioridade, etiquetas, checklist e **anexos** (qualquer arquivo até 20 MB, compactado antes de ir para o servidor: imagem em WebP, o resto em Brotli).
- **Visão "Hoje"** com o que vence hoje, o que está atrasado e o que foi marcado como foco. À noite chega um resumo do que foi concluído.

### 7. Agenda
- Calendário estilo **Google Agenda** com visões **Dia, Semana e Mês**, minicalendário para escolher o dia e grade hora a hora.
- Clique num horário para marcar; **arraste** para mudar o horário ou o dia e puxe a borda para mudar a duração.
- **Agendas coloridas** (Pessoal, Trabalho, Faculdade...), que podem ser escondidas da tela, eventos de dia inteiro, **repetição** (diária, semanal em dias escolhidos, mensal, anual, até uma data) com "só este evento" ou "todos" e **lembretes** por notificação.
- As **tarefas com prazo** aparecem no dia do prazo (as com horário de entrega, na hora certa da grade), com o check para concluir, e dá para filtrar por **quadro**. No Início, um resumo do que ainda vem hoje.

### 8. Preços
- **Verificador de preços:** cole o link de um produto e escolha de quanto em quanto tempo verificar (30 min a 1 vez por dia). O servidor (Supabase: pg_cron + Edge Function) abre a página e anota cada **mudança de preço** com dia e hora, **mesmo com o app fechado**.
- Cartões com o preço atual, quanto mudou, o menor e o maior já vistos; o detalhe tem o gráfico em degraus e a lista das mudanças.
- O banco guarda só as mudanças; o que tem mais de 90 dias vira um resumo por dia, e excluir o produto apaga o histórico dele.

### 9. Personalização
- Tema claro/escuro e **cor de destaque**.
- **Módulos:** cada área pode ser escondida do menu, do Início e das notificações sem perder os dados.

### 10. Conta e Sincronização
- **Login obrigatório (Supabase):** o app abre numa tela de login. Os usuários são criados à mão no painel do Supabase (o cadastro pelo app é fechado).
- Os dados ficam centralizados por usuário e sincronizam item a item entre os aparelhos, inclusive as capas e os anexos das tarefas. As tabelas são protegidas por RLS, e a sessão fica guardada criptografada (DPAPI no Windows, Android Keystore no celular).
- **Funciona offline:** cada aparelho guarda uma cópia da conta. Sem internet, o app abre com ela e envia as mudanças quando a conexão volta.

### 11. Aplicativo
- **Atualização automática:** Configurações → Aplicativo → Atualizações consulta os Releases deste repositório, sem precisar de token.
- **Bandeja do sistema**, iniciar com o Windows e instância única.
- **Versão Linux** nativa (Photino + WebKitGTK), com os mesmos dados e telas.
- **Versão Android** (APK pelo GitHub, fora da Play Store), com as mesmas telas. Os dados vão para o celular pela conta. A atualização baixa o APK novo e abre o instalador do Android, e as notificações aparecem enquanto o app está aberto.

---

## 🏗️ Arquitetura do Projeto

```
cranko-hub/
├── CrankoHub/                       # Projeto principal (WPF + Blazor Hybrid, .NET 10)
│   │                                # Pages, Components, Models e Services têm uma subpasta por módulo
│   │                                # (Agenda, Assinaturas, Carro, Dieta, Entretenimento, Tarefas...).
│   │                                # As subpastas são só organização: os namespaces continuam
│   │                                # CrankoHub.Pages, CrankoHub.Services etc.
│   ├── Pages/                       # Telas .razor, uma pasta por módulo
│   │   ├── Carro/                   # Carro.razor, ModoCarro.razor
│   │   │   └── Abas/                # Abas do Carro (Abastecimentos, Consumo, Manutenção, Documentos, Motor, Calculadoras)
│   │   └── Conta/                   # Minha Conta e Configurações
│   ├── Components/                  # Componentes reutilizáveis
│   │   ├── Comum/                   # Ícones, diálogos, toasts, botões do topo, anexos, Delta
│   │   ├── Graficos/                # GraficoLinha, GraficoBarras e Legenda
│   │   ├── Conta/                   # Tela de login, rodapé da conta, linhas de permissão
│   │   └── <Módulo>/                # Peças de um módulo só (ex.: Carro/MarcadorCombustivel)
│   ├── Layout/                      # LayoutPrincipal.razor (barra do topo com semáforo, menu em cápsula e conta; cabeçalho da página) e LayoutCarro.razor
│   ├── Models/                      # Modelos de dados, por módulo
│   │   └── Comum/                   # EstadoApp (raiz dos dados da conta), Configuracoes, Modulo, Anexo, Graficos...
│   ├── Services/                    # Regras de negócio, cálculos e serviços, por módulo
│   │   ├── Comum/                   # Formatação, alertas, avisos, toasts, navegação
│   │   ├── Dados/                   # Cache local, sincronização e conta no Supabase
│   │   ├── Windows/                 # Só do Windows (bandeja, diálogos, atualização, iniciar com o Windows, cofre)
│   │   ├── Anexos/                  # Compactação e rascunho dos anexos
│   │   ├── Carro/                   # Cálculos do carro, FIPE, Carros na Web
│   │   │   └── ModoCarro/           # Busca de destino, radares de SP, Modo Carro e Bluetooth (Android/Plataforma: aviso de radar)
│   │   └── <Módulo>/                # Cálculos de Agenda, Assinaturas, Dieta, Tarefas, Entretenimento
│   ├── Linux/                       # Projeto Linux (Photino.Blazor), que reaproveita os arquivos acima
│   │   ├── Plataforma/              # Partes exclusivas do Linux (diálogos GTK, notify-send, autostart...)
│   │   ├── Program.cs               # Ponto de entrada do app Linux
│   │   └── instalar.sh              # Instalador para o menu do Cinnamon
│   ├── Android/                     # Projeto Android (.NET MAUI Blazor Hybrid), que também reaproveita os arquivos acima
│   │   ├── Plataforma/              # Partes exclusivas do Android (seletor de arquivos, notificações, atualização por APK...)
│   │   └── Platforms/Android/       # MainActivity, MainApplication e AndroidManifest.xml
│   ├── supabase/migrations/         # SQL do banco (tabelas, RLS, buckets de capas e anexos, pg_cron dos Preços)
│   ├── supabase/functions/          # Edge Functions (verificar-preco: lê o preço da página da loja)
│   ├── wwwroot/                     # index.html, CSS, JavaScript e fontes
│   ├── App.xaml / MainWindow.xaml   # Janela WPF com BlazorWebView
│   ├── CrankoHub.csproj             # Projeto Windows (publica um único .exe)
│   ├── Informacoes/                 # updates.md (o que falta fazer) e finalizados.md (o que já foi entregue)
│   └── README.md                    # Referência rápida do projeto
├── .github/workflows/
│   └── crankohub-release.yml        # Gera o .exe, o pacote Linux e o APK Android e publica no Releases
├── ferramentas/radares/             # Scripts Node que geram a lista de radares de Piracicaba (ver o README da pasta)
├── cranko-hub.slnx                  # Solução (Windows + Linux + Android)
└── README.md                        # Esta página
```

> As notas de desenvolvimento, as decisões tomadas e os próximos updates ficam em [`CrankoHub/README.md`](CrankoHub/README.md).

---

## 🛠️ Tecnologias Utilizadas

- **Linguagem:** C# / Razor
- **Framework:** .NET 10.0 (`net10.0-windows10.0.19041.0` no Windows, `net10.0` no Linux)
- **Interface Gráfica:**
  - Windows: WPF + `Microsoft.AspNetCore.Components.WebView.Wpf` (Blazor Hybrid no WebView2)
  - Linux: `Photino.Blazor` (janela nativa com WebKitGTK)
  - Android: .NET MAUI + `Microsoft.AspNetCore.Components.WebView.Maui` (`net10.0-android`)
- **Gráficos:** componentes próprios (`GraficoLinha`, `GraficoBarras`)
- **Imagens:** `SkiaSharp`, para reduzir as capas do Entretenimento e converter as imagens anexadas às tarefas em WebP
- **Nuvem (opcional):** Supabase (Auth, Data API com RLS, Postgres e Storage) via `HttpClient`, sem SDK extra
- **Segurança local:** Windows DPAPI para a sessão da conta
- **Empacotamento:** `dotnet publish` em arquivo único (*single-file*, *self-contained*) e GitHub Actions

---

## 💻 Requisitos do Sistema

- **Para usar:** Windows 10 (1809+) / 11 x64 ou Linux Mint 21/22 x64.
- **Para desenvolver:** .NET SDK 10.0 instalado.

---

## 🚀 Como Compilar e Executar

### 1. Clonar o Repositório
```powershell
git clone https://github.com/CrankosEnterprise/cranko-hub.git
cd cranko-hub
```

### 2. Compilar a Solução
```powershell
dotnet build cranko-hub.slnx
```

### 3. Iniciar o CrankoHub
```powershell
# Windows
dotnet run --project CrankoHub/CrankoHub.csproj

# Linux
dotnet run --project CrankoHub/Linux/CrankoHub.Linux.csproj
```

---

## 📦 Como Gerar o Executável e Publicar Versões

### Gerar manualmente
```powershell
# Windows: um único CrankoHub.exe autossuficiente
dotnet publish CrankoHub/CrankoHub.csproj -c Release -o out

# Linux: pasta autossuficiente (depois: tar -czf CrankoHub-linux-x64.tar.gz -C out .)
dotnet publish CrankoHub/Linux/CrankoHub.Linux.csproj -c Release -o out

# Android: APK (precisa do workload: dotnet workload install maui-android).
# Sem a chave de assinatura, sai assinado com a chave de debug (bom para testar, não para distribuir).
dotnet publish CrankoHub/Android/CrankoHub.Android.csproj -c Release -o out
```

### 🔐 Chave de assinatura do Android (uma vez só)
O Android só instala uma atualização por cima se o APK novo for assinado com **a mesma chave** do anterior. A chave fica fora do repositório:

1. Gerar a chave (o `keytool` vem com o JDK do Visual Studio, em `C:\Program Files\Microsoft\jdk-*\bin`):
   ```powershell
   keytool -genkeypair -v -keystore crankohub.keystore -alias crankohub -keyalg RSA -keysize 2048 -validity 36500
   ```
   Use a mesma senha para o keystore e para a chave. **Guarde o arquivo e a senha num lugar seguro.** Se a chave for perdida, quem já instalou vai precisar desinstalar para pegar as versões novas.
2. Em **Settings → Secrets and variables → Actions** do repositório, criar:
   - `ANDROID_KEYSTORE_BASE64`: o conteúdo de `[Convert]::ToBase64String([IO.File]::ReadAllBytes("crankohub.keystore"))`
   - `ANDROID_KEYSTORE_PASSWORD`: a senha

### 🚀 Publicação de Novas Versões no GitHub
O workflow [`crankohub-release.yml`](.github/workflows/crankohub-release.yml) roda a cada push na `main`: compila as três versões e publica um Release novo, apagando o automático anterior (fica sempre um só; os feitos à mão até a 3.6.0 ficam como histórico).

1. **Número da versão:** `<major.minor do versao.txt>.<commits desde a última mudança do versao.txt>`.
   - Correção ou ajuste: só fazer o push (`3.7.4` → `3.7.5`).
   - Mudança maior: trocar o [`versao.txt`](versao.txt) no mesmo commit (`3.7` → `3.8`, ou `4.0`). Sai `3.8.0`.

   Não precisa criar tag nem Release: o workflow cria a tag `crankohub-vX.Y.Z` e põe os commits da versão nas notas. Pushes que só mexem em `.md`, `Redesign/` ou `ferramentas/` não geram versão. Para gerar de novo sem commit: **Actions → CrankoHub - Release → Run workflow**.
2. **Nomes padronizados:** os arquivos do Release devem continuar se chamando `CrankoHub.exe`, `CrankoHub-linux-x64.tar.gz` e `CrankoHub-android.apk`.
3. **Persistência do link:** com esses nomes, os links de download direto
   ```
   https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub.exe
   https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub-linux-x64.tar.gz
   https://github.com/CrankosEnterprise/cranko-hub/releases/latest/download/CrankoHub-android.apk
   ```
   apontam sozinhos para a versão nova, e os apps instalados a encontram em Configurações → Atualizações.

---

## 🔑 Integrações (opcionais)

A busca do Entretenimento funciona com AniList e Open Library sem configuração nenhuma. Para filmes, séries e jogos:

1. Abra **Configurações → Integrações**.
2. **TMDB** (filmes, séries e animações): crie uma chave gratuita em [themoviedb.org](https://www.themoviedb.org/settings/api).
3. **RAWG** (jogos): crie uma chave gratuita em [rawg.io/apidocs](https://rawg.io/apidocs).
4. As chaves ficam salvas apenas no seu computador.
