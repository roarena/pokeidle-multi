using System.Globalization;

namespace PokeIdleMulti;

/// <summary>
/// UI text. The language follows the Windows display language: Portuguese (any region) → PT-BR,
/// anything else → EN-US. POKEIDLE_MULTI_LANG=pt|en overrides it (for testing).
/// </summary>
internal static class S
{
    public static readonly bool Pt = DetectPortuguese();

    private static bool DetectPortuguese()
    {
        var forced = Environment.GetEnvironmentVariable("POKEIDLE_MULTI_LANG");
        if (!string.IsNullOrEmpty(forced)) return forced.StartsWith("pt", StringComparison.OrdinalIgnoreCase);
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
    }

    private static string T(string en, string pt) => Pt ? pt : en;

    // ----- top bar -----
    public static string Slots => T("Slots", "Slots");
    public static string ShowSlots(int n) => n == 1 ? T("Show 1 slot", "Mostrar 1 slot") : T($"Show {n} slots", $"Mostrar {n} slots");
    public static string ReloadAll => T("Reload all", "Recarregar tudo");
    public static string ReloadAllTip => T("Reload every slot", "Recarregar todos os slots");
    public static string ResetLayout => T("Reset layout", "Redefinir layout");
    public static string ResetLayoutTip => T("Put slots back in order and make them equal size",
                                             "Volta os slots para a ordem original, todos do mesmo tamanho");
    public static string ThemeTip => T("Theme", "Tema");
    public static string ThemeButton(string mode) => T($"Theme: {ThemeName(mode)}", $"Tema: {ThemeName(mode)}");
    public static string ThemeName(string mode) => mode switch
    {
        "Light" => T("Light", "Claro"),
        "Dark" => T("Dark", "Escuro"),
        _ => T("System", "Sistema"),
    };
    public static string Rules => T("Max 4 accounts · display only", "Máx. 4 contas · só exibe o jogo");
    public static string RulesTip => T(
        "PokeIdle rules: at most 4 accounts per person and 4 connected at once per network.\n" +
        "More than 4 accounts on one device counts as multi-accounting (permanent ban).\n" +
        "This app only shows the game; it never plays or clicks for you.",
        "Regras do PokeIdle: no máximo 4 contas por pessoa e 4 conectadas ao mesmo tempo por rede.\n" +
        "Mais de 4 contas no mesmo dispositivo conta como multi-conta (banimento permanente).\n" +
        "Este app só exibe o jogo; ele nunca joga nem clica por você.");
    public static string AlreadyRunning => T("PokeIdle Multi is already running.", "O PokeIdle Multi já está aberto.");

    // ----- slot header -----
    public static string SlotName(int i) => $"Slot {i + 1}";
    public static string DragTip => T("Drag onto another slot to swap places", "Arraste sobre outro slot para trocar de lugar");
    public static string LoginTip => T("Whether this slot has a saved PokeIdle login (it survives restarts).",
                                       "Mostra se este slot tem um login do PokeIdle salvo (continua após reiniciar).");
    public static string NotLoggedIn => T("Not logged in", "Não conectado");
    public static string ZoomTip => T("Zoom (Ctrl+mouse wheel also works). Click to reset to 100%.",
                                      "Zoom (Ctrl+roda do mouse também funciona). Clique para voltar a 100%.");
    public static string More => T("More", "Mais");
    public static string HomeTip => T("Back to the game page", "Voltar para a página do jogo");
    public static string ReloadTip => T("Reload this slot", "Recarregar este slot");
    public static string ZoomIn => T("Zoom in", "Aumentar zoom");
    public static string ZoomOut => T("Zoom out", "Diminuir zoom");
    public static string SwapWith(int i, string nick) =>
        T($"Swap with Slot {i + 1}", $"Trocar com o Slot {i + 1}") + (nick.Length > 0 ? $" ({nick})" : "");
    public static string ResetZoom => T("Reset zoom to 100%", "Voltar zoom para 100%");
    public static string DevTools => T("Developer tools", "Ferramentas de desenvolvedor");

    // ----- slot status -----
    public static string Starting => T("Starting…", "Iniciando…");
    public static string Loading => T("Loading…", "Carregando…");
    public static string LoadFailed(object status) => T($"Load failed ({status})", $"Falha ao carregar ({status})");
    public static string FailedToStart(string msg) => T("Failed to start: ", "Falha ao iniciar: ") + msg;
    public static string BrowserRestarting => T("Browser exited, restarting…", "O navegador fechou, reiniciando…");
    public static string PageReloading => T("Page crashed, reloading…", "A página travou, recarregando…");
    public static string WebView2Missing => T("WebView2 Runtime missing", "WebView2 Runtime ausente");
    public static string WebView2MissingText => T(
        "The Microsoft Edge WebView2 Runtime is not installed.\n\n" +
        "It ships with Windows 11; if it was removed, install it from\n" +
        "https://developer.microsoft.com/microsoft-edge/webview2/",
        "O Microsoft Edge WebView2 Runtime não está instalado.\n\n" +
        "Ele vem com o Windows 11; se foi removido, instale-o em\n" +
        "https://developer.microsoft.com/microsoft-edge/webview2/");
}
