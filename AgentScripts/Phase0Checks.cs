// Runtime-only checks of four suspected behaviours. Enter Play mode in the level named above each entry, then:
//   unity command script run --file AgentScripts/Phase0Checks.cs --entry Phase0Checks.<Name> --timeout 300
// Time.captureDeltaTime = 1/60 keeps game time steady even when the Editor window is throttled.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using StarterAssets;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class Phase0Checks
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    static PlayerStats Player()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
        return Object.FindFirstObjectByType<PlayerStats>();
    }

    static void Teleport(Component player, Vector3 pos)
    {
        var c = player.GetComponent<CharacterController>();
        c.enabled = false; player.transform.position = pos; c.enabled = true;
        Physics.SyncTransforms();
    }

    static async Task Frames(int n) { for (var i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }

    // Present.
    public static async Task<string> Roll()
    {
        var player = Player();
        var roll = player.GetComponent<PlayerRoll>();
        var sb = new StringBuilder();
        var logs = new List<string>();
        Application.LogCallback onLog = (m, s, t) => { if (m.StartsWith("[PlayerRoll]")) logs.Add(m); };
        Application.logMessageReceived += onLog;
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            await Frames(30);
            for (var n = 1; n <= 3; n++)
            {
                player.RestoreFull();
                logs.Clear();
                var trace = new StringBuilder();
                var t0 = Time.time;
                typeof(PlayerRoll).GetMethod("RequestRoll", Private).Invoke(roll, null);
                for (var f = 0; f < 120; f++)
                {
                    await Awaitable.NextFrameAsync();
                    trace.Append($"{Time.time - t0:F3}:{(roll.IsRolling ? 1 : 0)}{(roll.IFramesActive ? 1 : 0)} ");
                }
                sb.AppendLine($"roll {n}: " + string.Join(" / ", logs.Select(l => l.Replace("[PlayerRoll] ", ""))));
                sb.AppendLine($"  t0={t0:F3} frames(time:IsRolling,IFrames) {trace}");
            }
        }
        finally { Application.logMessageReceived -= onLog; Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }

    // Prologue (the Infinian is in the scene).
    public static async Task<string> AoE()
    {
        var player = Player();
        var boss = Object.FindFirstObjectByType<BossInfinianAI>(FindObjectsInactive.Include);
        var sb = new StringBuilder();
        player.maxHealth = player.currentHealth = 1000f;
        await Frames(10);
        var anim = player.GetComponent<Animator>();
        var roll = player.GetComponent<PlayerRoll>();
        foreach (var prefab in new[] { boss.selfAoEPrefab, boss.delayedGroundAoEPrefab })
        {
            var instant = prefab.GetComponent<InstantAoE>();
            var delayed = prefab.GetComponent<DelayedAoE>();
            var centre = player.transform.position;
            var hits = instant
                ? Physics.OverlapSphere(centre, instant.radius, instant.playerLayer)
                : Physics.OverlapCapsule(centre, centre + Vector3.up * delayed.columnHeight, delayed.radius, delayed.playerLayer);
            var damage = instant ? instant.damage : delayed.damage;
            var state = $"rolling={roll.IsRolling} blocking={anim.GetBool("Blocking")}";
            var before = player.currentHealth;
            Object.Instantiate(prefab, centre, Quaternion.identity);
            var until = Time.time + (instant ? 0.5f : delayed.delayBeforeExplosion + 0.5f);
            while (Time.time < until) await Awaitable.NextFrameAsync();
            sb.AppendLine($"{prefab.name}: damage={damage} {state} healthBefore={before} healthAfter={player.currentHealth} lost={before - player.currentHealth} colliders=" +
                string.Join(", ", hits.Select(h => $"{h.name}({h.GetType().Name}, tag {h.tag}, layer {LayerMask.LayerToName(h.gameObject.layer)})")));
        }
        return sb.ToString();
    }

    // Future.
    public static async Task<string> Wing(float distance)
    {
        var player = Player();
        var boss = Object.FindFirstObjectByType<BossAmberDragonkinAI>();
        var type = typeof(BossAmberDragonkinAI);
        var timer = type.GetField("attackTimer", Private);
        var sb = new StringBuilder();
        var logs = new List<string>();
        Application.LogCallback onLog = (m, s, t) => { if (m.Contains("ha subito") || m.Contains("va a vuoto") || m.Contains("PARATO")) logs.Add(m); };
        Application.logMessageReceived += onLog;
        Time.captureDeltaTime = 1f / 60f;
        sb.AppendLine("wing colliders L=" + string.Join(",", boss.leftWingColliders.Select(Describe)) + " R=" + string.Join(",", boss.rightWingColliders.Select(Describe)));
        try
        {
            player.maxHealth = player.currentHealth = 10000f;
            foreach (var attack in new[] { 0, 1, 2, 0, 1, 2 })
            {
                timer.SetValue(boss, 1000f);
                boss.FinishAttack();
                await Frames(90);
                timer.SetValue(boss, 1000f);
                var forward = boss.transform.forward; forward.y = 0; forward.Normalize();
                Teleport(player, boss.transform.position + forward * distance + Vector3.up * 0.1f);
                player.transform.rotation = Quaternion.LookRotation(forward); // back to the boss, so no block
                await Frames(10);
                logs.Clear();
                var before = player.currentHealth;
                var last = before;
                var steps = new List<float>();
                type.GetMethod("TriggerAttack", Private).Invoke(boss, new object[] { attack });
                for (var f = 0; f < 240; f++)
                {
                    await Awaitable.NextFrameAsync();
                    timer.SetValue(boss, 1000f);
                    if (player.currentHealth < last) steps.Add(last - player.currentHealth);
                    last = player.currentHealth;
                }
                sb.AppendLine($"attack {attack} d={distance}: before={before} after={last} damageSteps=[{string.Join(",", steps)}] takeDamageLogs={logs.Count(l => l.Contains("ha subito"))} otherLogs={logs.Count(l => !l.Contains("ha subito"))}");
            }
        }
        finally { Application.logMessageReceived -= onLog; Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }

    static string Describe(Collider c) => c ? $"{c.name}({c.GetType().Name},dmg {c.GetComponent<EnemyWeaponDamage>()?.damageAmount})" : "null";

    // Any level. Renders the Knight's torso as is, with an uncompressed copy of the normal map, and with green inverted.
    public static async Task<string> Normals()
    {
        var player = Player();
        var anim = player.GetComponent<Animator>();
        await Frames(10);
        var sb = new StringBuilder();
        var renderers = player.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var r in renderers)
            foreach (var m in r.sharedMaterials)
            {
                var t = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") as Texture2D : null;
                var importer = t ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter : null;
                sb.AppendLine($"{r.name}: {m.name} shader={m.shader.name} bump={(t ? AssetDatabase.GetAssetPath(t) : "none")} format={(t ? t.format.ToString() : "-")} type={importer?.textureType} flipGreen={importer?.flipGreenChannel} scale={(m.HasProperty("_BumpScale") ? m.GetFloat("_BumpScale") : 0)}");
            }

        anim.speed = 0f;
        await Frames(5);
        var originals = renderers.ToDictionary(r => r, r => r.sharedMaterials);
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToList();
        var made = new List<Object>();
        var camObject = new GameObject("CheckCamera");
        var lightObject = new GameObject("CheckLight");
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var ambientMode = RenderSettings.ambientMode; var ambient = RenderSettings.ambientLight; var fog = RenderSettings.fog;
        try
        {
            foreach (var l in lights) l.enabled = false;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.gray * 0.5f; RenderSettings.fog = false;
            var p = player.transform;
            var torso = anim.GetBoneTransform(HumanBodyBones.Chest);
            var target = torso ? torso.position : p.position + Vector3.up * 1.8f;
            var cam = camObject.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false; cam.targetTexture = rt; cam.ResetAspect(); cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f;
            cam.transform.position = target + p.forward * 1.9f;
            cam.transform.LookAt(target);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 2f; light.color = Color.white;
            // From above and to one side: green encodes the vertical slope, so the light needs height.
            light.transform.rotation = Quaternion.LookRotation(-(Vector3.up * 1.2f + p.right * 0.8f + p.forward * 0.5f));

            void Shoot(string file)
            {
                RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = rt });
                RenderTexture.active = rt;
                shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                shot.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes("Screenshots/before/" + file, shot.EncodeToPNG());
            }

            Shoot("check-knight-normal-asis.png");
            foreach (var flip in new[] { false, true })
            {
                var copies = new Dictionary<Texture, Texture2D>();
                foreach (var r in renderers)
                    r.sharedMaterials = originals[r].Select(m =>
                    {
                        var source = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") as Texture2D : null;
                        if (!source) return m;
                        if (!copies.TryGetValue(source, out var copy)) { copy = Copy(source, flip); copies[source] = copy; made.Add(copy); }
                        var instance = new Material(m); made.Add(instance);
                        instance.SetTexture("_BumpMap", copy);
                        return instance;
                    }).ToArray();
                await Frames(2);
                if (flip) Shoot("check-knight-normal-flipped.png");
                else
                {
                    var asIs = shot.GetPixels32();
                    Shoot("check-knight-normal-control.png");
                    sb.AppendLine($"control (copy, not flipped) mean abs diff vs as-is={Diff(asIs, shot.GetPixels32()):F3}/255");
                    shot.SetPixels32(asIs);
                }
            }
            sb.AppendLine($"cameraPos={cam.transform.position} target={target} lightEuler={light.transform.eulerAngles}");
        }
        finally
        {
            foreach (var pair in originals) pair.Key.sharedMaterials = pair.Value;
            foreach (var l in lights) l.enabled = true;
            RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambient; RenderSettings.fog = fog;
            anim.speed = 1f;
            RenderTexture.active = null;
            made.ForEach(Object.DestroyImmediate);
            Object.DestroyImmediate(camObject); Object.DestroyImmediate(lightObject);
            rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(shot);
        }
        return sb.ToString();
    }

    static double Diff(Color32[] a, Color32[] b) => a.Select((c, i) => (Math.Abs(c.r - b[i].r) + Math.Abs(c.g - b[i].g) + Math.Abs(c.b - b[i].b)) / 3.0).Average();

    // Writes the copy as DXT5nm-style (R=1, A=x, G=y); URP reads x as R*A, which also covers a BC5 (R=x) source.
    static Texture2D Copy(Texture2D source, bool flipGreen)
    {
        var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;
        var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true, true) { filterMode = source.filterMode, anisoLevel = source.anisoLevel, wrapMode = source.wrapMode };
        copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        var pixels = copy.GetPixels32();
        for (var i = 0; i < pixels.Length; i++)
        {
            var c = pixels[i];
            var x = (byte)(c.r * c.a / 255);
            var y = flipGreen ? (byte)(255 - c.g) : c.g;
            pixels[i] = new Color32(255, y, 255, x);
        }
        copy.SetPixels32(pixels);
        copy.Apply();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        return copy;
    }
}
