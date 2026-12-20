using System.Collections;
using UnityEngine;

namespace WandererMage.Presentation
{
    /// <summary>
    /// 타격감(히트스톱·피격 스파크·카메라 쉐이크)과 적/보스 처치 폭발 연출을 담당하는 경량 헬퍼.
    /// 생성되는 모든 연출 오브젝트는 짧은 수명 후 자동 파괴되어 메모리 누수가 없다.
    /// </summary>
    public class CombatJuiceVfx : MonoBehaviour
    {
        private static CombatJuiceVfx runner;
        private static Material sharedParticleMat;
        private Coroutine hitStopRoutine;
        private bool isHitStopping = false;

        private static CombatJuiceVfx EnsureRunner()
        {
            if (runner != null) return runner;
            GameObject go = new GameObject("_CombatJuiceVfxRunner");
            runner = go.AddComponent<CombatJuiceVfx>();
            return runner;
        }

        private static Material GetSharedMaterial()
        {
            if (sharedParticleMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) sharedParticleMat = new Material(sh);
            }
            return sharedParticleMat;
        }

        public static void TriggerHitStop(float duration = 0.035f, float slowScale = 0.15f)
        {
            // 게임 일시정지/오버/클리어 중(timeScale == 0)에는 개입하지 않음
            if (Time.timeScale <= 0.01f) return;

            CombatJuiceVfx r = EnsureRunner();
            if (r == null || !r.isActiveAndEnabled) return;

            if (r.hitStopRoutine != null) r.StopCoroutine(r.hitStopRoutine);
            r.hitStopRoutine = r.StartCoroutine(r.HitStopCoroutine(
                Mathf.Clamp(duration, 0.01f, 0.12f),
                Mathf.Clamp(slowScale, 0.05f, 0.5f)
            ));
        }

        private IEnumerator HitStopCoroutine(float duration, float slowScale)
        {
            isHitStopping = true;
            Time.timeScale = slowScale;
            yield return new WaitForSecondsRealtime(duration);
            if (Time.timeScale > 0.01f)
            {
                Time.timeScale = 1f;
            }
            isHitStopping = false;
            hitStopRoutine = null;
        }

        private void OnDisable()
        {
            if (isHitStopping && Time.timeScale > 0.01f)
            {
                Time.timeScale = 1f;
                isHitStopping = false;
            }
        }

        public static void SpawnHitImpact(Vector3 pos, bool heavy = false)
        {
            pos.z = -0.2f;
            CreateSparkBurst(
                pos,
                heavy ? 18 : 11,
                heavy ? 6.5f : 4.5f,
                heavy ? 0.24f : 0.17f,
                new Color(0.75f, 0.98f, 1f, 1f),
                new Color(1f, 0.84f, 0.45f, 1f),
                0.35f
            );

            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(heavy ? 0.12f : 0.07f, heavy ? 0.18f : 0.10f);
            }
        }

        public static void SpawnDeathBurst(Vector3 pos, bool isBoss = false)
        {
            pos.z = -0.25f;

            // 1. 어둠/마력 파편 폭발 파티클
            CreateSparkBurst(
                pos,
                isBoss ? 52 : 24,
                isBoss ? 11.5f : 6.8f,
                isBoss ? 0.42f : 0.25f,
                new Color(0.62f, 0.30f, 1f, 1f),
                new Color(0.45f, 0.96f, 1f, 1f),
                isBoss ? 0.85f : 0.55f
            );

            // 2. 확산 충격파 링 연출
            CombatJuiceVfx r = EnsureRunner();
            if (r != null)
            {
                r.StartCoroutine(SpawnShockwaveRing(pos, isBoss ? 4.8f : 2.1f, isBoss ? 0.42f : 0.26f, isBoss));
            }

            // 3. 카메라 쉐이크
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(isBoss ? 0.45f : 0.18f, isBoss ? 0.48f : 0.24f);
            }
        }

        private static void CreateSparkBurst(Vector3 pos, int count, float speed, float size, Color c1, Color c2, float life)
        {
            GameObject obj = new GameObject("_HitSparkVfx");
            obj.transform.position = pos;

            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = life;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.55f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
            main.gravityModifier = 0.25f;
            main.maxParticles = count + 4;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 1f);
            curve.AddKey(1f, 0f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var psr = obj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Material mat = GetSharedMaterial();
                if (mat != null) psr.material = mat;
                psr.sortingOrder = 18;
            }

            ps.Emit(count);
            Destroy(obj, life + 0.15f);
        }

        private static IEnumerator SpawnShockwaveRing(Vector3 center, float maxRadius, float duration, bool isBoss)
        {
            GameObject ringObj = new GameObject("_DeathShockwaveRing");
            ringObj.transform.position = center;

            LineRenderer lr = ringObj.AddComponent<LineRenderer>();
            int segs = 28;
            lr.positionCount = segs + 1;
            lr.loop = true;
            lr.useWorldSpace = false;
            lr.sortingOrder = 17;
            Material mat = GetSharedMaterial();
            if (mat != null) lr.material = mat;

            Color baseCol = isBoss
                ? new Color(0.95f, 0.78f, 0.38f, 1f)
                : new Color(0.58f, 0.92f, 1f, 1f);

            float elapsed = 0f;
            while (elapsed < duration && ringObj != null)
            {
                float t = elapsed / duration;
                float r = Mathf.Lerp(0.25f, maxRadius, 1f - (1f - t) * (1f - t));
                float w = Mathf.Lerp(isBoss ? 0.28f : 0.14f, 0.01f, t);

                lr.startWidth = w;
                lr.endWidth = w;
                Color col = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - t);
                lr.startColor = col;
                lr.endColor = col;

                for (int i = 0; i <= segs; i++)
                {
                    float a = (i / (float)segs) * Mathf.PI * 2f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (ringObj != null) Destroy(ringObj);
        }
    }
}
