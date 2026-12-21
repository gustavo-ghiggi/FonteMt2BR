# FonteMt2BR

Fonte padrão do Metin2 BR para servidores privados!

Deixa a fonte do seu client de Metin2 com a cara do **Metin2 BR clássico**: fonte **Tahoma**, letras espaçadas como no client antigo, e janelas ajustadas para o texto caber.

### [⬇️ Baixar FonteMt2BR.zip](https://github.com/gustavo-ghiggi/FonteMt2BR/releases/latest/download/FonteMt2BR.zip)

É um executável só, sem instalação. Ele faz backup de tudo antes de mexer e tem a opção de restaurar os originais. Funciona no Windows 10 e 11.

📋 O que mudou em cada versão: veja o [histórico de versões (CHANGELOG)](CHANGELOG.md).

## O que ele faz

| Mudança | Onde |
|---|---|
| Fonte do jogo em **Tahoma 14** (grande 16, pequena 12), tamanho em que O, S e d ficam redondos | `locale_game.txt` nos packs de locale |
| Tira a **Arial forçada** pelo executável | executável do jogo |
| **+1 pixel entre as letras**, como no Metin2 antigo | executável do jogo |
| **Tooltips se ajustam ao texto**: item simples mantém o tamanho original, bônus longos alargam o quadro | `uitooltip.py` |
| Texto dos **botões em Tahoma 12**, nítido; dicas de botão (ex.: Item Mall) **não saem da tela** | `ui.py` |
| **Janela de NPC/quest**: texto quebra antes da borda e os botões (opções, Próximo) ficam dentro da janela | `uiquest.py` |
| **Aba Quests**: nomes longos quebram em 2 linhas, sem cortar | `uicharacter.py` |
| **Detalhes de Personagem**: nomes na fonte padrão e painel mais largo | `uicharacterdetails.py` |
| **"Tempo de jogo"** cabendo na tela de seleção de personagem | `selectcharacterwindow.py` |
| **Janela de senha** (armazém / Item Mall) mais larga | `passworddialog.py` |
| **Bot Verify** (anti-bot svside): "Clear" e "Delete" cabendo nos botões | `svsideoi.py` |

**Dica:** jogue na resolução nativa do monitor (por exemplo, tela cheia 1920×1080). Numa janela maior que a tela, ou numa resolução diferente da do monitor, o Windows estica a imagem e algumas letras parecem tortas.

Cada client é diferente. O patcher **procura** cada ponto em vez de usar posições fixas. O que ele não encontrar, ele avisa e pula, sem estragar o resto.

## Como usar

1. **Feche o jogo.**
2. Extraia o zip e abra o `FonteMt2BR.exe`.
3. Se ele não achar a pasta do jogo sozinho, clique em **Escolher pasta...** e selecione a pasta onde ficam o executável do jogo e a pasta `pack`.
   (Dica: colocando o `FonteMt2BR.exe` dentro da pasta do jogo, ele já abre com ela selecionada.)
4. Clique em **Aplicar fonte**. Para desfazer, use **Restaurar originais**.
5. Abra o jogo.

**Saiu atualização do jogo?** É só rodar o patcher de novo. Ele percebe que os arquivos são novos, faz um backup novo e reaplica. Rodar mais de uma vez não acumula nada, porque ele parte sempre dos originais.

Os backups ficam na pasta `fontpatch_backup`, dentro da pasta do jogo.

## Avisos do Windows ao baixar e abrir

O programa não tem assinatura digital paga, então o Windows desconfia de qualquer exe novo:

- **No navegador:** *"FonteMt2BR.zip não é baixado com frequência"*. Clique nos **⋯** (ou na seta) e depois em **Manter**.
- **Ao abrir:** *"O Windows protegeu o computador"*. Clique em **Mais informações** e depois em **Executar assim mesmo**.

O código-fonte completo está neste repositório para quem quiser conferir o que o programa faz.

## Compatibilidade

- Clients com packs **EterPack** (`.eix` + `.epk`, cabeçalho `MCOZ`), o formato clássico da maioria dos servidores baseados no client 40250. A chave de criptografia dos packs é encontrada automaticamente no executável.
- Executável **32 bits** sem compactação ou proteção (Themida, VMProtect etc.). Num exe protegido, as mudanças no executável não são aplicadas.
- Scripts em **`.py`**. Se o client usar scripts compilados (`.pyc`), os ajustes de janela são pulados.
- **Não suportado:** outros formatos de pack (FoxFS, ZIP, packs com tipos de criptografia 3+).

## Compilar

Não precisa instalar nada: o compilador C# já vem no Windows (.NET Framework 4). Rode `build.bat`, e o executável sai em `dist\FonteMt2BR.exe`.

## Como funciona (técnico)

- **Packs:** o índice `.eix` é LZO1X + XTEA. O patcher varre o executável até achar a chave de 16 bytes que decifra o índice. Os arquivos alterados são gravados sem compressão no fim do `.epk`, com o índice atualizado (tamanho, CRC32, posição).
- **Fonte forçada:** o client escolhe a fonte pelo codepage, e para o 1252 (português) usa `"Arial"`. O patcher troca essa string por `"Tahoma"`.
- **Espaçamento:** na função que gera cada letra (logo após `GetCharABCWidthsFloatW`), o "avanço" da letra ganha +1.
- **Botões em tamanho par:** com fonte de tamanho ímpar, o texto centralizado na vertical cai em meio pixel e fica borrado. Por isso os botões ficam fixos em 12.
