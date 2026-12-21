using UnityEngine;

// Handles the player's collision with reusable obstacle prefabs.
public class RunnerPlayerEvents : MonoBehaviour
{
    [SerializeField] EndlessRunnerGame game;

    public void SetGame(EndlessRunnerGame owner) { game = owner; }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (game && other.gameObject.name == "Hazard")
            game.Hit(other.gameObject);
    }
}
