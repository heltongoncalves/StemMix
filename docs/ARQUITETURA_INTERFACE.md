# Arquitetura da interface

Aplicacao C# WinForms.

| Arquivo (em StemMix/) | Responsabilidade |
|---|---|
| MainForm.Designer.cs | Layout base da janela principal |
| MainForm.Playlists.cs | Playlist e desenho dos itens |
| MainForm.WinampTop.cs | Visor, posicao, volume e botoes |
| MainForm.WinampEq.cs | Equalizador, curva e presets |
| WinampTheme.cs | Tema aplicado aos controles |
| Controls/MixerChannelControl.cs | Canal do mixer (fader, mute, solo) |
| Controls/WaveformPreviewControl.cs | Forma de onda |
| Controls/GlobalEqualizerControl.cs | Equalizador global |

## Fluxo da partitura
Stem selecionado > extracao > arquivo em `tabs\` > janela Partitura >
cursor sincronizado ou reproducao MIDI.
