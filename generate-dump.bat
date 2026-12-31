@echo off
setlocal
pushd "%~dp0" || (echo Nao foi possivel acessar a pasta do projeto.& exit /b 1)
set "OUTPUT=%~1"

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference='Stop'; $root=(Get-Location).Path; if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'Git nao foi encontrado no PATH.' }; git -C $root rev-parse --show-toplevel *> $null; if ($LASTEXITCODE -ne 0) { throw 'Esta pasta nao parece ser um repositorio Git.' }; $out=if ($env:OUTPUT) { [IO.Path]::GetFullPath($env:OUTPUT) } else { Join-Path $root 'project-dump.txt' }; $files=@(git -C $root ls-files --cached --others --exclude-standard); if ($LASTEXITCODE -ne 0) { throw 'Nao foi possivel listar os arquivos do repositorio.' }; $docs=@('README.md','ARCHITECTURE.md','MANUAL_INSTALACAO.md','especificacao.txt','init.md'); $files=@($files + $docs | Sort-Object -Unique); $writer=[System.IO.StreamWriter]::new($out,$false,[System.Text.UTF8Encoding]::new($true)); $count=0; try { $writer.WriteLine('Exportacao do projeto: '+$root); $writer.WriteLine('Arquivos listados pelo Git; regras de .gitignore aplicadas.'); $writer.WriteLine(''); foreach ($f in $files) { $p=Join-Path $root $f; if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { continue }; if ([IO.Path]::GetFullPath($p) -eq $out) { continue }; $writer.WriteLine(('='*80)); $writer.WriteLine('ARQUIVO: '+$f); $writer.WriteLine(('='*80)); $b=[IO.File]::ReadAllBytes($p); if ([Array]::IndexOf($b,[byte]0) -ge 0) { $writer.WriteLine('[Conteudo binario omitido]') } else { $writer.WriteLine([Text.Encoding]::UTF8.GetString($b)) }; $writer.WriteLine(''); $count++ } } finally { $writer.Dispose() }; Write-Host ('Concluido: '+$count+' arquivos em '+$out)"
set "RC=%ERRORLEVEL%"

popd
if not "%RC%"=="0" (
    echo Falha ao gerar o arquivo.
    exit /b %RC%
)
echo Arquivo gerado com sucesso.
endlocal
