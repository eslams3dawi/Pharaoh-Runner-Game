using UnityEngine;

public partial class EndlessRunnerGame
{
    Sprite shieldIcon, magnetIcon, spikes, idol, spark;
    SpriteRenderer bubble;
    Transform panorama;
    Vector3 restScale, restOffset;
    float phase, nextDust;
    readonly SpriteRenderer[] motes = new SpriteRenderer[48];
    readonly float[] life = new float[48];
    readonly Vector3[] drift = new Vector3[48];
    int cursor;

    SpriteRenderer Decoration(string id, Sprite art, int order)
    {
        var r = new GameObject(id).AddComponent<SpriteRenderer>();
        r.transform.SetParent(environmentRoot, false);
        r.sprite = art; r.sortingOrder = order;
        return r;
    }

    void PrepareArt()
    {
        shieldIcon = RunnerArt.Pixels(RunnerArt.Shield);
        magnetIcon = RunnerArt.Pixels(RunnerArt.Magnet);
        spikes = RunnerArt.Pixels(RunnerArt.Spikes);
        idol = RunnerArt.Pixels(RunnerArt.Idol);
        spark = RunnerArt.Pixels(RunnerArt.Star);
        bubble = Decoration("Shield", RunnerArt.Aura(), 10);
        bubble.transform.localScale = Vector3.one * 2.14f;
        bubble.enabled = false;
        panorama = Decoration("Nile sunset", RunnerArt.Nile(), -12).transform;
        panorama.localScale = new Vector3(1.14f, 1, 1);
        foreach (var palm in sceneryPalms)
        {
            palm.localScale = Vector3.one * .74f;
            palm.position += Vector3.down * .6f;
            palm.GetComponent<SpriteRenderer>().color = new Color(.45f, .34f, .63f, .63f);
        }
        for (int i = 0; i < motes.Length; i++)
        {
            motes[i] = Decoration("Dust & sparks", spark, 12);
            motes[i].enabled = false;
        }
        restScale = playerRenderer.transform.localScale * 1.13f;
        restOffset = playerRenderer.transform.localPosition + Vector3.up * .23f;
        playerRenderer.sprite = runFrames[0];
        playerBody.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        playerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Camera.main.aspect = 16f / 9;
        FitCamera();
    }
    void FitCamera()
    {
        float ratio = Screen.width / (float)Screen.height * 9 / 16;
        Camera.main.rect = ratio > 1 ? new Rect((1 - 1 / ratio) / 2, 0, 1 / ratio, 1) : new Rect(0, (1 - ratio) / 2, 1, ratio);
    }
    void Burst(Vector3 point, int amount, Color color, float size)
    {
        for (int k = 0; k < amount; k++)
        {
            int i = cursor++ % motes.Length;
            var r = motes[i]; r.enabled = true;
            r.transform.position = point; r.color = color;
            r.transform.localScale = Vector3.one * size;
            drift[i] = new Vector3(Random.Range(-3f, amount == 1 ? -1f : 3f), Random.Range(.6f, 3f), 0);
            life[i] = .33f;
        }
    }
    void Animate(float dt, float speed, bool grounded)
    {
        phase += dt * speed;
        panorama.position = Vector3.right * Mathf.Sin(phase * mountainParallax * .22f) * 1.12f;
        frameTimer += dt;
        var visual = playerRenderer.transform;
        float vy = playerBody.linearVelocity.y;
        playerRenderer.sprite = grounded ? runFrames[(int)(phase * 1.75f) % runFrames.Length] : jumpFrame;
        visual.localRotation = Quaternion.Euler(0, 0, grounded ? 0 : Mathf.Clamp(vy * 1.15f, -12, 12));
        float stretch = grounded ? Mathf.Sin(phase * 10) * .02f : Mathf.Abs(vy) * .009f;
        visual.localScale = Vector3.Scale(restScale, new Vector3(1 - stretch, 1 + stretch, 1));
        visual.localPosition = restOffset + Vector3.up * (stretch * 2);
        bubble.enabled = shield > 0;
        bubble.transform.position = visual.position;
        bubble.color = new Color(.2f, 1, 1, shield > 2 ? .85f : .55f + .35f * Mathf.Sin(phase * 2));
        if (playing && grounded && frameTimer >= nextDust)
        {
            nextDust = frameTimer + .065f;
            Burst(new Vector3(playerBody.position.x - .35f, GetBridgeSurfaceY() + .08f), 1, Cream, .14f);
        }
        for (int i = 0; i < motes.Length; i++)
        {
            if (life[i] <= 0) continue;
            life[i] -= dt;
            var r = motes[i]; r.transform.position += drift[i] * dt;
            Color c = r.color; c.a = Mathf.Clamp01(life[i] * 3); r.color = c;
            r.enabled = life[i] > 0;
        }
    }
}
