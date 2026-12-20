# FonteMt2BR

Fonte padrão do Metin2 BR para servidores privados!

Deixa a fonte do seu client de Metin2 com a cara do **Metin2 BR clássico**: fonte **Tahoma**, letras espaçadas como no client antigo, e janelas ajustadas para o texto caber.

### [⬇️ Baixar FonteMt2BR.zip](https://github.com/ghiggihub/FonteMt2BR/releases/latest/download/FonteMt2BR.zip)

É um executavél só, sem instalação. Ele faz backup de tudo antes de mexer e tem a opção de restaurar os originais. Funciona no Windows 10 e 11.

## O que ele faz

| Mudança | Onde |
|---|---|
| Fonte do jogo em **Tahoma 13** (grande 15, pequena 11) | `locale_game.txt` nos packs de locale |
| Tira a **Arial forçada** pelo executável | executável do jogo |
| **+1 pixel entre as letras**, como no Metin2 antigo | executável do jogo |
| Tooltips de itens e skills **mais largos**, para os bônus não saírem do quadro | `uitooltip.py` |
| Texto dos **botões em Tahoma 12**, nítido em qualquer tamanho de fonte | `ui.py` |
| **"Tempo de jogo"** cabendo na tela de seleção de personagem | `selectcharacterwindow.py` |

Cada client é diferente. O patcher **procura** cada ponto em vez de usar posições fixas. O que ele não encontrar, ele avisa e pula, sem estragar o resto.

## Como usar

1. **Feche o jogo.**
2. Extraia o zip e copie o `FonteMt2BR.exe` para a **pasta do jogo**, onde ficam o executável e a pasta `pack`.
3. Dê dois cliques nele e escolha:
   - **1) Aplicar**: aplica tudo.
   - **2) Restaurar**: volta os arquivos originais.
4. Abra o jogo.

**Saiu atualização do jogo?** É só rodar o patcher de novo. Ele percebe que os arquivos são novos, faz um backup novo e reaplica. Rodar mais de uma vez não acumula nada, porque ele parte sempre dos originais.

Os backups ficam na pasta `fontpatch_backup`, dentro da pasta do jogo.

## Avisos do Windows ao baixar e abrir

O programa não tem assinatura digital paga, então o Windows desconfia de qualquer exe novo:

- **No navegador:** *"FonteMt2BR.zip não é baixado com frequência"*. Clique nos **⋯** (ou na seta) e depois em **Manter**.
- **Ao abrir:** *"O Windows protegeu o computador"*. Clique em **Mais informações** e depois em **Executar assim mesmo**.

O código-fonte completo está neste repositório para quem quiser conferir o que o programa faz.

## ⚠️ Antes de usar, leia

- **Regras do servidor:** o patcher altera arquivos do client. Alguns servidores proíbem client modificado, mesmo que seja só a parte visual. **Confira as regras ou pergunte a um ADM.** O uso é por sua conta e risco.
- **Windows bloqueando o jogo:** o executável do jogo modificado deixa de ser "conhecido" pelo Windows 11. Se aparecer *"O Controle Inteligente de Aplicativos bloqueou um aplicativo que pode não ser seguro"*, você tem duas opções:
  - Desligar o recurso em *Segurança do Windows → Controle de aplicativos e do navegador → Controle Inteligente de Aplicativos*. Atenção: em muitas versões do Windows ele não pode ser religado sem reinstalar o sistema.
  - Ou usar **Restaurar** e ficar sem as mudanças no executável.
- **Antivírus:** programas que alteram outros executáveis às vezes são acusados por engano (falso positivo). O código está todo neste repositório para quem quiser conferir.
- **Jogo em "Arquivos de Programas":** rode o patcher como administrador.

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
