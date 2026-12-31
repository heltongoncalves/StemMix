using System;
using System.Diagnostics;
using System.IO;

namespace StemMixDependenciesInstaller;

internal static class Program
{
    private static int missingCount;

    private static int Main(string[] args)
    {
        Console.WriteLine("========================================");
        Console.WriteLine("StemMix - Instalador de dependencias");
        Console.WriteLine("========================================");
        Console.WriteLine();

        Console.WriteLine("Verificando dependencias necessarias:");
        Console.WriteLine("------------------------------------");

        Check("dotnet", ".NET 10 SDK");
        Check("conda", "Miniforge / Conda");
        Check("yt-dlp", "yt-dlp");
        Check("ffmpeg", "ffmpeg");

        Console.WriteLine();

        if (missingCount == 0)
        {
            Console.WriteLine("Todas as dependencias estao instaladas.");
            Console.WriteLine();
            Pause();
            return 0;
        }

        Console.WriteLine($"Foram encontradas {missingCount} dependencia(s) faltando.");
        Console.Write("Deseja tentar instalar automaticamente as que faltam? (S/N) ");
        var response = Console.ReadLine();
        if (!string.Equals(response, "S", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Instalacao cancelada pelo usuario.");
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine("Iniciando instalacoes automaticas...");
        Console.WriteLine("------------------------------------");

        EnsureDotnet();
        EnsureConda();
        EnsureYtDlp();
        EnsureFfmpeg();

        Console.WriteLine();
        Console.WriteLine("Verificacao apos instalacao:");
        Console.WriteLine("----------------------------");
        missingCount = 0;
        Check("dotnet", ".NET 10 SDK");
        Check("conda", "Miniforge / Conda");
        Check("yt-dlp", "yt-dlp");
        Check("ffmpeg", "ffmpeg");

        Console.WriteLine();

        if (missingCount == 0)
        {
            Console.WriteLine("Todas as dependencias estao instaladas.");
            Console.WriteLine();
            Pause();
            return 0;
        }

        Console.WriteLine($"Ainda faltam {missingCount} dependencia(s). Instale manualmente e rode este programa novamente.");
        Console.WriteLine();
        Pause();
        return 1;
    }

    private static void Check(string tool, string name)
    {
        if (ToolAvailable(tool))
        {
            Console.WriteLine($"[OK] {name} ({tool}) encontrado.");
        }
        else
        {
            Console.WriteLine($"[FALTANDO] {name} ({tool}) nao encontrado no PATH.");
            missingCount++;
        }
    }

    private static bool ToolAvailable(string toolName)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = toolName,
                Arguments = "--version",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(psi);
            return process is not null && process.WaitForExit(5000);
        }
        catch
        {
            return false;
        }
    }

    private static void EnsureDotnet()
    {
        if (ToolAvailable("dotnet"))
        {
            Console.WriteLine("[OK] .NET 10 SDK ja esta instalado.");
            return;
        }

        Console.WriteLine("[.] .NET 10 SDK nao encontrado.");
        Console.WriteLine("Baixe e instale manualmente em: https://dotnet.microsoft.com/download/dotnet/10.0");
        Console.WriteLine("Apos instalar, rode este programa novamente.");
        Console.WriteLine();
    }

    private static void EnsureConda()
    {
        if (ToolAvailable("conda"))
        {
            Console.WriteLine("[OK] Miniforge/Conda ja esta instalado.");
            return;
        }

        Console.WriteLine("[.] Miniforge/Conda nao encontrado.");
        Console.WriteLine("Baixe o instalador em: https://github.com/conda-forge/miniforge/releases");
        Console.WriteLine("Execute o instalador e rode este programa novamente.");
        Console.WriteLine();
    }

    private static void EnsureYtDlp()
    {
        if (ToolAvailable("yt-dlp"))
        {
            Console.WriteLine("[OK] yt-dlp ja esta instalado.");
            return;
        }

        Console.WriteLine("[.] yt-dlp nao encontrado. Tentando instalar via winget...");
        var success = RunWinget("yt-dlp");
        if (success)
        {
            Console.WriteLine("    yt-dlp instalado.");
        }
        else
        {
            Console.WriteLine("    Falha ao instalar yt-dlp via winget.");
            Console.WriteLine("    Instale manualmente: https://github.com/yt-dlp/yt-dlp/releases");
        }
    }

    private static void EnsureFfmpeg()
    {
        if (ToolAvailable("ffmpeg"))
        {
            Console.WriteLine("[OK] ffmpeg ja esta instalado.");
            return;
        }

        Console.WriteLine("[.] ffmpeg nao encontrado. Tentando instalar via winget...");
        var success = RunWinget("ffmpeg");
        if (success)
        {
            Console.WriteLine("    ffmpeg instalado.");
        }
        else
        {
            Console.WriteLine("    Falha ao instalar ffmpeg via winget.");
            Console.WriteLine("    Instale manualmente: https://ffmpeg.org/download.html");
        }
    }

    private static bool RunWinget(string package)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "winget",
                Arguments = $"install {package} --accept-package-agreements --accept-source-agreements",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(psi);
            if (process is null)
            {
                return false;
            }

            process.WaitForExit(120000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static void Pause()
    {
        Console.Write("Pressione qualquer tecla para sair...");
        Console.ReadKey(true);
        Console.WriteLine();
    }
}
