using UnityEngine;

namespace PhysioClinicalAdvice
{
    /// <summary>
    /// Persistent driver: keeps the top-right HUD alive across scene changes. The HUD canvas is
    /// marked DontDestroyOnLoad, but if the game ever tears it down this recreates it.
    /// </summary>
    internal sealed class AdviceHudDriver : MonoBehaviour
    {
        private float _timer;

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer < 1.0f) return;
            _timer = 0f;
            CornerHud.Ensure();
        }
    }
}
