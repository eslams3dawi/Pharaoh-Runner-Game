using UnityEngine;
using UnityEngine.InputSystem;

public partial class EndlessRunnerGame
{
    const string BestKey = "PharaohEnhancedBest";
    const float TopSpeed = 13f;
    int wave;
    float shield, magnet;
    bool airborne;
    int lastWidth, lastHeight;
    float Speed => Mathf.Min(TopSpeed, initialSpeed + elapsedTime * .12f + Mathf.Min(1f, score * speedPerScore));

    // Retry and the main menu both discard every transient item and timed effect.
    void ResetRun()
    {
        paused = false; Time.timeScale = 1; AudioListener.pause = false;
        results.SetActive(false); pauseScreen.SetActive(false);
        foreach (var obj in movingObjects) if (obj) Destroy(obj);
        movingObjects.Clear();
        for (int i = 0; i < motes.Length; i++) { life[i] = 0; motes[i].enabled = false; }
        bubble.enabled = false; shield = magnet = score = elapsedTime = nextDust = frameTimer = 0;
        coins = wave = 0; spawnTimer = .6f; airborne = false;
        playerBody.position = playerStartPosition;
        SnapPlayerToBridge(); jumpsRemaining = maxJumpCount;
    }

    public void StartRun()
    {
        ResetRun(); playing = true;
        home.SetActive(false); guideScreen.SetActive(false); playHud.SetActive(true);
        musicSource.Stop(); PlayGameMusic(); RefreshHud();
    }

    // Use scaled simulation time so the HUD and relic countdowns freeze on pause.
    void RefreshHud()
    {
        int t = (int)elapsedTime;
        tally.text = $"{(int)score:D6}   x{(score >= scoreForDoubleMultiplier ? 2 : 1)}     •     {coins} GOLD     •     {t / 60:00}:{t % 60:00}";
        powers.text = (shield > 0 ? $"SHIELD {Mathf.CeilToInt(shield)}s" : "JUMPS " + jumpsRemaining)
            + "     /     " + (magnet > 0 ? $"MAGNET {Mathf.CeilToInt(magnet)}s" : $"SPEED {Speed:0.0}");
    }

    void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight)
        {
            lastWidth = Screen.width; lastHeight = Screen.height; FitCamera();
        }
#if RUNNER_SMOKE
        Keyboard k=null;
#else
        var k = Keyboard.current;
#endif
        if (k != null)
        {
            if (k.mKey.wasPressedThisFrame) ToggleSound();
            if (k.escapeKey.wasPressedThisFrame && guideScreen.activeSelf) GoHome();
            else if (k.pKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) TogglePause();
            if (!playing && !guideScreen.activeSelf && (k.enterKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame)) StartRun();
        }
        if (paused || results.activeSelf) return;
        float dt = Time.deltaTime;
        if (!playing) { Animate(dt, 4, true); return; }
        elapsedTime += dt;
        shield = Mathf.Max(0, shield - dt); magnet = Mathf.Max(0, magnet - dt);
        score += dt * (score >= scoreForDoubleMultiplier ? 20 : 10);
        bool grounded = IsPlayerGrounded() && Mathf.Abs(playerBody.linearVelocity.y) < .15f;
        if (grounded)
        {
            if (airborne) Burst(new Vector3(playerBody.position.x, GetBridgeSurfaceY()), 5, Cream, .15f);
            airborne = false; jumpsRemaining = maxJumpCount;
        }
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) TryJump();
        Animate(dt, Speed, !airborne);
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            SpawnWave();
            // Keep a minimum time gap even at maximum speed.
            spawnTimer = Mathf.Lerp(Random.Range(obstacleSpawnInterval.x, obstacleSpawnInterval.y), Random.Range(1.23f, 1.65f), elapsedTime / 55);
        }
        Scroll(Speed);
        RefreshHud();
    }

    void TryJump()
    {
        if (jumpsRemaining <= 0 || paused || !playing) return;
        airborne = true; jumpsRemaining--;
        playerBody.linearVelocity = Vector2.up * jumpVelocity;
        if (jumpSound) audioSource.PlayOneShot(jumpSound);
        Burst(playerRenderer.transform.position + Vector3.down * .65f, 7, jumpsRemaining == 0 ? Mint : Gold, .22f);
    }

    void SpawnWave()
    {
        wave++;
        int kind = wave <= 3 ? wave - 1 : Random.Range(0, 3);
        var obj = Instantiate(obstaclePrefab, obstacleRoot);
        obj.name = "Hazard";
        var sr = obj.GetComponent<SpriteRenderer>();
        var box = obj.GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        if (kind == 0) obj.transform.localScale = Vector3.one * .70f;
        else
        {
            sr.sprite = kind == 1 ? spikes : idol;
            obj.transform.localScale = kind == 1 ? new Vector3(1.6f, .9f, 1) : new Vector3(1.12f, 1.48f, 1);
            box.size = new Vector2(kind == 1 ? .85f : .46f, .82f);
        }
        obj.transform.position = new Vector3(obstacleSpawnX, GetBridgeSurfaceY() + sr.bounds.extents.y + obstacleSpawnHeight, 0);
        movingObjects.Add(obj);
        SpawnCoins();
        // Give the player a shield before the first obstacle, then alternate.
        if (wave % 3 == 1) SpawnRelic(wave % 6 == 1);
    }

    void SpawnRelic(bool protect)
    {
        var item = Instantiate(coinPrefab, coinRoot);
        item.name = protect ? "Shield" : "Magnet";
        item.GetComponent<SpriteRenderer>().sprite = protect ? shieldIcon : magnetIcon;
        item.transform.position = new Vector3(obstacleSpawnX - 5, GetBridgeSurfaceY() + .67f, 0);
        item.transform.localScale = Vector3.one * .94f;
        movingObjects.Add(item);
    }

    public void CollectCoin(GameObject coin)
    {
        if (!playing || paused || !movingObjects.Remove(coin)) return;
        if (coin.name == "Shield") shield = 9;
        else if (coin.name == "Magnet") magnet = 7;
        else { coins++; score += 5; }
        Burst(coin.transform.position, 9, coin.name == "Shield" ? Mint : Gold, .23f);
        if (coinSound) audioSource.PlayOneShot(coinSound);
        Destroy(coin);
    }

    public void Hit(GameObject obstacle)
    {
        if (!playing || paused || !movingObjects.Contains(obstacle)) return;
        if (shield <= 0) { EndGame(); return; }
        shield = 0; bubble.enabled = false;
        Burst(obstacle.transform.position, 20, Mint, .33f);
        movingObjects.Remove(obstacle); Destroy(obstacle);
        if (hitSound) audioSource.PlayOneShot(hitSound, .4f);
    }

    public void EndGame()
    {
        if (!playing) return;
        playing = false;
        if (hitSound) audioSource.PlayOneShot(hitSound);
        musicSource.Stop();
        if (gameOverMusic) { musicSource.clip = gameOverMusic; musicSource.loop = true; musicSource.Play(); }
        int final = (int)score;
        bool improved = final > best;
        if (improved)
        {
            best = final;
#if !RUNNER_SMOKE
            PlayerPrefs.SetInt(BestKey, best); PlayerPrefs.Save();
#endif
        }
        total.text = "SCORE    " + final;
        stats.text = $"{coins} GOLD    /    {(int)elapsedTime}s    /    BEST {best}";
        medal.text = improved ? "NEW PERSONAL BEST" : coins >= 10 ? "GOLD COLLECTOR" : "R   TO RETRY";
        results.SetActive(true); playHud.SetActive(false);
        Time.timeScale = 0;
    }
}
