using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tengwang.Editor
{
    public static class RenderTengwangDemo
    {
        private const string ScenePath = "Assets/Scenes/TengwangNightCorner.unity";
        private const int Width = 1280;
        private const int Height = 720;
        private const int Fps = 25;
        private const int FrameCount = 600; // 24 seconds

        [Serializable]
        private class Manifest
        {
            public string project;
            public int width;
            public int height;
            public int fps;
            public int frameCount;
            public float durationSeconds;
            public string frameDirectory;
            public string firstFrame;
            public string lastFrame;
        }

        public static void Render()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera camera = UnityEngine.Object.FindObjectOfType<Camera>();
            if (camera == null)
            {
                throw new InvalidOperationException("Main Camera was not found in the scene.");
            }

            ExhibitHighlightController highlight = UnityEngine.Object.FindObjectOfType<ExhibitHighlightController>();
            if (highlight == null)
            {
                throw new InvalidOperationException("ExhibitHighlightController was not found in the scene.");
            }

            ReflectionProbe probe = UnityEngine.Object.FindObjectOfType<ReflectionProbe>();
            if (probe != null)
            {
                probe.RenderProbe();
            }

            string evidenceDir = Environment.GetEnvironmentVariable("TENGWANG_VIDEO_DIR");
            if (string.IsNullOrWhiteSpace(evidenceDir))
            {
                evidenceDir = @"C:\Users\Aimer\Desktop\求职有关\TengwangVR_Project\Evidence\Video";
            }
            string framesDir = Path.Combine(evidenceDir, "frames");
            Directory.CreateDirectory(framesDir);
            foreach (string oldFrame in Directory.GetFiles(framesDir, "frame_*.png"))
            {
                File.Delete(oldFrame);
            }

            RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 8,
                useMipMap = false,
                autoGenerateMips = false
            };
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            camera.targetTexture = rt;

            for (int frame = 0; frame < FrameCount; frame++)
            {
                float t = frame / (float)Fps;
                ApplyCameraPose(camera, t);
                highlight.ApplyImmediate(EvaluateHighlightIntensity(t));

                camera.Render();
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply(false, false);
                string output = Path.Combine(framesDir, "frame_" + (frame + 1).ToString("0000") + ".png");
                File.WriteAllBytes(output, texture.EncodeToPNG());

                if (frame % 25 == 0 || frame == FrameCount - 1)
                {
                    Debug.Log("TENGWANG_DEMO_FRAME " + (frame + 1) + "/" + FrameCount + " t=" + t.ToString("0.00"));
                }
            }

            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(rt);

            Manifest manifest = new Manifest
            {
                project = "Tengwang Pavilion Night VR Exhibition Corner - Demo Sequence v1",
                width = Width,
                height = Height,
                fps = Fps,
                frameCount = FrameCount,
                durationSeconds = FrameCount / (float)Fps,
                frameDirectory = framesDir,
                firstFrame = Path.Combine(framesDir, "frame_0001.png"),
                lastFrame = Path.Combine(framesDir, "frame_" + FrameCount.ToString("0000") + ".png")
            };
            File.WriteAllText(Path.Combine(evidenceDir, "demo_frame_manifest.json"),
                JsonUtility.ToJson(manifest, true), System.Text.Encoding.UTF8);
            Debug.Log("TENGWANG_DEMO_FRAMES_OK count=" + FrameCount + " dir=" + framesDir);
        }

        private static void ApplyCameraPose(Camera camera, float t)
        {
            // Each key contains time, position, look-at target and vertical FOV.
            float[] times = { 0f, 4f, 9f, 13.5f, 17.5f, 21f, 24f };
            Vector3[] positions =
            {
                new Vector3(0f, 1.92f, 4.85f),
                new Vector3(0f, 1.88f, 4.52f),
                new Vector3(-1.25f, 1.82f, 3.72f),
                new Vector3(0.88f, 1.72f, 2.82f),
                new Vector3(0.66f, 1.55f, 2.26f),
                new Vector3(-0.88f, 1.66f, 2.62f),
                new Vector3(0f, 1.88f, 4.52f)
            };
            Vector3[] targets =
            {
                new Vector3(0f, 1.24f, -0.48f),
                new Vector3(0f, 1.22f, -0.43f),
                new Vector3(-0.04f, 1.18f, -0.38f),
                new Vector3(0f, 1.12f, -0.34f),
                new Vector3(0f, 1.18f, -0.34f),
                new Vector3(0f, 1.16f, -0.35f),
                new Vector3(0f, 1.22f, -0.45f)
            };
            float[] fovs = { 39.1f, 39.0f, 38.4f, 36.2f, 34.0f, 35.6f, 39.0f };

            int index = 0;
            while (index < times.Length - 2 && t > times[index + 1])
            {
                index++;
            }
            float u = Mathf.InverseLerp(times[index], times[index + 1], t);
            u = u * u * (3f - 2f * u);
            camera.transform.position = Vector3.LerpUnclamped(positions[index], positions[index + 1], u);
            Vector3 target = Vector3.LerpUnclamped(targets[index], targets[index + 1], u);
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position, Vector3.up);
            camera.fieldOfView = Mathf.LerpUnclamped(fovs[index], fovs[index + 1], u);
        }

        private static float EvaluateHighlightIntensity(float t)
        {
            const float idle = 0.18f;
            const float selected = 1.90f;
            if (t < 13f) return idle;
            if (t < 14f) return Mathf.SmoothStep(idle, selected, t - 13f);
            if (t <= 20.5f)
            {
                return selected + Mathf.Sin((t - 14f) * 3.5f) * 0.18f;
            }
            if (t < 21.5f) return Mathf.SmoothStep(selected, idle, t - 20.5f);
            return idle;
        }
    }
}
