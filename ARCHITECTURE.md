# Arquitetura do StemMix

Este documento descreve a arquitetura implementada atualmente e serve como guia para futuras alteracoes. Para instalar e operar o aplicativo, consulte [MANUAL_INSTALACAO.md](./MANUAL_INSTALACAO.md).

## Visao geral

O StemMix e um aplicativo Windows Forms em .NET 10. A interface coordena os casos de uso; servicos isolam acesso ao Demucs, mixagem de audio, configuracoes, projetos e playlists. O grafico do equalizador usa ScottPlot.WinForms e requer Windows 10 build 19041 ou superior.

```text
Program
  └── StartupSplashForm
        ├── AppSettingsService
        └── validacao do Python / Demucs / PyTorch / CUDA
  └── MainForm (interface e coordenacao)
        ├── DemucsService ───────────────> demucs.exe / htdemucs_6s
        ├── StemMixerService ────────────> NAudio / dispositivo de audio / EQ
        ├── ProjectService ──────────────> workspace / project.json
        ├── PlaylistService ─────────────> workspace / Playlists/*.playlist.json
        ├── StemCacheService ────────────> cache legado de stems
        └── AudioExporter ───────────────> arquivo WAV
```

## Mapa do codigo

| Arquivo ou pasta | Responsabilidade |
|---|---|
| `Program.cs` | Inicializa WinForms, mostra a validacao inicial e abre a janela principal. |
| `StartupSplashForm.cs` | Exibe o splash e valida Demucs, Python, pacotes de audio e CUDA. A falha e apresentada ao usuario antes de continuar. |
| `MainForm.cs` | Estado compartilhado da tela, construtor e fechamento. Evite concentrar novos casos de uso aqui. |
| `MainForm.Designer.cs` | Controles, layout, estilos e conexao inicial dos eventos da interface. |
| `MainForm.Audio.cs` | Importacao, separacao, cancelamento e exportacao. |
| `MainForm.Projects.cs` | Comandos e eventos de salvar, abrir, autosalvar e listar projetos recentes. |
| `MainForm.StemControls.cs` | Cria os controles de volume, mute e solo das seis faixas. |
| `MainForm.Playback.cs` | Play/pause/stop, anterior/proxima faixa, avanco automatico, seek pelo waveform e atualizacao do tempo. |
| `MainForm.Playlists.cs` | Adicao, remocao, reordenacao, abertura, salvamento e transicao entre projetos da playlist. |
| `Controls/MixerChannelControl.cs` | Componente WinForms desenhado pelo proprio StemMix: strip, fader vertical, valor, botoes mute/solo e medidor LED. |
| `Controls/WaveformPreviewControl.cs` | Desenha o preview de waveform em dois canais, playhead e seek por clique/arraste. Calcula picos em segundo plano. |
| `Controls/GlobalEqualizerControl.cs` | Equalizador Winamp-style de 10 bandas e preamp, curva de resposta, presets, liga/desliga e painel recolhivel. |
| `Models/StemTrack.cs` | Estado de uma faixa durante a sessao e referencias NAudio usadas na mixagem. |
| `Models/SavedProject.cs` | Formato serializado do projeto, estados das faixas, ganhos do EQ e compatibilidade com os antigos ganhos LOW/MID/HIGH. |
| `Models/ProjectPlaylist.cs` | Formato serializado de uma playlist nomeada e seus projetos ordenados. |
| `Models/AppSettings.cs` | Configuracoes persistidas do usuario. |
| `Services/DemucsService.cs` | Executa Demucs como subprocesso e valida/retorna os seis WAVs gerados. |
| `Services/StemMixerService.cs` | Le stems, aplica volume individual, mute/solo, equalizacao global, volume master, playback, seek e leitura da mixagem. |
| `Services/GlobalEqualizerSampleProvider.cs` | Processa os canais com dez filtros peaking e preamp, ajustaveis em tempo real e com bypass. |
| `Services/ProjectService.cs` | Gerencia o workspace, copia o audio, salva/carrega `project.json` e atualiza os recentes. |
| `Services/PlaylistService.cs` | Salva e carrega playlists nomeadas em `Playlists\`, mantendo a ordem dos projetos. |
| `Services/StemCacheService.cs` | Le o cache usado por uma versao anterior e permite migrar os stems ao workspace de projetos. |
| `Services/AppSettingsService.cs` | Detecta e persiste o caminho de `demucs.exe` nas configuracoes do usuario. |
| `Utils/AudioExporter.cs` | Monta um mixer isolado e grava a mixagem atual em WAV. |

Os arquivos `MainForm.*.cs` sao partes da mesma classe `partial MainForm`: compartilham o estado da janela, mas agrupam os eventos e metodos por responsabilidade. A separacao reduz o tamanho de cada arquivo sem criar formularios diferentes.

## Fluxos principais

### Inicializacao

1. `Program.Main` configura o WinForms.
2. `StartupSplashForm` le o caminho do Demucs via `AppSettingsService`.
3. O splash verifica o executavel e executa o Python daquele ambiente para confirmar imports de Demucs/PyTorch e disponibilidade CUDA.
4. Ao concluir, `Program` inicia `MainForm`. Falhas ficam visiveis no splash; o usuario pode continuar para corrigir o caminho pelo menu **Configuracoes**.

### Importar e separar

1. `MainForm.Audio.cs` solicita um MP3/WAV e guarda o caminho de origem.
2. Ao separar, `ProjectService` cria `StemMixWorkSpace\<nome-do-audio>\` e copia para la o audio de origem.
3. Se existir um projeto correspondente ao mesmo hash do audio, seus stems sao reutilizados. Caso contrario, a interface tenta recuperar os stems do cache legado; se nao existirem, chama `DemucsService`.
4. `DemucsService` executa `demucs.exe` assincronamente com `htdemucs_6s` e CUDA, reporta o texto de progresso e valida os seis stems esperados.
5. Os stems ficam no diretorio do projeto e `ProjectService` grava o estado inicial em `project.json`.

### Mixagem, reproducao e exportacao

1. Cada stem e representado por `StemTrack` e lido por um `AudioFileReader`.
2. `StemMixerService` aplica o volume individual por `VolumeSampleProvider`; `MeteringSampleProvider` mede o pico de cada faixa; o mixer combina os stems e processa o sinal pela cadeia EQ de dez bandas → volume master → medidor master.
3. Mute e solo alteram o ganho efetivo de cada faixa. Play/pause e stop sao controlados por `WaveOutEvent`.
4. `WaveformPreviewControl` calcula picos dos canais esquerdo/direito em segundo plano, desenha o playhead e envia pedidos de seek por clique, arraste ou setas.
5. O seek interrompe brevemente a saida, reposiciona todos os leitores para o mesmo tempo e retoma a reproducao se ela estava ativa.
6. `AudioExporter` cria leitores independentes para renderizar a mixagem e o EQ atual para WAV, sem substituir os leitores do player.
7. Uma playlist referencia projetos salvos, preserva a ordem dos itens e avanca para o proximo projeto quando a faixa termina. Anterior, proxima e play carregam o `project.json` selecionado, com os niveis e EQ daquele projeto.

## Controles visuais e licencas

A mesa atual usa `MixerChannelControl`, implementado com desenho GDI+ e controles WinForms do proprio .NET. O codigo e parte do StemMix, nao requer pacote visual pago e nao adiciona uma licenca de terceiros.

Componentes gratuitos avaliados para extensoes visuais:

| Componente | Licenca | Uso adequado |
|---|---|---|
| [Krypton Toolkit](https://github.com/Krypton-Suite/Standard-Toolkit) | BSD-3-Clause | Temas e controles WinForms generalistas; o repositorio indica suporte a .NET 8–11. Nao fornece um fader/VU de audio pronto. |
| [ScottPlot.WinForms 5.1.59](https://www.nuget.org/packages/ScottPlot.WinForms/5.1.59) | MIT | Usado na curva de resposta do equalizador; pacote gratuito compativel com .NET 10. |
| [NAudio](https://github.com/naudio/NAudio) | MIT | Motor de leitura, mixagem, medicao e saida de audio ja utilizado pelo StemMix. |

O EQ combina controles WinForms nativos para os faders com a curva de resposta do ScottPlot. Os strips, medidores e waveform continuam sendo controles proprios. Krypton foi avaliado, mas nao adicionado: nao oferece um fader/VU de audio pronto. O pacote ScottPlot fica fixado no projeto; ao distribuir, mantenha os avisos/licencas de MIT exigidos pelo projeto.

### Salvar e reabrir

- Workspace padrao: `%USERPROFILE%\StemMixWorkSpace`.
- Cada projeto e uma pasta com o nome do audio sem extensao.
- `project.json` registra caminhos relativos, hash do audio, volume geral, estado/preamp/10 bandas do EQ e volume/mute/solo de cada stem.
- A lista de recentes fica em `.recent-projects.json` no workspace e e limitada a 20 itens.
- Playlists nomeadas ficam em `Playlists\<nome>.playlist.json`, com os caminhos dos projetos na ordem de reproducao. Os botoes permitem adicionar projetos em lote, remover/reordenar, salvar e reabrir uma playlist.
- As alteracoes nos controles sao salvas automaticamente depois de uma breve pausa; o usuario tambem pode usar **Arquivo > Salvar projeto**.

Estrutura tipica:

```text
StemMixWorkSpace\
  Minha Musica\
    Minha Musica.mp3
    project.json
    stems\
      htdemucs_6s\
        Minha Musica\
          vocals.wav
          drums.wav
          bass.wav
          guitar.wav
          piano.wav
          other.wav
  .recent-projects.json
  Playlists\
    Mixagem para festa.playlist.json
```

Configuracoes do usuario, como o caminho do Demucs, sao gravadas separadamente em `%APPDATA%\StemMix\settings.json`.

## Diretrizes para futuras alteracoes

1. **Eventos e apresentacao:** mantenha em `MainForm.*.cs`. Coloque cada grupo novo no arquivo parcial correspondente; crie outro arquivo parcial se surgir uma responsabilidade independente.
2. **Operacoes externas ou persistencia:** mantenha em `Services/`. A interface deve chamar um metodo do servico e apresentar progresso/erro, sem duplicar regras de arquivo ou subprocesso.
3. **Estado persistente:** altere `Models/SavedProject.cs` e `ProjectService` juntos. Ao adicionar dados a `project.json`, preserve valores padrao para projetos antigos e valide arquivos/pastas ausentes com mensagens claras.
4. **Novos tipos de faixa:** atualize a lista de stems do `DemucsService`, a validacao de carregamento do projeto e a montagem dos controles. Revise tambem o manual.
5. **Audio:** mantenha a regra de mixagem em `StemMixerService`; exportacao deve continuar usando uma instancia isolada para nao interferir no playback.
6. **Configuracoes:** leia e grave opcoes de usuario por `AppSettingsService`, sem incluir caminhos especificos da maquina no codigo ou no projeto.
7. **Validacao:** apos mudancas, execute `dotnet build .\StemMix.slnx`. Para alteracoes no fluxo de audio/projetos, teste tambem separacao, salvar, fechar, reabrir, mixar e exportar.

## Dependencias externas

- **NAudio**: leitura, mixagem, saida e escrita WAV.
- **Demucs / PyTorch / torchaudio**: separacao local em seis faixas; instalados no ambiente Conda descrito em `environment.yml`.
- **.NET 10 Windows Forms**: janela desktop e controles da aplicacao; alvo Windows 10 build 19041+.
- **ScottPlot.WinForms 5.1.59 (MIT)**: curva visual do equalizador.
