using UnityEngine;
using Verse;

namespace TheWorld
{
    public sealed class MapComponent_TheWorldOverlay : MapComponent
    {
        private TheWorldTimeStopSession session;

        public MapComponent_TheWorldOverlay(Map map)
            : base(map)
        {
        }

        public void NotifySessionStarted(TheWorldTimeStopSession newSession)
        {
            session = newSession;
        }

        public override void MapComponentUpdate()
        {
            base.MapComponentUpdate();
            if (session != null && (!session.IsValid || session.Expired))
            {
                session = null;
            }
        }

        public override void MapComponentDraw()
        {
            base.MapComponentDraw();

            if (session == null && !TheWorldTimeStopManager.TryGetSession(map, out session))
            {
                return;
            }

            if (session == null || !session.IsValid)
            {
                session = null;
                return;
            }

            Camera camera = Find.Camera;
            if (camera == null)
            {
                return;
            }

            DrawOverlay(camera, session);
        }

        private static void DrawOverlay(Camera camera, TheWorldTimeStopSession activeSession)
        {
            Material waveMat = TheWorldAssets.WaveMaterial;
            Material grayMat = TheWorldAssets.GrayMaterial;
            if (waveMat == null && grayMat == null)
            {
                return;
            }

            Vector4 centerUV = CasterCenterUV(camera, activeSession.Caster);
            float age = activeSession.AgeSeconds;
            float remaining = Mathf.Max(0f, activeSession.DurationSeconds - age);

            float waveProgress = WaveProgress(age);
            float grayProgress = GrayProgress(age);
            float fadeOut = Mathf.Clamp01(remaining / 0.35f);

            Matrix4x4 matrix = FullscreenMatrix(camera);
            Mesh mesh = TheWorldFullscreenMesh.Mesh;

            if (waveMat != null && waveProgress < 1f)
            {
                MaterialPropertyBlock mpb = TheWorldAssets.SharedPropertyBlock;
                mpb.Clear();
                mpb.SetVector(TheWorldAssets.PropCenterUV, centerUV);
                mpb.SetFloat(TheWorldAssets.PropWaveProgress, waveProgress);
                Graphics.DrawMesh(mesh, matrix, waveMat, 0, camera, 0, mpb);
            }

            if (grayMat != null && grayProgress > 0f)
            {
                MaterialPropertyBlock mpb = TheWorldAssets.SharedPropertyBlock;
                mpb.Clear();
                mpb.SetVector(TheWorldAssets.PropCenterUV, centerUV);
                mpb.SetFloat(TheWorldAssets.PropGrayAmount, Mathf.Min(grayProgress, fadeOut));
                mpb.SetFloat(TheWorldAssets.PropSweepProgress, grayProgress);
                Graphics.DrawMesh(mesh, matrix, grayMat, 0, camera, 0, mpb);
            }
        }

        private static float WaveProgress(float age)
        {
            const float expand = 0.75f;
            const float hold = 0.18f;
            const float shrink = 0.45f;
            float total = expand + hold + shrink;
            if (age >= total)
            {
                return 1f;
            }

            if (age < expand)
            {
                return Mathf.Lerp(0f, 0.45f, Smooth01(age / expand));
            }

            if (age < expand + hold)
            {
                return Mathf.Lerp(0.45f, 0.55f, Smooth01((age - expand) / hold));
            }

            return Mathf.Lerp(0.55f, 1f, Smooth01((age - expand - hold) / shrink));
        }

        private static float GrayProgress(float age)
        {
            const float grayStart = 0.75f + 0.18f + 0.45f;
            const float grayDuration = 0.55f;
            if (age <= grayStart)
            {
                return 0f;
            }

            return Smooth01((age - grayStart) / grayDuration);
        }

        private static float Smooth01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        private static Vector4 CasterCenterUV(Camera camera, Pawn caster)
        {
            if (caster == null)
            {
                return new Vector4(0.5f, 0.5f, 0f, 0f);
            }

            Vector3 viewport = camera.WorldToViewportPoint(caster.DrawPos);
            if (viewport.z < 0f)
            {
                return new Vector4(0.5f, 0.5f, 0f, 0f);
            }

            return new Vector4(Mathf.Clamp01(viewport.x), Mathf.Clamp01(viewport.y), 0f, 0f);
        }

        private static Matrix4x4 FullscreenMatrix(Camera camera)
        {
            float height = camera.orthographic ? camera.orthographicSize * 2.4f : 80f;
            float width = height * camera.aspect;
            Vector3 center = camera.transform.position;
            center.y = AltitudeLayer.MetaOverlays.AltitudeFor();
            return Matrix4x4.TRS(center, Quaternion.identity, new Vector3(width, 1f, height));
        }
    }
}
