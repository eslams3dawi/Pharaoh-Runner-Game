using UnityEngine;
using System.IO;

// Small indexed sprites keep the same sharp edges at every camera scale.
static class RunnerArt
{
    public static Sprite Nile()
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, "Pharaoh", "Nile.png")));
        t.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f, t.height / 10f);
    }

    public static Sprite Pixels(string rows)
    {
        var grid = rows.Split('/');
        int n = grid.Length;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        Color32[] colors = { new Color32(0,0,0,0), new Color32(29,13,55,255),
            new Color32(255,183,50,255),new Color32(255,251,185,255),
            new Color32(18,116,156,255),new Color32(75,255,237,255),
            new Color32(195,43,71,255),new Color32(255,110,62,255) };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                t.SetPixel(x, n - y - 1, colors[x < grid[y].Length ? grid[y][x] - '0' : 0]);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, n, 0, SpriteMeshType.FullRect);
    }
    public const string Shield = "0000011100000/0001133311000/0113355533110/1355554444531/1355533444531/1355533444531/0155533444510/0155533444510/0015544445100/0015544445100/0001554451000/0000115110000/0000011100000";
    public const string Magnet = "0111100011110/1333310133331/1333310133331/1444410144441/1777610177661/1777610177661/1777610177661/1777611177661/0177777776610/0177777766610/0017666666100/0001111111000/0";
    public const string Spikes = "0000001000000/0000013100000/0000013100000/0010013100100/0131013211310/0131013211321/0131133211321/0132137211721/0132177211721/1776177611761/1222222222221/1646464646461/1111111111111";
    public const string Idol = "0000001000000/0000013100000/0000133210000/0001337721000/0001222221000/0001466641000/0001633361000/0001462641000/0001466641000/0001422241000/0013333322100/0012444442100/0112222222110";
    public const string Star = "00300/00300/33333/00300/00300";
    public static Sprite Aura()
    {
        var t = new Texture2D(96, 96, TextureFormat.RGBA32, false);
        for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(47.5f, 47.5f)) / 47;
            t.SetPixel(x, y, new Color(1, 1, 1, d > 1 ? 0 : d > .95f ? 1 : .08f + .42f * Mathf.Pow(d, 6)));
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 96, 96), Vector2.one * .5f, 96);
    }
}
