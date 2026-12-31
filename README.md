# StemMix

Aplicativo Windows para separacao local e mixagem de seis faixas usando Demucs e uma GPU NVIDIA.

## Inicio rapido

Siga o [Manual de instalacao e uso](./MANUAL_INSTALACAO.md) para instalar Miniforge, configurar o ambiente Demucs e executar o aplicativo. Para entender a organizacao do codigo e onde implementar mudancas, consulte [ARCHITECTURE.md](./ARCHITECTURE.md).

```powershell
.\run.bat
```

Projetos, audio original, seis stems e ajustes de mixagem ficam em `%USERPROFILE%\StemMixWorkSpace`. Playlists nomeadas ficam em `Playlists\` dentro desse workspace. A aba **PLAYER** prioriza a playlist numerada, com duracao, reordenacao por arraste e retomada da ultima playlist aberta; a aba **MIXER** mantem os controles das faixas e o EQ global de dez bandas. Projetos novos sao criados em **Arquivo > Criar projeto...**. A exportacao atual gera arquivos WAV.
