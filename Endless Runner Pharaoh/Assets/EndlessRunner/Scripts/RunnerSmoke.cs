#if RUNNER_SMOKE
using UnityEngine;
using System.Collections;

// Runs in the Windows player with the real scene and physics. No scores saved.
public partial class EndlessRunnerGame
{
    void Check(bool ok,string test){
        if(ok) Debug.Log("PASS "+test);
        else Debug.LogError("FAIL "+test);
    }
    IEnumerator Smoke()
    {
        Application.runInBackground=true;
        Random.InitState(73);
        gameCanvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().enabled=false;
        yield return new WaitForSecondsRealtime(.9f);
        ScreenCapture.CaptureScreenshot("home.png");
        yield return new WaitForSecondsRealtime(.3f);
        StartRun();
        TryJump(); yield return new WaitForSecondsRealtime(.18f);
        TryJump(); yield return new WaitForSecondsRealtime(.13f);
        float before=playerBody.linearVelocity.y; TryJump();
        Check(jumpsRemaining==0 && playerBody.linearVelocity.y==before && playerBody.position.y>0,"Double jump and third press");
        TogglePause();
        float frozen=elapsedTime;
        yield return new WaitForSecondsRealtime(.3f);
        Check(elapsedTime==frozen && paused,"Pause");
        ScreenCapture.CaptureScreenshot("pause.png");
        yield return new WaitForSecondsRealtime(.25f);
        TogglePause();
        float deadline=Time.realtimeSinceStartup+4;
        while(shield<=0 && Time.realtimeSinceStartup<deadline) yield return null;
        yield return new WaitForSecondsRealtime(.14f);
        Check(shield>0 && jumpsRemaining==2,"Shield and landing");
        ScreenCapture.CaptureScreenshot("play.png");
        deadline=Time.realtimeSinceStartup+2;
        while(shield>0 && Time.realtimeSinceStartup<deadline) yield return null;
        Check(playing && shield<=0,"Shield consumed on impact");
        deadline=Time.realtimeSinceStartup+4;
        while(playing && Time.realtimeSinceStartup<deadline) yield return null;
        Check(!playing && results.activeSelf,"Fatal hit");
        ScreenCapture.CaptureScreenshot("end.png");
        yield return new WaitForSecondsRealtime(.4f);
        StartRun();
        Check(playing && score==0 && shield==0 && coins==0 && movingObjects.Count==0,"Retry");
        SpawnRelic(false); movingObjects[0].transform.position=playerBody.position;
        SpawnCoins();
        movingObjects[1].transform.position=playerBody.position+new Vector2(3,2);
        yield return new WaitForSecondsRealtime(.4f);
        Check(magnet>0 && coins>0 && score>=5,"Magnet and coin bonus");
        elapsedTime=95; Check(Speed==TopSpeed,"Speed cap");
        GoHome(); ShowHelp();
        ScreenCapture.CaptureScreenshot("guide.png");
        yield return new WaitForSecondsRealtime(.35f);
        GoHome(); Check(!playing && home.activeSelf && magnet==0,"Menu");
        Debug.Log("SMOKE COMPLETE");
        Application.Quit();
    }
}
#endif
