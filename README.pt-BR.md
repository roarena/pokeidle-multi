# PokeIdle Multi

[English](README.md) · **Português (Brasil)**

Um pequeno app para Windows que mostra até **4 janelas do jogo [PokeIdle](https://pokeidle.io/app) ao mesmo tempo**,
numa grade 2×2, cada uma conectada a uma conta diferente. Cada slot é um perfil de navegador separado, então os
logins ficam isolados e continuam salvos depois de reiniciar.

Ele só **exibe** o jogo. Não clica, não joga e não automatiza nada.

![PokeIdle Multi com 4 slots, tema escuro](docs/screenshots/pt-dark.png)

<details>
<summary>Tema claro</summary>

![PokeIdle Multi com 4 slots, tema claro](docs/screenshots/pt-light.png)

</details>

## Download

**[⬇ Baixar PokeIdleMulti.exe](https://github.com/roarena/pokeidle-multi/releases/latest/download/PokeIdleMulti.exe)**
(última versão, Windows 10/11 x64, cerca de 50 MB)

Todas as versões e notas de lançamento estão na [página de Releases](https://github.com/roarena/pokeidle-multi/releases).
A versão atual é a [v1.0.0](https://github.com/roarena/pokeidle-multi/releases/tag/v1.0.0).

O Windows SmartScreen pode mostrar um aviso na primeira vez que você abrir o app, porque o exe não tem
assinatura de código. Clique em **Mais informações → Executar assim mesmo**, ou [compile você mesmo](#compilar).

## Regras do jogo: leia primeiro

Os termos do PokeIdle permitem:

- no máximo **4 contas por pessoa**,
- no máximo **4 contas conectadas ao mesmo tempo por rede**,
- automação só se ela não explorar bugs, não burlar limites e não sobrecarregar o servidor.

Mais de 4 contas no mesmo dispositivo conta como multi-conta e pode resultar em **banimento permanente**.
Por isso o app tem um limite fixo de 4 slots. Não abra uma segunda cópia do app (ele não deixa abrir duas vezes)
e não entre em outras contas num navegador comum no mesmo PC.

Entrar com a **mesma conta em dois slots** faz o jogo mostrar "sessão tomada" e desconectar a mais antiga.
Use uma conta diferente em cada slot.

## Como usar

1. [Baixe](#download) e abra o `PokeIdleMulti.exe`. Não precisa instalar nada.
2. Entre com uma conta em cada slot. E-mail/senha, Google e Discord funcionam: o Google e o Discord abrem uma
   janela pop-up que se fecha sozinha depois do login.
3. O cabeçalho de cada slot mostra o nick da conta conectada (✓ nick), para você saber qual é qual.

Controles:

| Onde | Controle | O que faz |
|---|---|---|
| Barra superior | **Slots 1 2 3 4** | Quantos slots mostrar (padrão 4). Slots ocultos são fechados, mas os logins continuam salvos. |
| Barra superior | **Recarregar tudo** | Recarrega todos os slots. |
| Barra superior | **Redefinir layout** | Volta os slots para a ordem original (1 2 / 3 4), todos do mesmo tamanho. |
| Barra superior | **Tema** | Sistema (segue o Windows), Claro ou Escuro. |
| Cabeçalho do slot | **✓ nick** / **Não conectado** | Mostra se o slot tem um login do PokeIdle salvo. Só um login salvo volta depois de reiniciar. |
| Cabeçalho do slot | **≡ Slot N** (arrastar) | Arraste a alça ou o nome do slot sobre o cabeçalho de outro slot para trocar os dois de lugar. |
| Cabeçalho do slot | **⋯** | Trocar com outro slot, voltar zoom para 100%, ferramentas de desenvolvedor. |
| Cabeçalho do slot | **↻** / **⌂** | Recarregar o slot / voltar para `https://pokeidle.io/app`. |
| Cabeçalho do slot | **− 100% +** | Zoom do slot. Clique na porcentagem para voltar a 100%. Ctrl+roda do mouse também funciona. |
| Entre os slots | espaços | Arraste o espaço entre os slots para mudar o tamanho deles. |

O app fica em **português (PT-BR)** quando o idioma de exibição do Windows é português, e em **inglês (EN-US)**
nos outros casos. Ele verifica isso ao abrir. Para forçar um idioma, defina `POKEIDLE_MULTI_LANG` como `pt` ou `en`.

A ordem, o tamanho, o zoom e o tema dos slots ficam salvos. Mover, redimensionar e trocar o tema nunca recarrega
o jogo: os slots continuam rodando enquanto você reorganiza.

Os jogos continuam rodando quando a janela não está em foco, está coberta por outras janelas ou minimizada:
a limitação de abas em segundo plano, de timers e de janelas ocultas fica desligada em todos os slots. Um slot
cuja página trava se recarrega sozinho.

Quando você fecha o app, a janela some na hora, mas o app continua rodando por mais alguns segundos enquanto o
navegador de cada slot fecha. Isso garante que o login salvo do jogo (guardado no localStorage do slot) seja
gravado no disco. Encerrar o app pelo Gerenciador de Tarefas pula essa etapa.

### Onde os dados ficam salvos

Tudo fica em `%LOCALAPPDATA%\PokeIdleMulti\`:

- `Profiles\Slot1` … `Profiles\Slot4`: um perfil de navegador por slot (cookies, localStorage, logins).
  Apague uma pasta (com o app fechado) para desconectar aquele slot por completo.
- `settings.json`: número de slots, zoom, ordem dos slots, tamanhos, tema e posição da janela.

## Requisitos

- Windows 10/11 x64.
- Microsoft Edge **WebView2 Runtime**. Ele já vem no Windows 11, então normalmente não há nada para instalar.
  Se estiver faltando, o app avisa e mostra o link para baixar.

## Compilar

Você precisa do SDK do .NET 10:

```powershell
winget install Microsoft.DotNet.SDK.10
```

Depois, na pasta do repositório:

```powershell
.\build.ps1
```

Isso roda o comando abaixo, e o resultado é um único arquivo independente, `dist\PokeIdleMulti.exe` (cerca de
50 MB, não precisa do .NET instalado para rodar):

```powershell
dotnet publish src\PokeIdleMulti.csproj -c Release -o dist
```

### Ícone do app

O `tools\make-icon.ps1` desenha o `src\app.ico`: quatro blocos de tipos (fogo, água, planta, elétrico) sobre um
quadrado escuro. É uma arte original, não tirada do jogo nem da franquia Pokémon. O script também gera uma
prévia, `tools\app-icon-preview.png`. `-Design egg` gera o ícone alternativo de ovo chocando. Rode o script de
novo depois de mudar o desenho e então compile.

## Como funciona

- WinForms + [WebView2](https://learn.microsoft.com/microsoft-edge/webview2/) (o motor Edge/Chromium que já vem
  no Windows, atualizado pelo Windows Update). Isso mantém o navegador atualizado, o que o Cloudflare Turnstile da
  tela de login exige, e o WebGL roda na GPU.
- Cada slot cria o próprio `CoreWebView2Environment` com a própria pasta de dados, então cada slot é um navegador
  separado, com armazenamento separado.
- Flags do Chromium em cada slot: `--disable-background-timer-throttling --disable-renderer-backgrounding
  --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion,IntensiveWakeUpThrottling`.
- Os pop-ups usam o comportamento padrão do WebView2: uma nova janela no mesmo perfil, com `window.opener`, que
  pode se fechar sozinha.

### Autoteste

`PokeIdleMulti.exe --selftest` carrega os slots visíveis, verifica cada um, grava o resultado em
`%LOCALAPPDATA%\PokeIdleMulti\selftest.json` e fecha. Ele verifica:

- se cada slot vê só o próprio cookie e a própria chave de localStorage de teste (isolamento),
- se o WebGL está disponível,
- se os timers continuam na velocidade normal com a janela minimizada por 12 segundos,
- se os pop-ups de `window.open` funcionam,
- se trocar slots de lugar, mover um divisor e trocar o tema não recarregam a página (`pageSurvivedRelayout`).
  O teste devolve o seu layout e o seu tema ao final.

Para testar sem mexer nos seus perfis de verdade, defina antes `POKEIDLE_MULTI_DATA` com uma pasta temporária.
O app passa a guardar todos os dados lá:

```powershell
$env:POKEIDLE_MULTI_DATA = "$env:TEMP\pim-test"; .\dist\PokeIdleMulti.exe --selftest
```

`--selftest-flush` grava muitos dados no localStorage, define um marcador e fecha na hora. Ele verifica se o
marcador chegou ao disco. Use só junto com `POKEIDLE_MULTI_DATA`.

O teste grava só chaves `pim_selftest_*` e as remove depois. A exceção é um marcador que verifica se os dados
persistem: rode o autoteste duas vezes, e a segunda execução mostra o marcador da primeira
(`persistMarkerFromPreviousRun`) e o remove. Ele nunca digita credenciais.
