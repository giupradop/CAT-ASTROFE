# BIGODE: A FUGA

Jogo de plataforma 2D em pixel art feito em Unity. Bigode, um gato calico, é capturado por uma van e levado a um laboratório. Ele precisa escapar, sobreviver às ruas e a um parque vigiado por uma águia, e encontrar o caminho de volta para casa.

## Só quero jogar

Baixe a versão pronta para Windows na página de releases:

**[Baixar BIGODE: A FUGA (Windows)](https://github.com/giupradop/CAT-ASTROFE/releases/latest)**

Extraia o zip e abra o `CATASTROFE.exe`. Se o Windows avisar que "protegeu o computador", clique em **Mais informações** > **Executar assim mesmo**.

O resto deste README é para quem quer abrir o projeto no Unity.

## Requisitos

- **Unity 6000.6.0f1** (Unity 6.6), instalado pelo [Unity Hub](https://unity.com/download). Use exatamente essa versão: outra versão pode converter as cenas e causar conflitos.
- **Git** e **Git LFS**. As imagens, os sons e as fontes ficam no Git LFS. Sem ele, o projeto abre com imagens rosas ou faltando.
- Windows (o projeto foi feito e testado em Windows).
- [Drive](https://drive.google.com/drive/folders/1aXmMBOw6UFCoaaD0Wev6f4-K-AgQPPgD)
- [GDD](https://docs.google.com/document/d/1M1aTOTSOswji2svLa89SGkEpidAuWjxpqVfYEm5qJoA/edit?usp=drivesdk)

## Como baixar

```bash
git lfs install
git clone https://github.com/giupradop/CATASTROFE-2026-10-18_20-02-42.git
```

Se você já tinha clonado antes de instalar o Git LFS, baixe os arquivos que faltam:

```bash
git lfs pull
```

## Como abrir e jogar no Unity

1. Abra o **Unity Hub** e clique em **Add > Add project from disk**.
2. Escolha a pasta do projeto clonado (a que contém `Assets`, `Packages` e `ProjectSettings`).
3. Abra o projeto com a versão **6000.6.0f1**. A primeira abertura demora alguns minutos, porque o Unity importa tudo.
4. Na janela **Project**, abra `Assets/Scenes/00_Menu.unity`.
5. Aperte **Play** (o botão ▶ no topo). Clique em **Jogar** no menu.

Para testar uma fase específica, abra a cena dela em `Assets/Scenes` e aperte Play direto nela.

## Controles

| Ação | Tecla |
|---|---|
| Andar | A / D ou setas |
| Pular | Espaço |
| Correr (gasta a barra de fôlego) | Shift |
| Sentar | S ou seta para baixo |
| Interagir (comer, miar, entrar...) | E |
| Pausar | Esc |

## Ordem das fases

As cenas estão numeradas na ordem em que aparecem no jogo:

| Cena | O que acontece |
|---|---|
| `00_Menu` | Menu inicial |
| `01_Quarto` | Tutorial no quarto do Bigode |
| `02_Rua` | Quintal e rua; captura pela van |
| `03_Laboratorio` | Sala das gaiolas |
| `04_Lab_Corredor` | Corredor com lasers, ácido, cerca elétrica e câmera |
| `05_Lab_Stealth` | Sala de vigilância: se esconder das câmeras |
| `06_Lab_Perseguicao` | Fuga do Trovão, o cão de guarda |
| `07_Beco` | Beco na chuva: puzzle da caixa e fuga do cão vadio |
| `08_Beco2` | Perseguição pelos andaimes |
| `09_Esconderijo` | Bigode se esconde e dorme |
| `10_Sonho` | Encontro com a Deusa Gata |
| `11_Despertar` | Amanhecer: a comida da lixeira dá o pulo alto |
| `12_Parque` | Parque com a águia e o lago |
| `13_Lar` | Volta para casa |
| `14_Creditos` | Créditos |

Cada cena leva à seguinte. Se Bigode for pego ou cair numa armadilha, só a cena atual recomeça.

## Como gerar o executável (.exe)

1. No Unity, abra **File > Build Profiles**.
2. Selecione **Windows** e confira se as cenas de `00_Menu` a `14_Creditos` estão marcadas, nessa ordem.
3. Clique em **Build** e escolha uma pasta vazia fora do projeto (por exemplo, `Build/`).
4. Abra o `.exe` gerado nessa pasta.

## Estrutura do projeto

| Pasta | Conteúdo |
|---|---|
| `Assets/Scenes` | As fases, numeradas na ordem do jogo |
| `Assets/Scripts` | Código do jogo (jogador, inimigos, armadilhas, história, menu) |
| `Assets/Art` | Sprites dos personagens e cenários |
| `Assets/Audio` | Efeitos sonoros 8-bit e músicas |
| `Assets/Prefabs` | Objetos reutilizáveis (Bigode, Trovão, armadilhas, câmera, narrador) |
| `Assets/Settings` | Iluminação, filtros de cor (Volumes) e configurações de render |

## Problemas comuns

- **Imagens rosas ou sumidas:** o Git LFS não baixou os arquivos. Rode `git lfs install` e depois `git lfs pull`, e reabra o Unity.
- **O Unity pede para "atualizar" o projeto:** você está abrindo com outra versão. Instale a 6000.6.0f1 pelo Unity Hub.
- **"Scene is not in the Build Settings" ao trocar de fase:** confira em **File > Build Profiles** se todas as cenas estão na lista.
- **Antes de dar `git pull`, feche o Unity.** Se uma cena estiver aberta e for salva depois do pull, as mudanças de quem enviou podem ser perdidas.
