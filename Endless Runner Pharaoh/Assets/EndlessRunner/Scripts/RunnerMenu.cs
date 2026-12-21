using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public partial class EndlessRunnerGame
{
    GameObject home, results, pauseScreen, playHud;
    Text record, total, stats, tally, powers, soundCaption, medal, help;
    Font display;
    static readonly Color Ink = new Color32(26, 12, 50, 242), Gold = new Color32(255, 194, 64, 255),
        Mint = new Color32(109, 255, 230, 255), Cream = new Color32(255, 245, 204, 255);

    GameObject Layer(string id)
    {
        var root = new GameObject(id, typeof(RectTransform));
        root.transform.SetParent(gameCanvas.transform, false);
        return root;
    }

    Image Box(Transform p, float x, float y, float w, float h, Color c)
    {
        var go = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(p, false);
        var im = go.GetComponent<Image>();
        im.rectTransform.sizeDelta = new Vector2(w, h);
        im.rectTransform.anchoredPosition = new Vector2(x, y);
        im.color = c; im.raycastTarget = false;
        return im;
    }

    Text Label(Transform p, string caption, int size, float x, float y, float w, Color color, bool serif = false)
    {
        Vector2 mid = new Vector2(x, y), half = new Vector2(w * .5f, size * .85f);
        var t = MakeText(p, "Caption", caption, size, Vector2.one * .5f, mid - half, mid + half);
        if (serif && display) t.font = display;
        t.fontStyle = FontStyle.Bold; t.color = color; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return t;
    }

    Text ActionButton(Transform p, string title, float x, float y, float w, UnityAction action, bool primary = false)
    {
        float h = primary ? 84 : 62;
        Box(p, x, y - 5, w + 6, h + 8, Ink);
        Box(p, x, y, w + 4, h + 4, primary ? Cream : Gold);
        var im = Box(p, x, y, w, h, primary ? Gold : Ink);
        im.raycastTarget = true;
        var b = im.gameObject.AddComponent<Button>(); b.targetGraphic = im;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(action);
        return Label(im.transform, title, primary ? 34 : 24, 0, 0, w, primary ? Ink : Cream);
    }

    void Card(Transform p, string heading)
    {
        Box(p, 0, 0, 3200, 1800, new Color(.05f, .01f, .15f, .48f));
        Box(p, 0, 0, 694, 530, Gold); Box(p, 0, 0, 686, 522, Ink);
        Box(p, 0, 119, 554, 2, Gold);
        Label(p, heading, 58, 0, 185, 670, Gold, true);
    }

    void CreateMenus()
    {
        foreach (Transform t in gameCanvas.transform) t.gameObject.SetActive(false);
        var scaler = gameCanvas.GetComponent<CanvasScaler>();
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        display = Font.CreateDynamicFontFromOSFont("Georgia", 100);
        home = Layer("Pharaoh Runner"); var p = home.transform;
        Label(p, "PHARAOH", 126, 0, 292, 1200, Ink, true);
        Label(p, "PHARAOH", 126, 0, 300, 1200, Gold, true);
        Label(p, "R  U  N  N  E  R", 54, 0, 192, 620, Ink, true);
        Label(p, "R  U  N  N  E  R", 54, 0, 197, 620, Cream, true);
        foreach (int sign in new[] { -1, 1 })
        {
            Box(p, sign * 306, 193, 134, 4, Gold);
            Box(p, sign * 383, 193, 16, 16, Gold).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        Box(p, 0, 91, 326, 52, Ink);
        record = Label(p, "", 26, 0, 91, 322, Cream);
        ActionButton(p, "PLAY", 0, -14, 310, StartRun, true);
        ActionButton(p, "HOW TO PLAY", 0, -116, 268, ShowHelp);
        ActionButton(p, "EXIT", -694, 385, 144, () => Application.Quit());
        Box(p, 0, -388, 960, 60, Ink);
        Label(p, "SPACE   /   UP    Jump twice      •      P    Pause      •      M    Sound", 27, 0, -388, 942, Cream);
        playHud = Layer("Run"); p = playHud.transform;
        Box(p, -443, 380, 632, 86, Ink); Box(p, -443, 336, 632, 4, Gold);
        tally = Label(p, "", 30, -443, 380, 626, Gold);
        Box(p, 150, 380, 504, 86, Ink); Box(p, 150, 336, 504, 4, Mint);
        powers = Label(p, "", 25, 150, 380, 500, Mint);
        ActionButton(p, "II", 490, 381, 92, TogglePause);
        results = Layer("Results"); p = results.transform;
        Card(p, "RUN OVER");
        total = Label(p, "", 48, 0, 63, 640, Cream);
        stats = Label(p, "", 28, 0, 0, 640, Gold);
        medal = Label(p, "", 26, 0, -56, 640, Mint);
        ActionButton(p, "RETRY", -134, -163, 260, StartRun, true);
        ActionButton(p, "MENU", 156, -163, 232, GoHome);
        pauseScreen = Layer("Pause"); p = pauseScreen.transform;
        Card(p, "PAUSED");
        help = Label(p, "", 25, 0, 13, 662, Cream);
        help.verticalOverflow = VerticalWrapMode.Overflow;
        ActionButton(p, "RESUME", -134, -163, 260, TogglePause, true);
        ActionButton(p, "MENU", 156, -163, 232, GoHome);
        var guide = Layer("Guide"); p = guide.transform;
        Card(p, "HOW TO PLAY");
        Label(p, "SPACE / UP    Jump again in midair", 28, 0, 72, 660, Cream);
        Label(p, "Coins +5     •     Score 100 unlocks 2x time points", 24, 0, 21, 665, Gold);
        Box(p, -238, -42, 46, 46, Color.white).sprite = shieldIcon;
        Label(p, "Shield absorbs one hit for up to 9s", 25, 25, -42, 560, Mint);
        Box(p, -238, -99, 46, 46, Color.white).sprite = magnetIcon;
        Label(p, "Magnet pulls coins for 7s", 25, 25, -99, 560, Cream);
        ActionButton(p, "BACK", 0, -187, 224, GoHome);
        guideScreen = guide;
        soundCaption = ActionButton(gameCanvas.transform, "", 661, 381, 208, ToggleSound);
        muted = PlayerPrefs.GetInt("NileMute", 0) == 1;
        ApplySound();
        GoHome();
    }
    GameObject guideScreen;
    bool muted, paused;
    void ShowHelp() { home.SetActive(false); guideScreen.SetActive(true); }
    void ApplySound()
    {
        AudioListener.volume = muted ? 0 : 1;
        soundCaption.text = muted ? "SOUND OFF" : "SOUND ON";
    }
    void ToggleSound()
    {
        muted = !muted; ApplySound();
        PlayerPrefs.SetInt("NileMute", muted ? 1 : 0); PlayerPrefs.Save();
    }
    void GoHome()
    {
        ResetRun();
        playing = false; home.SetActive(true); guideScreen.SetActive(false);
        playHud.SetActive(false);
        record.text = "BEST     " + best.ToString("D6");
        musicSource.Stop();
    }
    void TogglePause()
    {
        if (!playing) return;
        paused = !paused; Time.timeScale = paused ? 0 : 1;
        pauseScreen.SetActive(paused); playHud.SetActive(!paused);
        help.text = "SCORE   " + (int)score + "       COINS   " + coins + "\n\nSPACE / UP    Double jump        P    Resume";
        AudioListener.pause = paused;
    }
    void OnApplicationFocus(bool focus)
    {
#if !RUNNER_SMOKE
        if (!focus && playing && !paused) TogglePause();
#endif
    }
}
