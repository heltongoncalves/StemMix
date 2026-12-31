# Manual de instalacao e uso do StemMix

Este manual descreve a configuracao inicial em Windows 10 (build 19041 ou superior) ou Windows 11 com GPU NVIDIA. O audio e processado localmente; o modelo Demucs e baixado na primeira separacao.

Para configurar rapido, execute `StemMixDependenciesInstaller` (projeto C# na solucao) como administrador: ele verifica e tenta instalar automaticamente as dependencias faltando (.NET 10 SDK, Miniforge/Conda, yt-dlp e ffmpeg).

## 1. Pre-requisitos

- Windows 10 ou 11 de 64 bits.
- GPU NVIDIA e driver atualizado. Uma RTX 4050 atende ao modo CUDA usado pelo aplicativo.
- .NET 10 SDK. Instale em [dotnet.microsoft.com/download/dotnet/10.0](https://dotnet.microsoft.com/download/dotnet/10.0).
- Miniforge3 para Windows x86_64. Baixe em [conda-forge.org/download](https://conda-forge.org/download/) e execute o instalador com as opcoes padrao.
- **yt-dlp** e **ffmpeg** (opcionais, somente para importar do YouTube). Instale ambos e adicione-os ao PATH do sistema:

  ```powershell
  winget install yt-dlp ffmpeg
  ```

  Ou baixe manualmente em [yt-dlp](https://github.com/yt-dlp/yt-dlp/releases) e [ffmpeg.org](https://ffmpeg.org/download.html). Sem esses executaveis, a opcao **Arquivo > Importar YouTube** sera indisponivel, mas o restante do aplicativo funciona normalmente.

## 2. Instalar o ambiente de audio

Abra o **Miniforge Prompt** pelo menu Iniciar e execute:

```powershell
cd D:\testes\StemMix
conda env create -f .\environment.yml
```

O comando cria o ambiente `demucs-env` com Demucs, FFmpeg e PyTorch com suporte CUDA. O PyTorch ocupa alguns gigabytes; aguarde o download e a instalacao terminarem.

Confirme que o Demucs foi instalado:

```powershell
conda run -n demucs-env where.exe demucs
```

Confirme que o PyTorch consegue usar a GPU:

```powershell
conda run -n demucs-env python -c "import torch; print(torch.cuda.is_available()); print(torch.cuda.get_device_name(0) if torch.cuda.is_available() else 'GPU indisponivel')"
```

O primeiro resultado deve ser `True`, seguido pelo nome da GPU NVIDIA.

## 3. Iniciar o StemMix

Na pasta do projeto, abra `run.bat` ou execute no PowerShell:

```powershell
cd D:\testes\StemMix
.\run.bat
```

Tambem e possivel iniciar pelo SDK:

```powershell
dotnet run --project .\StemMix\StemMix.csproj
```

No aplicativo, abra **Configuracoes > Definir caminho do Demucs...** se o executavel nao estiver no caminho preenchido automaticamente. O caminho padrao do Miniforge e:

```text
C:\Users\<seu-usuario>\miniforge3\envs\demucs-env\Scripts\demucs.exe
```

## 4. Separar e mixar uma musica

1. Use **Arquivo > Importar MP3** e escolha um MP3 ou WAV. O StemMix importa o audio e inicia a separacao; a janela continua responsiva durante o processamento. **Arquivo > Cancelar separacao** interrompe a operacao.
2. Para importar do YouTube, use **Arquivo > Importar YouTube...**, cole a URL do video, escolha a qualidade do audio e clique em **Importar**. O aplicativo baixa o audio com yt-dlp e ffmpeg, converte para MP3 e segue o mesmo fluxo de separacao de faixas. Se houver propaganda no video, o yt-dlp baixa apenas o fluxo principal do video; anuncios injetados pelo player do YouTube normalmente nao aparecem no arquivo de audio extraido.
3. Na aba **MIXER**, ajuste o nivel de cada faixa, use **MUTE** e **SOLO**, e controle o volume geral no canal **MASTER**.
3. Na mesma aba, ajuste o preamp e as dez bandas do equalizador; use os presets ou **FLAT** para voltar ao som neutro. O botao no cabecalho recolhe ou expande o EQ.
4. A aba **PLAYER** abre a playlist e os controles de transporte. Use **Anterior**, **Reproduzir**, **Pausar**, **Parar** e **Proxima**; arraste a forma de onda para buscar uma posicao.
5. Clique em **Arquivo > Exportar mix** para gravar a mixagem atual em WAV. As alteracoes do projeto sao salvas automaticamente apos uma breve pausa; tambem e possivel usar **Arquivo > Salvar projeto**.

Ao iniciar, uma tela de abertura valida o executavel Demucs, o Python/PyTorch e a disponibilidade de CUDA. Se uma verificacao falhar, leia o aviso e escolha **Continuar mesmo assim** para abrir o aplicativo e corrigir a configuracao.

Na primeira separacao, o Demucs pode baixar os pesos do modelo. Essa etapa requer acesso a internet; as separacoes seguintes usam os arquivos locais do modelo.

Para ajustar o executavel do Demucs, use **Configuracoes > Definir caminho do Demucs...**. O caminho e salvo nas configuracoes do usuario e nao precisa ser digitado novamente.

## 5. Salvar e reabrir projetos

Os projetos ficam por padrao em:

```text
C:\Users\<seu-usuario>\StemMixWorkSpace\
```

Cada audio separado cria uma pasta com o nome do arquivo sem extensao. Por exemplo:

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
```

O projeto guarda o audio original, os seis stems e o estado dos sliders, mute, solo e volume geral. Para reabrir, use **Arquivo > Abrir > Abrir projeto...** e selecione `project.json`, ou escolha um dos ultimos 20 em **Arquivo > Abrir > Projetos recentes**.

O nome da pasta do projeto acompanha o nome do audio. Se ja existir um projeto com esse nome para outro audio, renomeie o arquivo de origem antes de separar para evitar sobrescrever o projeto existente.

## 6. Criar e tocar playlists

1. Na aba **PLAYER**, use **Adicionar projetos** para escolher arquivos `project.json` ou **Atual** para incluir o projeto aberto.
2. A playlist mostra a ordem numerada, o nome e a duracao de cada projeto. Clique duas vezes em uma faixa ou selecione-a e pressione **Reproduzir**. A faixa seguinte comeca automaticamente ao terminar a atual.
3. Arraste os itens para mudar a ordem e use **Remover** para excluir um item da fila.
4. Digite um nome, clique em **Salvar** e use a lista suspensa e **Abrir** para trocar de playlist. O StemMix reabre automaticamente a ultima playlist usada na proxima inicializacao.

Os arquivos de playlist ficam em `%USERPROFILE%\StemMixWorkSpace\Playlists\`. Cada item aponta para o projeto salvo; a duracao vem do audio original e a mixagem, os volumes dos stems e o EQ sao restaurados do projeto.

## Solucao de problemas

- **`conda` nao e reconhecido:** abra o **Miniforge Prompt** pelo menu Iniciar, nao um terminal antigo.
- **Demucs nao encontrado:** confira o caminho em **Configuracoes > Definir caminho do Demucs...**.
- **CUDA indisponivel:** atualize o driver NVIDIA e repita o teste de `torch.cuda.is_available()` acima.
- **Separacao falha por memoria da GPU:** feche outros programas que usam a GPU. O modelo de seis stems pode precisar de varios gigabytes de VRAM.
- **Projeto recente nao abre:** confirme que os arquivos dentro da pasta do projeto nao foram movidos ou apagados.
