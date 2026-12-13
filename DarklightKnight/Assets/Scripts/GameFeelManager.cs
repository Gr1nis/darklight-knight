using System.Collections;
using UnityEngine;

namespace DarklightKnight
{
    public class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        private Coroutine _hitStopRoutine;
        private bool _hitStopActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDisable()
        {
            CancelHitStop();
        }

        private void OnDestroy()
        {
            CancelHitStop();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void CancelHitStop()
        {
            if (_hitStopRoutine != null)
            {
                StopCoroutine(_hitStopRoutine);
                _hitStopRoutine = null;
            }
            if (_hitStopActive)
            {
                _hitStopActive = false;
                Time.timeScale = ModalManager.IsTimePaused ? 0f : 1f;
            }
        }

        public void TriggerHitStop(float duration = 0.028f)
        {
            if (_hitStopRoutine != null || duration <= 0f || !gameObject.activeInHierarchy)
            {
                return;
            }
            if (ModalManager.IsTimePaused || Time.timeScale <= 0.01f)
            {
                return;
            }

            _hitStopRoutine = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            _hitStopActive = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            _hitStopActive = false;
            _hitStopRoutine = null;
            Time.timeScale = ModalManager.IsTimePaused ? 0f : 1f;
        }
    }
}
