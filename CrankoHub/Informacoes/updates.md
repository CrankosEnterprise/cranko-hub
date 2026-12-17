# CrankoHub — updates

O que ainda vamos fazer no CrankoHub: itens em andamento e os que ainda não começaram. Cada item tem detalhes suficientes para começar sem precisar redescobrir o projeto. Os itens prontos ficam em [finalizados.md](finalizados.md); a referência rápida do projeto está no [README](../README.md).

## 1. Treinos

- Registro de academia: exercício, carga, séries e repetições, por dia.
- Gráfico de evolução da carga por exercício e volume semanal. Conversa com a Dieta (peso × força).

## 2. Hábitos

- Checklist diário (água, leitura, treino, dormir cedo...), com sequência de dias e um mapa de calor do ano.
- Alerta à noite se o checklist do dia não foi preenchido.

## 3. Saúde

- Remédios com horário (notificação pela bandeja), consultas e exames com data.
- Resultados de exames ao longo do tempo (ex.: colesterol, glicemia) em gráfico de linha.

## 11. Modo Carro (CarLink) 🚧 (4ª versão: aviso de radar por cima do Maps/Waze e no visor da central; falta testar no carro)

O CrankoHub não tem mapa nem rota próprios: a navegação fica com o **Google Maps** ou o **Waze**, e o CrankoHub põe por cima deles um **aviso pequeno do próximo radar** (velocidade e metros que faltam), que só aparece com um radar perto. Fica num botão **"Modo Carro"** na página Carro, que só aparece no Android. A central é a **Pioneer AVH-X2550BT**. Origem: `DesktopMeus ProjetosProjeto_MultimidiaPLANO_CarLink.md`.

### Por que mudou
- **14/11/2026 (3ª versão):** o mapa e as rotas próprios (MapLibre, Valhalla, Google Maps com chave, visor da central) davam umas 3 mil linhas e competiam com o Maps/Waze. Saíram; ficou uma barra da música por cima deles.
- **14/11/2026 (4ª versão):** a barra da música cobria a manobra e o trajeto do Maps/Waze e não tinha utilidade. Saiu (sessões de mídia, acesso às notificações, reserva do Spotify); a janela sobreposta agora é o **aviso de radar**.

### Fonte dos radares (testado em 14/11/2026)
- **DER-SP** (rodovias estaduais, inclusive as de concessão como SP 330, SP 348 e Rodoanel): `https://dersp.der.sp.gov.br/Upload/XML/radares.xml` (~3 MB), o XML que a página "Pesquisa de Radares" do DER carrega. Tem coordenadas, `rad_vel_regul` ("100/080 Km/h" = leves/pesados) e `Orientacao` (Norte/Sul/Leste/Oeste). Entram Controlador (radar) e Redutor (lombada eletrônica) com `trc_em_operacao=true`: **1.257**. Os Portáteis e os não metrológicos ficam de fora.
- **CET-SP** (capital): `https://raw.githubusercontent.com/cetsp-dados/dados-fiscalizacao-eletronica/main/Base_Locais_Fiscalizados.csv`, do repositório oficial da CET no GitHub. Entram os ativos (sem DESATIVAÇÃO) que medem velocidade (METROLÓGICO = SIM ou "V" no ENQUADRAMENTO): **837**.
- **Pardal** (`https://raw.githubusercontent.com/murkiriel/pardal/main/estados/SP/radares.csv`, projeto de terceiros que junta dados abertos do Brasil, ODbL, atualizado toda semana): só o que nenhuma outra fonte tem. São os radares **municipais do cadastro do Inmetro** (Campinas, Piracicaba, Limeira, Americana...), com a posição tirada do endereço (menos exata), e os das **rodovias federais** (ANTT, DNIT, PRF): **749**. Ficam de fora os que também vêm do DER, da CET ou do OSM e o avanço de sinal.
- **OpenStreetMap** (`highway=speed_camera`, Overpass): o resto do estado: **1.565**.
- **Piracicaba** (`Services/Carro/ModoCarro/RadaresPiracicaba.cs`, lista dentro do app): **36** radares municipais, montados a partir da lista da prefeitura (jornal JP, jan/2026) e conferidos com o cadastro do Inmetro (`servicos.rbmlq.gov.br/dados-abertos/SP/medidores.json`), que dá a velocidade (50 km/h; 60 na Pádua Dias), o sentido e mais 4 radares que não estavam na lista. Posição: número de porta pelo **CNEFE do IBGE** (Censo 2022) encaixado na via do OSM, e cruzamento pelo ponto em comum das duas vias. O sentido "B/C"/"C/B" vira graus só onde a geometria ficou clara (20 dos 36); nos outros, avisa nos dois sentidos. Ficaram de fora as lombadas dos viadutos Avanzi e Carmignani (sem nome no OSM) e os radares de caminhão. **Não se atualiza sozinho:** gerado por `ferramentas/radares/` (`piracicaba.js` é a lista; `node baixar.js` e `node montar.js` refazem o `.cs` e mostram os medidores do Inmetro que ainda não estão na lista).
- **Cidades com lista própria** (`Services/Carro/ModoCarro/Municipios.cs`, contorno simplificado): dentro de São Paulo vale só a CET, e dentro de Piracicaba só a lista da prefeitura. O OSM e o Inmetro podem ter radares já desligados ou fora do lugar; o DER vale em todo lugar.
- **Repetidos:** sai o radar do Pardal ou do OSM a menos de 60 m de um oficial; sai também o do OSM a até 250 m de um do DER com a mesma velocidade (o mesmo radar marcado em outro ponto da rodovia).
- Total: **4.426** (Piracicaba: 36 da prefeitura + 22 do DER; Campinas 121; Limeira 26).

### Como funciona
- **Tela rápida** (`Pages/Carro/ModoCarro.razor`, `/carro/modo`): escolhe **Google Maps** ou **Waze** (`Config.AppNavegacaoCarro`), busca **"Para onde?"** pelo Photon (`Services/Carro/ModoCarro/BuscaLugares.cs`) e os 6 **recentes**. Abre o app **já navegando** (`google.navigation:q=lat,lng` / `waze://?ll=lat,lng&navigate=yes`). Mostra o que falta liberar (sobrepor e localização).
- **Radares** (`Services/Carro/ModoCarro/RadaresSp.cs`): as três fontes baixadas em paralelo, cada uma com o próprio cache e a própria data (se uma falha, fica a anterior). O Overpass é consultado para o estado inteiro (`area["ISO3166-2"="BR-SP"]`), com 4 servidores de reserva e User-Agent próprio (sem ele o Overpass responde 406). Fica em `radares-sp.json` no aparelho; baixa de novo ao entrar no Modo Carro se tiver mais de 7 dias, ou no botão "Atualizar agora" da engrenagem. `Proximo(lat, lon, rumo)` devolve o mais perto até 2 km dentro de um cone de 40° do rumo do GPS. Com o `direction` do OSM, o radar tem de estar na mesma via; com o sentido do DER, sai o da pista contrária (rumo a mais de 120° do sentido).
- **Aviso** (`Android/Plataforma/RadarCarroService.cs`): serviço em primeiro plano (`specialUse` + `location`) com a notificação **"Modo Carro ativo"** e o botão **Sair**. GPS a cada 1 s / 3 m (`LocationManager`); abaixo de ~10 km/h mantém o radar que já estava e só atualiza os metros. A pílula (placa de velocidade + "Radar 350 m") é uma janela `TYPE_APPLICATION_OVERLAY` **sem foco e sem toques**, na borda esquerda (em cima, no meio ou embaixo: `Config.AvisoRadarPosicao`), visível com o radar a até `Config.AvisoRadarDistancia` (300 m a 2 km, padrão 1 km) e por `Config.AvisoRadarTempo` (até passar, ou 5/10/15/30 s). Mostra "Lombada" nos redutores do DER e fica vermelha acima do limite + 2 km/h. Ao aparecer um radar novo, toca o som `Config.AvisoRadarTom` (bipe curto, bipe duplo, alerta ou o som de notificação do celular; `SomRadar`, no volume das notificações), com o botão "Testar" na engrenagem. Some com o CrankoHub na tela.
- **Radar no visor da central** (`Android/Plataforma/VisorRadar.cs`, 15/12/2026): enquanto a pílula está valendo (mesma distância e mesmo tempo), o CrankoHub pega o visor da Pioneer pelo Bluetooth (AVRCP) com o mesmo truque da rota no visor de 06/11 (`git show 44a5af9`): `MediaSession` própria + áudio mudo sem foco de áudio (o Android dá o visor a quem começou a tocar por último). Título **"Radar 60 km/h · 350 m"**, artista **"Você a 72 km/h"** (ou "REDUZA: …" acima do limite + 2), álbum "CrankoHub · aviso de radar". Passou o radar: solta a sessão e para o áudio, e a central volta à música. Recomeça o áudio mudo a cada 10 s para retomar se o Spotify trocar de música no meio. Botões da central vão ao Spotify. **Só pega o visor com o Bluetooth de áudio conectado e música (`USAGE_MEDIA`) já tocando**, para não tirar a central do rádio. Opção "Mostrar também no visor da central" (`Config.AvisoRadarVisor`, ligada) e botão **"Testar no visor"** (radar de 60 km/h de 500 m até "agora" em ~12 s) na engrenagem do Carro. Log no logcat `CrankoHub.Visor`.
- **Bluetooth do carro** (`Android/Plataforma/CarroBluetoothService.cs`): ao ligar o carro, notificação "Modo Carro pronto" ou abre a tela rápida; ao desligar, guarda **onde estacionou** (GPS liberado pelo serviço do aviso) e sai do Modo Carro (`Config.SairAoDesconectar`).
- **Onde ficam as opções:** na **engrenagem da página Carro** (`Components/Carro/ConfigModoCarro.razor`: aviso de radar, Bluetooth do carro, onde estacionei). As **permissões** do Android também ficam lá (a aba Modo Carro das Configurações gerais saiu).

**Como testar**
1. ✅ `dotnet build` dos três projetos sem erros nem avisos.
2. ⏳ No celular: liberar "Sobrepor a outros apps" e "Localização"; Carro → Modo Carro → escolher um destino no Waze. Na engrenagem do Carro aparecem "4.4xx radares no estado de SP" e a contagem por fonte; "Testar" toca cada som.
3. ⏳ Dirigindo (ou com um app de GPS falso): a pílula aparece a ~1 km de um radar com a velocidade, conta os metros, fica vermelha acima do limite e some depois de passar; sem radar perto nada fica por cima do Maps/Waze.
4. ⏳ No carro: ligar (notificação/abrir), desligar ("Carro estacionado" com o endereço e o aviso some).
5. ⏳ Visor da central, parado, com o Spotify tocando: engrenagem do Carro → "Testar no visor". Conferir: o texto do radar aparece, os metros mudam a cada 1 s (se a Pioneer engasgar, mudar de 50 em 50 m), a música não para nem abaixa, os botões da central mexem no Spotify e, no fim, **o visor volta sozinho para a música** (se ficar preso no texto do CrankoHub ou vazio, é o ponto a resolver). Depois, dirigindo, o mesmo com radar de verdade.
6. `adb logcat -s CrankoHub.Carro CrankoHub.Visor` mostra os erros do GPS, da pílula, do bipe e do visor.

### Mais para frente
- **Outras cidades como Piracicaba:** o mesmo processo (lista da prefeitura + Inmetro + CNEFE) serve para Campinas, Limeira, Americana etc. Se alguma prefeitura publicar a lista com coordenadas, ela substitui os do Inmetro.
- **Lombadas dos viadutos Avanzi e Carmignani** (Piracicaba): marcar a posição quando alguém confirmar onde ficam.
- **Favoritos:** Casa e Trabalho na tela rápida.
- **Fase 2, imagem e toque na tela da central (pesquisa):**
  - Vídeo: o dashboard numa tela secundária (`Presentation` API) → HDMI → adaptador Pioneer CD-AH200 → entrada RGB (modo AppRadio). Exige um celular com saída de vídeo.
  - Toque: no modo AppRadio volta ao celular pelo Bluetooth SPP com o protocolo da Pioneer (ver o projeto "AppRadio Unchained").
  - Saída mais simples: entrada AV (vídeo composto) com conversor HDMI→AV, sem toque.

## Pendências dos itens finalizados

Sobras dos itens que já estão em [finalizados.md](finalizados.md).

- **Linux (item 6):** ícone na bandeja (AppIndicator), se fizer falta; os textos "Windows" em Configurações aparecem também no Linux.
- **Atualização (item 7):** item "Verificar atualizações" no menu da bandeja (`BandejaService`), como no ai-usagebar.
- **Supabase (item 9), testes que faltam:**
  - RLS com duas contas: a conta B não lê nem altera dados da conta A.
  - Capas no Storage: item novo com capa aparece em `capas/<user_id>/`; imagem apagada de `contas/<user_id>/capas/` volta na próxima sincronização; capa trocada ou item excluído some do bucket; sem login, o download pelo `curl` é recusado; redução funcionando no Linux.
- **Supabase (item 9), antes de abrir o login ao público:** cadastro (religar "Allow new users to sign up" e criar a tela, com e-mail de verdade), confirmação de e-mail com SMTP próprio e redefinição de senha, LGPD (política de privacidade, exportação e excluir conta por Edge Function), revisão de RLS no Security Advisor e conferência dos limites do plano gratuito.
- **Anexos nas tarefas e na manutenção (item 15):** rodar `0009_tarefas_anexos.sql` e `0010_manutencao_anexos.sql` no Supabase e testar entre aparelhos (anexar no PC, abrir no celular; remover e conferir que some do bucket `anexos/<user_id>/`).
- **Marcador de combustível (item 16):** rodar `0011_abastecimento_marcador.sql` no Supabase e testar o marcador no celular (arrastar o ponteiro com o dedo).
- **Verificador de Preços (item 25):** publicar a Edge Function `verificar-preco` (sem "Verify JWT"), rodar `0017_precos.sql`, pôr o segredo em `PRECOS_SEGREDO` e testar com a conta. Ideias para depois: preço-alvo com notificação, "baixou X% desde que comecei a acompanhar" no Início e padrão por dia da semana/horário.
- **Episódios no Entretenimento (item 17):** rodar `0012_entretenimento_episodios.sql` no Supabase e testar os nomes dos animes pelo Jikan (MyAnimeList), que não respondeu da rede usada no desenvolvimento.
