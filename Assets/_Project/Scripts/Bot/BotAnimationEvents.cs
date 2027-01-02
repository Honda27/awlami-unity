using UnityEngine;

public class BotAnimationEvents : MonoBehaviour
{
    private void OnFootstep(AnimationEvent animationEvent)
    {
        Awlamy.Feel.FootstepAudio.PlayAt(transform);   // 2027-01-02
    }
    private void OnLand(AnimationEvent animationEvent) { }
}