using UnityEngine;

namespace DarklightKnight
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SimpleSpriteAnimator : MonoBehaviour
    {
        public Sprite[] idleFrames;
        public Sprite[] runFrames;
        public float fps = 8f;

        private SpriteRenderer _sr;
        private float _timer;
        private int _frameIndex;
        private bool _isMoving;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        public void SetMoving(bool moving)
        {
            if (_isMoving == moving) return;
            _isMoving = moving;
            _frameIndex = 0;
            _timer = 0f;
            Sprite[] frames = (_isMoving && runFrames != null && runFrames.Length > 0) ? runFrames : idleFrames;
            if (_sr != null && frames != null && frames.Length > 0 && frames[0] != null)
            {
                _sr.sprite = frames[0];
            }
        }

        public void SetFacingLeft(bool left)
        {
            if (_sr != null)
                _sr.flipX = left;
        }

        private void Update()
        {
            Sprite[] frames = (_isMoving && runFrames != null && runFrames.Length > 0) ? runFrames : idleFrames;
            if (frames == null || frames.Length == 0) return;

            _timer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, fps);
            if (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                _frameIndex = (_frameIndex + 1) % frames.Length;
                _sr.sprite = frames[_frameIndex];
            }
        }
    }
}
