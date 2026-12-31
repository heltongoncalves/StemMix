using System.Text.Json;

namespace StemMix;

internal static class WindowLayout
{
    private sealed record Item(int X, int Y, int Width, int Height);

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "StemMix", "windows.json");

    // chave = parte do titulo da janela; valor = texto do botao que a abre
    private static readonly (string Title, string Button)[] Windows =
        { ("Equalizer", "EQ"), ("Stems", "STEMS"), ("Acorde", "AC") };

    public static void Attach(Form main)
    {
        main.Shown += (_, _) => Restore(main);
        main.FormClosing += (_, e) => { if (!e.Cancel) Save(main); };
    }

    private static Form? Find(Form main, string title) =>
        Application.OpenForms.Cast<Form>().FirstOrDefault(f =>
            f != main && f.Visible && f.Text.Contains(title, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<Button> Buttons(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is Button button) yield return button;
            foreach (var inner in Buttons(child)) yield return inner;
        }
    }

    private static void Save(Form main)
    {
        var bounds = main.WindowState == FormWindowState.Normal ? main.Bounds : main.RestoreBounds;
        var data = new Dictionary<string, Item>
            { ["Main"] = new(bounds.X, bounds.Y, bounds.Width, bounds.Height) };

        foreach (var (title, _) in Windows)
            if (Find(main, title) is { } w)
                data[title] = new(w.Left, w.Top, w.Width, w.Height);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(data));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Write($"Falha ao salvar janelas: {ex.Message}");
        }
    }

    private static void Restore(Form main)
    {
        Dictionary<string, Item>? data;
        try
        {
            if (!File.Exists(FilePath)) return;
            data = JsonSerializer.Deserialize<Dictionary<string, Item>>(File.ReadAllText(FilePath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            AppLog.Write($"Falha ao carregar janelas: {ex.Message}");
            return;
        }
        if (data is null) return;

        if (data.TryGetValue("Main", out var m)) Place(main, m);

        foreach (var (title, text) in Windows)
            if (data.ContainsKey(title) && Find(main, title) is null)
                Buttons(main).LastOrDefault(b => b.Text == text && b.Width > 0)?.PerformClick();

        // Aguarda as janelas receberem a barra de titulo antes de posicionar
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) =>
        {
            timer.Dispose();
            foreach (var (title, _) in Windows)
                if (data.TryGetValue(title, out var item) && Find(main, title) is { } w)
                    Place(w, item);
        };
        timer.Start();
    }

    private static void Place(Form form, Item item)
    {
        var bounds = new Rectangle(item.X, item.Y, item.Width, item.Height);
        // Ignora posicoes de um monitor que nao esta mais conectado
        if (Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(bounds)))
            form.Bounds = bounds;
    }
}
