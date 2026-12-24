// Repeatable "before/after" captures of the four levels. Camera poses are fixed; enemies and bosses move.
// Per level (export UNITY_NO_AUTH_BROKER=1; add --caller plugin --skill unity-pipeline to script eval/run):
//   1. script eval: EditorSceneManager.OpenScene("Assets/Scenes/<Level>.unity")  (Prologue, Present, Future, Past)
//   2. unity command editor.playmode start; unity status --until-ready; wait about 3 s
//   3. unity command script run --file AgentScripts/CaptureViews.cs --entry CaptureViews.DismissStory
//   4. unity command capture game_view -- --source screen --output-path Screenshots/<folder>/<level>-gameplay.png
//      (size follows the editor layout; the "before" shots are 1000x513)
//   5. unity command script run --file AgentScripts/CaptureViews.cs --entry CaptureViews.Capture --args '["<folder>"]'
//   6. unity command editor.playmode stop
// Other entry points: CaptureViews.Measure [seconds], CaptureViews.RenderCost [renders], CaptureViews.Info, CaptureViews.Slam
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using StarterAssets;
using Object = UnityEngine.Object;

public static class CaptureViews
{
    struct View
    {
        public string Name; public Vector3 Pos, Target; public float Fov;
        public View(string name, Vector3 pos, Vector3 target, float fov) { Name = name; Pos = pos; Target = target; Fov = fov; }
    }

    // The four levels share one layout, so one table serves them all.
    static readonly View[] Views =
    {
        new View("start",    new Vector3(34.5f, 3.5f, -17.5f), new Vector3(15f, 2.5f, -17.5f),  65f),
        new View("yard",     new Vector3(16f, 6f, -31f),       new Vector3(3f, 1f, -45f),       70f),
        new View("mainhall", new Vector3(-85f, 14.5f, -7f),     new Vector3(-82f, 12.5f, -26.6f), 75f),
        new View("arena",    new Vector3(-153f, 7f, -17.5f),   new Vector3(-175f, 3f, -18f),    60f),
        // Well Court at ground level: regular enemies spawn here in all four levels.
        new View("exterior", new Vector3(-44f, 5f, -15f),      new Vector3(-46f, 1.2f, -25f),   70f),
    };

    public static string Capture(string folder)
    {
        RequirePlaying();
        var scene = SceneManager.GetActiveScene().name.ToLowerInvariant().Replace(' ', '-');
        var dir = Path.Combine("Screenshots", folder);
        Directory.CreateDirectory(dir);
        var log = new StringBuilder();

        WithCamera((cam, rt, tex) =>
        {
            log.AppendLine($"main: {Urp(Camera.main)} | copy: {Urp(cam)}");
            foreach (var v in Views)
            {
                Render(cam, rt, v);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                var path = Path.Combine(dir, $"{scene}-{v.Name}.png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                log.AppendLine($"{path} pos={v.Pos} euler={cam.transform.eulerAngles} fov={v.Fov} insideCollider={Physics.CheckSphere(v.Pos, 0.3f, ~0, QueryTriggerInteraction.Ignore)}");
            }
        });
        return log.ToString();
    }

    // Milliseconds to render each fixed view at 1920x1080, waiting for the GPU. Unlike Measure it does not
    // depend on the Game view being visible, so it is the number to compare between two editor versions.
    public static string RenderCost(int renders)
    {
        RequirePlaying();
        var log = new StringBuilder();
        WithCamera((cam, rt, tex) =>
        {
            foreach (var v in Views)
            {
                var times = new List<double>();
                for (var i = -5; i < renders; i++)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    Render(cam, rt, v);
                    tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // blocks until the GPU has finished
                    if (i >= 0) times.Add(watch.Elapsed.TotalMilliseconds);
                }
                log.Append($"{v.Name} avgMs={times.Average():F1} worstMs={times.Max():F1}; ");
            }
        });
        return log.ToString();
    }

    static string Urp(Camera camera)
    {
        var data = camera.GetUniversalAdditionalCameraData();
        return $"postProcessing={data.renderPostProcessing} volumeMask={data.volumeLayerMask.value} renderer={data.scriptableRenderer.GetHashCode()} aa={data.antialiasing} hdr={camera.allowHDR}";
    }

    static void Render(Camera cam, RenderTexture rt, View v)
    {
        cam.transform.position = v.Pos;
        cam.transform.LookAt(v.Target);
        cam.fieldOfView = v.Fov;
        RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = rt });
        RenderTexture.active = rt;
    }

    // Temporary 1920x1080 camera with the main camera's URP settings, destroyed afterwards.
    static void WithCamera(Action<Camera, RenderTexture, Texture2D> use)
    {
        var main = Camera.main;
        var go = new GameObject("CaptureCamera");
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.enabled = false;
            // Copies post-processing flag, volume mask, anti-aliasing and renderer index.
            var data = main.GetComponent("UniversalAdditionalCameraData");
            if (data != null)
            {
                var copy = go.GetComponent(data.GetType()) ?? go.AddComponent(data.GetType());
#if UNITY_EDITOR
                UnityEditor.EditorUtility.CopySerialized(data, copy);
#endif
            }
            cam.targetTexture = rt;
            cam.ResetAspect();

            use(cam, rt, tex);
        }
        finally
        {
            RenderTexture.active = null;
            Object.DestroyImmediate(go);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }

    public static string Info()
    {
        RequirePlaying();
        var rp = GraphicsSettings.currentRenderPipeline;
        var sb = new StringBuilder();
        sb.AppendLine($"quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} rp={(rp ? rp.name : "built-in")} screen={Screen.width}x{Screen.height} vSync={QualitySettings.vSyncCount} targetFrameRate={Application.targetFrameRate} timeScale={Time.timeScale}");
        foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            sb.Append($"{e.name}{e.transform.position} ");
        return sb.ToString();
    }

    // Closes the intro story panel, which pauses the game, by pressing its own "next" handler.
    public static string DismissStory()
    {
        RequirePlaying();
        var next = typeof(StorySequenceUI).GetMethod("HandleNext", BindingFlags.Instance | BindingFlags.NonPublic);
        var presses = 0;
        foreach (var ui in Object.FindObjectsByType<StorySequenceUI>(FindObjectsSortMode.None))
            while (Time.timeScale == 0f && presses < 30) { next.Invoke(ui, null); presses++; }
        return $"presses={presses} timeScale={Time.timeScale}";
    }

    public static async Task<string> Measure(float seconds)
    {
        RequirePlaying();
        for (var i = 0; i < 10; i++) await Awaitable.NextFrameAsync();
        var frames = new List<float>();
        var startFrame = Time.frameCount;
        var start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
        {
            await Awaitable.NextFrameAsync();
            frames.Add(Time.unscaledDeltaTime * 1000f);
        }
        // A Game view that is not visible on screen ticks about once a second; keep those out of the average.
        var sorted = frames.Where(f => f < 900f).OrderBy(f => f).ToList();
        var stats = sorted.Count == 0 ? "no unthrottled frames" : $"avgMs={sorted.Average():F1} p99Ms={sorted[(int)(sorted.Count * 0.99f)]:F1} worstMs={sorted.Last():F1}";
        return $"samples={frames.Count} frameDelta={Time.frameCount - startFrame} stalls1s={frames.Count - sorted.Count} {stats} | {Info().Split('\n')[0]}";
    }

    // Puts the player on the slam centre, calls the boss's slam and reads health on both sides.
    public static string Slam()
    {
        RequirePlaying();
        var player = Object.FindFirstObjectByType<PlayerStats>();
        var sb = new StringBuilder();
        var skeleton = Object.FindFirstObjectByType<BossSkeletonAI>();
        if (skeleton) sb.AppendLine(Hit(player, skeleton.name, skeleton.slamImpactPoint, skeleton.slamRadius, skeleton.playerLayer, skeleton.ExecuteSlamImpact));
        var dragon = Object.FindFirstObjectByType<BossAmberDragonkinAI>();
        if (dragon) sb.AppendLine(Hit(player, dragon.name, dragon.slamImpactPoint, dragon.slamRadius, dragon.playerLayer, dragon.ExecuteAoESlam));
        return sb.Length == 0 ? "no slam boss in this scene" : sb.ToString();
    }

    static string Hit(PlayerStats player, string boss, Transform point, float radius, LayerMask mask, Action slam)
    {
        if (!point) return $"{boss}: slamImpactPoint is null";
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = new Vector3(point.position.x, point.position.y - 1f, point.position.z);
        controller.enabled = true;
        Physics.SyncTransforms();
        var hits = Physics.OverlapSphere(point.position, radius, mask).Length;
        var before = player.currentHealth;
        slam();
        return $"{boss}: radius={radius} point={point.position} player={player.transform.position} overlapHits={hits} healthBefore={before} healthAfter={player.currentHealth}";
    }

    static void RequirePlaying()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
    }
}
