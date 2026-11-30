using DG.Tweening;
using UnityEngine;

namespace EmotionsGame.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyTweenAnimator : MonoBehaviour
    {
        [SerializeField] private Transform floatTarget;

        private Tween floatTween;
        private Tween rotationTween;
        private Vector3 restingLocalPosition;
        private Quaternion restingLocalRotation;
        private BoxCollider[] colliders;
        private float[] baseColliderCenterY;
        private bool hasBaseState;

        private Transform FloatTransform => floatTarget != null ? floatTarget : transform;

        private void Awake()
        {
            if (floatTarget != null)
            {
                return;
            }

            foreach (Transform child in transform)
            {
                if (child.GetComponent<MeshRenderer>() != null)
                {
                    floatTarget = child;
                    return;
                }
            }
        }

        public void Play(EnemyConfigSO config)
        {
            Stop();
            if (config == null)
            {
                return;
            }

            Transform animated = FloatTransform;
            restingLocalPosition = animated.localPosition;
            restingLocalRotation = transform.localRotation;
            colliders = GetComponents<BoxCollider>();
            baseColliderCenterY = new float[colliders.Length];
            for (int i = 0; i < colliders.Length; i++)
            {
                baseColliderCenterY[i] = colliders[i].center.y;
            }

            hasBaseState = true;
            float targetY = restingLocalPosition.y + config.FloatAmplitude;

            floatTween = animated.DOLocalMoveY(targetY, config.FloatDuration)
                .SetDelay(config.FloatDelay)
                .SetEase(config.FloatEase)
                .SetLoops(-1, LoopType.Yoyo)
                .OnUpdate(UpdateColliderCenter);

            if (!HasFixedRotation())
            {
                Vector3 axis = config.RotationAxis.normalized;
                Vector3 targetRotation = config.FullTurn ? axis * 360f : axis;

                rotationTween = transform.DORotate(targetRotation, config.RotationDuration, RotateMode.FastBeyond360)
                    .SetDelay(config.RotationDelay)
                    .SetEase(config.RotationEase)
                    .SetLoops(-1, LoopType.Incremental);
            }
        }

        public void Stop()
        {
            floatTween?.Kill();
            rotationTween?.Kill();
            floatTween = null;
            rotationTween = null;
        }

        public void StopAndReset()
        {
            Stop();
            if (!hasBaseState)
            {
                return;
            }

            FloatTransform.localPosition = restingLocalPosition;
            if (!HasFixedRotation())
            {
                transform.localRotation = restingLocalRotation;
            }

            for (int i = 0; i < colliders.Length; i++)
            {
                Vector3 center = colliders[i].center;
                center.y = baseColliderCenterY[i];
                colliders[i].center = center;
            }
        }

        private void UpdateColliderCenter()
        {
            float offset = FloatTransform.localPosition.y - restingLocalPosition.y;
            for (int i = 0; i < colliders.Length; i++)
            {
                Vector3 center = colliders[i].center;
                center.y = baseColliderCenterY[i] + offset;
                colliders[i].center = center;
            }
        }

        private bool HasFixedRotation()
        {
            EnemyDimensionRotation dimensionRotation = GetComponent<EnemyDimensionRotation>();
            return dimensionRotation != null && dimensionRotation.enabled;
        }

        private void OnDisable()
        {
            StopAndReset();
        }

        private void OnDestroy()
        {
            Stop();
        }
    }
}
