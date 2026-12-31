# Especificação de Inicialização do Projeto: Ferramenta Local de Separação e Mixagem de Faixas para Windows

## 1. Visão Geral do Projeto

**Nome do projeto**: StemMix (provisório)

**Objetivo central**: Desenvolver um aplicativo desktop para Windows que recebe um arquivo MP3 como entrada, usa um modelo de IA local para separar a música em faixas independentes (voz, bateria, baixo, guitarra, piano, outros) e oferece um controle deslizante de volume independente para cada faixa. O usuário pode ajustar o volume de cada faixa em tempo real, silenciar instrumentos específicos (por exemplo, remover a guitarra) e exportar o resultado da mixagem.

**Usuário-alvo**: Você mesmo (com conhecimentos básicos de programação, possui GPU NVIDIA, deseja executar localmente no Windows, sem depender de serviços em nuvem).

**Produto de referência**: Funcionalidades de separação e mixagem do Moises.ai, mas totalmente local e personalizável.

**Rota técnica**: Baseada na Opção 3 — **reutilizar a arquitetura e o código do projeto open-source existente `wm5410/Audio-Separation-App`**, fazendo melhorias e adaptações sobre ele, em vez de desenvolver do zero.


## 2. Seleção Tecnológica e Justificativa

### 2.1 Motor central de separação: Demucs

O Demucs (Meta Research) é o padrão de facto open-source atual para separação de faixas de áudio, suportando modelos de 4 stems (voz/bateria/baixo/outros) e 6 stems (adicionando guitarra/piano). O modelo `htdemucs_6s` atende diretamente à necessidade de "separar a guitarra".

### 2.2 Projeto base: `wm5410/Audio-Separation-App`

A stack tecnológica deste projeto corresponde muito bem às suas necessidades:

| Dimensão | Estado atual do projeto | Grau de adequação ao projeto |
|----------|--------------------------|------------------------------|
| Linguagem | C# (Windows Forms) | Adequado para desktop Windows |
| Reprodução/mixagem de áudio | NAudio | Biblioteca de áudio .NET madura e estável |
| Motor de separação | Demucs (chamado via ambiente conda) | Viabilidade já comprovada |
| Funcionalidades existentes | Importar MP3/WAV, separar, sliders de volume, exibição de forma de onda, reprodução | Cobre 80% dos requisitos centrais |
| Funcionalidades ausentes | Suporte a 6 stems, configuração de aceleração por GPU, exportação de mixagem | Precisam ser complementadas |

**Motivo da escolha**: Este projeto já resolve o problema de integração mais crítico — "C# chamando Demucs + mixagem com NAudio" —, tem volume de código moderado e dificuldade de adaptação menor do que construir do zero.

### 2.3 Solução de aceleração por GPU

Você tem GPU NVIDIA; o Demucs suporta aceleração CUDA. Configurações-chave:

- Instalar PyTorch com suporte CUDA (`cu121` ou versão correspondente)
- O Demucs tenta usar GPU por padrão e recorre à CPU se a memória de vídeo for insuficiente
- Requisito de memória de vídeo: recomenda-se ~7GB VRAM; para pouca memória (3GB) pode-se usar `--segment 8` para reduzir; para memória extremamente baixa (2GB), definir `PYTORCH_NO_CUDA_MEMORY_CACHING=1`

### 2.4 Projetos alternativos/de referência (para aproveitar funcionalidades)

| Projeto | Pontos aproveitáveis | Fonte |
|---------|----------------------|-------|
| `stem-separator` (PyPI) | Sintaxe de remixagem personalizada `--remix "vocals:0.5,drums:1.0"`, chamada de modelo 6-stem |  |
| `music-recort` (Rust+Tauri) | Streaming de progresso, gerenciamento de arquivos de projeto, detecção de BPM |  |
| `demucs-onnx` | Caminho de inferência ONNX (opcional, reduz dependência do PyTorch) |  |


## 3. Especificação Funcional

### 3.1 Funcionalidades obrigatórias (MVP)

| Nº | Funcionalidade | Descrição | Prioridade |
|----|----------------|-----------|------------|
| F1 | Importação de áudio | Suporte à seleção e carregamento de arquivos MP3 e WAV | P0 |
| F2 | Separação de faixas | Chamar o modelo Demucs `htdemucs_6s`, gerando 6 stems: vocals, drums, bass, guitar, piano, other | P0 |
| F3 | Exibição de progresso da separação | Mostrar progresso/status durante a separação, sem bloquear a UI | P0 |
| F4 | Sliders de volume | Controle de volume independente para cada stem (0%–100% ou ganho 0–2.0) | P0 |
| F5 | Mudo/solo | Cada stem pode ser silenciado (mute) ou isolado (solo) | P0 |
| F6 | Reprodução de mixagem em tempo real | Ajustes nos sliders refletem em tempo real na reprodução | P0 |
| F7 | Exportação de mixagem | Exportar o resultado da mixagem atual como MP3 ou WAV | P0 |
| F8 | Exibição de forma de onda | Exibir a forma de onda de cada stem (pode ser simplificado) | P1 |

### 3.2 Funcionalidades avançadas (iterações futuras)

| Nº | Funcionalidade | Descrição |
|----|----------------|-----------|
| F9 | Cache de separação | Ao reabrir o mesmo arquivo, reutilizar os stems já separados, evitando recálculo |
| F10 | Processamento em lote | Selecionar uma pasta e separar em lote |
| F11 | Salvar/carregar projeto | Salvar o estado atual da mixagem (volume de cada faixa, estado de mudo) |
| F12 | Substituição de faixa | Substituir um stem por áudio externo (ex.: substituir a guitarra original pela sua própria gravação) |
| F13 | Detecção de batida/tonalidade | Exibir BPM e tonalidade, auxiliando no estudo |


## 4. Design da Arquitetura

### 4.1 Arquitetura geral

```
┌─────────────────────────────────────────────────────────────┐
│                 Windows Forms UI (C#)                        │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────────┐ │
│  │ Importar  │  │ Controle  │  │ Painel de │  │ Forma de     │ │
│  │ arquivo   │  │ separação │  │ mixagem   │  │ onda/progresso│ │
│  └──────────┘  └──────────┘  └──────────┘  └──────────────┘ │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│              Camada de lógica de negócio (C#)                │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────────┐   │
│  │ Invocador     │  │ Mixer NAudio  │  │ Gerenciador de   │   │
│  │ Demucs        │  │ (Mixer)       │  │ arquivos Stem    │   │
│  │ (Process)     │  │               │  │ (cache/leitura)  │   │
│  └──────────────┘  └──────────────┘  └──────────────────┘   │
└─────────────────────────────────────────────────────────────┘
                              │
              ┌───────────────┴───────────────┐
              ▼                               ▼
┌─────────────────────────┐     ┌─────────────────────────────┐
│  Ambiente Python (conda) │     │  Sistema de arquivos         │
│  ┌───────────────────┐  │     │  ┌───────────────────────┐  │
│  │ demucs.exe        │  │     │  │ input/song.mp3        │  │
│  │ (htdemucs_6s)     │  │     │  │ output/stems/*.wav    │  │
│  └───────────────────┘  │     │  └───────────────────────┘  │
│  PyTorch + CUDA         │     │                             │
└─────────────────────────┘     └─────────────────────────────┘
```

### 4.2 Fluxo de dados principal

1. **Importação**: usuário seleciona MP3 → copiar/referenciar no diretório de trabalho → UI exibe o nome do arquivo
2. **Separação**: C# inicia o subprocesso `demucs.exe` → parâmetros: `-n htdemucs_6s -d cuda -o <output_dir> <input_file>` → aguarda assincronamente a conclusão → analisa a lista de arquivos de saída
3. **Carregamento dos Stems**: ler os 6 arquivos WAV → carregar com `AudioFileReader` do NAudio → criar um `VolumeSampleProvider` para cada um
4. **Reprodução da mixagem**: todos os `VolumeSampleProvider` convergem para `MixingSampleProvider` → saída para `WaveOutEvent`
5. **Ajuste dos sliders**: alterar o valor `Volume` do `VolumeSampleProvider` correspondente → efeito em tempo real
6. **Exportação**: usar `WaveFileWriter` do NAudio para gravar a saída do `MixingSampleProvider` em arquivo → opcionalmente converter para MP3


## 5. Especificação Detalhada de Implementação

### 5.1 Configuração do ambiente (uma única vez)

**Ambiente Python** (referência ao `environment.yml` do `Audio-Separation-App`):

```yaml
name: demucs-env
channels:
  - defaults
  - conda-forge
dependencies:
  - python=3.10
  - ffmpeg
  - pip
  - pip:
    - demucs
    - torch
    - torchaudio
```

**Passos-chave para aceleração por GPU** (Windows + NVIDIA):

```powershell
# No ambiente demucs-env, primeiro desinstalar a versão CPU do torch, se existir
python -m pip uninstall torch torchaudio

# Instalar PyTorch com CUDA (escolha conforme sua versão de CUDA)
# Exemplo para CUDA 12.1:
pip install torch torchaudio --index-url https://download.pytorch.org/whl/cu121
```

**Verificar disponibilidade da GPU**:

```powershell
conda activate demucs-env
python -c "import torch; print(torch.cuda.is_available())"
# Deve imprimir True
```

**Caminho do Demucs**: `C:\Users\<usuário>\anaconda3\envs\demucs-env\Scripts\demucs.exe`

### 5.2 Estrutura do projeto C# (adaptada de `Audio-Separation-App`)

```
StemMix/
├── StemMix.sln
├── StemMix/
│   ├── StemMix.csproj
│   ├── Program.cs
│   ├── MainForm.cs              # Janela principal (adaptada do projeto original)
│   ├── MainForm.Designer.cs
│   ├── Services/
│   │   ├── DemucsService.cs     # Encapsula chamada ao Demucs (novo parâmetro 6-stem)
│   │   ├── StemMixerService.cs  # Lógica de mixagem NAudio (nova função de exportação)
│   │   └── StemCacheService.cs  # Gerenciamento de cache (novo)
│   ├── Models/
│   │   └── StemTrack.cs         # Modelo de dados da faixa (nome, caminho, volume, mudo)
│   └── Utils/
│       └── AudioExporter.cs     # Exportação MP3/WAV
└── environment.yml              # Definição do ambiente conda
```

### 5.3 Design das classes centrais

**Modelo `StemTrack`**:

```csharp
public class StemTrack
{
    public string Name { get; set; }        // "vocals", "drums", "bass", "guitar", "piano", "other"
    public string FilePath { get; set; }    // Caminho do arquivo WAV
    public float Volume { get; set; } = 1.0f;  // 0.0 ~ 2.0
    public bool IsMuted { get; set; } = false;
    public bool IsSolo { get; set; } = false;
    public AudioFileReader Reader { get; set; }
    public VolumeSampleProvider VolumeProvider { get; set; }
}
```

**Método principal do `DemucsService`**:

```csharp
public async Task<List<StemTrack>> SeparateAsync(string inputPath, string outputDir, 
    IProgress<string> progress, CancellationToken ct)
{
    var demucsExe = @"C:\Users\<user>\anaconda3\envs\demucs-env\Scripts\demucs.exe";
    var args = $"-n htdemucs_6s -d cuda -o \"{outputDir}\" \"{inputPath}\"";
    
    // Iniciar processo, redirecionar stdout/stderr para análise de progresso
    // Formato de saída do Demucs: percentual de progresso da separação, informações de carregamento do modelo
    // Analisar "Separated track ..." ou números percentuais para atualizar progress
    
    // Após conclusão, procurar 6 WAVs em outputDir/htdemucs_6s/<song_name>/
    // Retornar lista de StemTrack
}
```

**Lógica de mixagem do `StemMixerService`** (baseada em NAudio):

```csharp
// Carregar todos os stems
var readers = stems.Select(s => new AudioFileReader(s.FilePath)).ToList();
var volumeProviders = readers.Select(r => new VolumeSampleProvider(r)).ToList();
var mixer = new MixingSampleProvider(volumeProviders);

// Evento do slider → atualizar Volume do VolumeSampleProvider correspondente
// Mudo → Volume = 0 (ou usar flag Mute)
// Solo → Volume = 0 para todas as outras faixas

// Reprodução
var waveOut = new WaveOutEvent();
waveOut.Init(mixer);
waveOut.Play();

// Exportação
var writer = new WaveFileWriter(outputPath, mixer.WaveFormat);
mixer.Read(writer, ...); // ou usar WaveFileWriter.CreateWaveFile
```

### 5.4 Especificação do layout da UI

```
┌─────────────────────────────────────────────────────────────┐
│ Barra de menu: File | Tools | Help                           │
├─────────────────────────────────────────────────────────────┤
│ Barra de ferramentas: [Importar MP3] [Separar] [Exportar mix] [Play/Pause] [Stop] │
├─────────────────────────────────────────────────────────────┤
│ Info do arquivo: song.mp3 | Duração: 3:45 | Status: Separado │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────────────────────────────────────────────┐    │
│  │ Área de exibição de forma de onda (opcional, simplificada) │ │
│  └─────────────────────────────────────────────────────┘    │
├─────────────────────────────────────────────────────────────┤
│  Painel de mixagem (6 linhas, uma por stem)                  │
│  ┌────────┬────────┬──────────┬────────┬────────┬────────┐ │
│  │ Faixa   │ Mudo   │ Slider vol │ Solo   │ Forma  │ Status │ │
│  ├────────┼────────┼──────────┼────────┼────────┼────────┤ │
│  │ Vocals │ [M]    │ ●──────── │ [S]    │ ▁▃▅▇  │ Pronto │ │
│  │ Drums  │ [M]    │ ●──────── │ [S]    │ ▁▃▅▇  │ Pronto │ │
│  │ Bass   │ [M]    │ ●──────── │ [S]    │ ▁▃▅▇  │ Pronto │ │
│  │ Guitar │ [M]    │ ●──────── │ [S]    │ ▁▃▅▇  │ Pronto │ │
│  │ Piano  │ [M]    │ ●──────── │ [S]    │ ▁▃▅▇  │ Pronto │ │
│  │ Other  │ [M]    │ ●──────── │ [S]    │ ▁▃▅▇  │ Pronto │ │
│  └────────┴────────┴──────────┴────────┴────────┴────────┘ │
├─────────────────────────────────────────────────────────────┤
│ Barra de progresso: [████████░░░░░░░░] Separando... 45%      │
└─────────────────────────────────────────────────────────────┘
```

**Interações-chave**:
- Faixa do slider: 0.0 (mudo) a 2.0 (ganho 200%), padrão 1.0
- Botão de mudo: alterna o `Volume` da faixa entre 0 e o valor original
- Botão de solo: alterna o estado de solo da faixa; as demais ficam automaticamente mudas (visualmente os sliders ficam cinzas)
- Durante a separação: desabilitar sliders e reprodução, exibir barra de progresso


## 6. Etapas de Implementação (ordem sugerida)

### Fase 1: Validação do ambiente (1–2 horas)

1. Instalar Anaconda3 (se ainda não instalado)
2. Criar o ambiente `demucs-env`, instalar `demucs` + PyTorch com CUDA
3. Validação por linha de comando: `demucs -n htdemucs_6s -d cuda "test.mp3"` deve gerar 6 WAVs normalmente
4. Registrar o consumo real de memória de vídeo e o tempo de separação (como referência para otimizações posteriores)

### Fase 2: Execução do projeto base (2–4 horas)

1. Clonar `wm5410/Audio-Separation-App` localmente
2. Configurar Visual Studio 2022 + carga de trabalho de desenvolvimento desktop .NET conforme o README
3. Alterar o caminho de `demucs.exe` para o caminho do seu ambiente conda
4. Executar o fluxo original de separação 4-stem, confirmando que UI e reprodução funcionam

### Fase 3: Adaptação para 6-stem (4–6 horas)

1. Alterar parâmetro do `DemucsService`: `-n htdemucs` → `-n htdemucs_6s`
2. Alterar análise de saída: de 4 WAVs para 6 (adicionar `guitar.wav`, `piano.wav`)
3. Alterar UI: painel de mixagem de 4 para 6 linhas
4. Testar: confirmar que a faixa de guitarra é separada independentemente e que o slider controla o volume da guitarra

### Fase 4: Funcionalidade de exportação (2–3 horas)

1. Implementar `AudioExporter`: usar NAudio para gravar a saída do `MixingSampleProvider` em WAV
2. Opcional: integrar codificador LAME (`lameenc` ou suporte MP3 do NAudio) para exportar MP3
3. Adicionar diálogo de exportação (escolher caminho, formato)

### Fase 5: Otimização de experiência (conforme necessário)

1. Cache de separação: calcular hash do arquivo de entrada; se já separado, pular o Demucs
2. Análise de progresso: extrair percentual do stderr do Demucs (formato precisa ser confirmado na prática)
3. Tratamento de erros: avisar o usuário ou recorrer automaticamente à CPU quando a memória de vídeo da GPU for insuficiente


## 7. Riscos Conhecidos e Mitigações

| Risco | Impacto | Mitigação |
|-------|---------|-----------|
| Formato de saída de progresso do Demucs não é claro | Barra de progresso não exibe precisão | Usar inicialmente animação de "progresso indeterminado"; analisar posteriormente a saída real de stderr |
| Memória de vídeo insuficiente (<4GB) | Falha na separação ou muito lenta | Detectar `torch.cuda.get_device_properties` na inicialização; se insuficiente, avisar ou adicionar automaticamente `--segment 8` |
| Alto uso de CPU na mixagem de 6 faixas com NAudio | Engasgos na reprodução | Usar `WaveOutEvent` (não `WaveOut`), buffer de 200ms+ |
| Qualidade de separação do `htdemucs_6s` inferior ao 4-stem | Vazamento entre guitarra/piano | Limitação inerente do modelo; indicar na UI que "o resultado da separação é uma estimativa" |
| Caminho do ambiente conda hardcoded na chamada C# | Falha ao trocar de máquina | Oferecer item de configuração "Caminho do Demucs" nas configurações, ou detectar automaticamente caminhos comuns |


## 8. Critérios de Aceitação

O projeto estará concluído quando atender às seguintes condições:

1. **Importação**: conseguir selecionar qualquer arquivo MP3 e carregá-lo
2. **Separação**: após clicar em "Separar", executar com aceleração por GPU e gerar 6 arquivos WAV (vocals/drums/bass/guitar/piano/other)
3. **Mixagem**: 6 faixas, cada uma com um slider de volume; arrastar altera o som da reprodução em tempo real
4. **Remover guitarra**: arrastar o slider de Guitar para 0 faz a guitarra desaparecer (ou diminuir significativamente) durante a reprodução
5. **Exportação**: clicar em "Exportar" gera um arquivo MP3/WAV com o estado atual da mixagem
6. **Estabilidade**: separar uma música de 3–4 minutos sem travamentos nem congelamento da UI


## 9. Resumo de Recursos de Referência

| Recurso | Uso | Link/Identificador |
|---------|-----|-------------------|
| `wm5410/Audio-Separation-App` | Projeto base (C# + Demucs + NAudio) | GitHub  |
| Documentação oficial do Demucs | Configuração de GPU, gerenciamento de memória de vídeo | GitHub facebookresearch/demucs  |
| `stem-separator` PyPI | Referência de sintaxe de remixagem, exemplo de chamada 6-stem | PyPI  |
| `music-recort` | Referência de streaming de progresso, design de arquivo de projeto | GitHub  |
| `demucs-onnx` | Opcional: caminho de inferência ONNX (reduz dependência do PyTorch) | PyPI  |
| NAudio | Reprodução/mixagem/exportação de áudio .NET | GitHub naudio/NAudio |

---

**Próximo passo**: Colocar esta especificação como `init.md` na raiz do projeto e solicitar ao agente de codificação que comece pela Fase 2 (clonar o projeto base → executar → adaptar conforme a Fase 3).