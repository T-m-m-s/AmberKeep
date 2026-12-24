// Phase 1f checks: lock-on targets, line of sight, first target, switching, target death, resets.
// Run each entry in a fresh Play session (scenes are loaded by the entry itself):
//   unity command script run --file AgentScripts/Phase1Checks5.cs --entry Phase1Checks5.<Name> --timeout 600
// Entries: Types, Sight, Geometry, Switching, Death, Resets, Moves. They write the real PlayerPrefs: back them up first.
// The game has no lock-on icon assigned, so the entries add a temporary one to exercise that code.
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
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class Phase1Checks5
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Get<T>(object o, string name) => (T)o.GetType().GetField(name, Private).GetValue(o);
    static string Verdict(bool ok) => ok ? "PASS" : "FAIL";

    static readonly string[] Regular =
    {
        "Amber_monster/Amber_monster", "Amber_warrior/Amber_warrior", "Axe_knight/Axe_knight",
        "Paladin/Paladin", "Skeleton_axe/Skeleton_Axe", "Skeleton_swordman/Skeleton_Swordman"
    };
    static readonly string[] Bosses =
    {
        "Boss_amber_dragonkin/Boss_amber_dragonkin", "Boss_infinian/Boss_infinian", "Boss_skeleton/Boss_sekeleton"
    };

    // Input is queued from onBeforeUpdate so the game's update consumes it.
    sealed class Rig : IDisposable
    {
        readonly InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
        readonly InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
        readonly Queue<Action> pending = new Queue<Action>();
        public readonly Gamepad pad;
        public readonly List<string> errors = new List<string>();
        public readonly StringBuilder sb = new StringBuilder();
        GamepadState padState;

        public PlayerStats stats; public LockOnSystem lockOn; public PlayerAttack attack;
        public Vector3 home; public RectTransform icon;

        public Rig()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.EnableDevice(Keyboard.current); InputSystem.EnableDevice(Mouse.current);
            pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.onBeforeUpdate += Feed;
            Application.logMessageReceived += OnLog;
            Time.captureDeltaTime = 1f / 60f;
        }

        public void Dispose()
        {
            InputSystem.onBeforeUpdate -= Feed;
            Application.logMessageReceived -= OnLog;
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            Time.captureDeltaTime = 0f;
        }

        void Feed()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            while (pending.Count > 0) pending.Dequeue()();
        }

        void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + message);
        }

        public async Task Tap(Key key)
        {
            pending.Enqueue(() => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key)));
            await Frames(3);
            pending.Enqueue(() => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()));
            await Frames(3);
        }

        public async Task Pad(Vector2 left, Vector2 right, int frames = 2, GamepadButton? button = null)
        {
            padState = new GamepadState { leftStick = left, rightStick = right };
            if (button != null) padState = padState.WithButton(button.Value);
            var state = padState;
            pending.Enqueue(() => InputSystem.QueueStateEvent(pad, state));
            await Frames(frames);
        }

        public async Task Flick(float x) { await Pad(Vector2.zero, new Vector2(x, 0f), 4); await Pad(Vector2.zero, Vector2.zero, 4); await Seconds(0.8f); }

        public void Notch(float y) => pending.Enqueue(() => InputSystem.QueueDeltaStateEvent(Mouse.current.scroll, new Vector2(0f, y)));

        public Transform Target => lockOn.GetCurrentTarget();
        public bool CameraFree => lockOn.freeLookCamera.Priority == lockOn.activePriority && lockOn.lockOnCamera.Priority == lockOn.inactivePriority;
        public bool Unlocked => Target == null && attack.lockedTarget == null && CameraFree && (icon == null || !icon.gameObject.activeSelf);

        public void Check(bool ok, string label) => sb.AppendLine($"{Verdict(ok)} {label}");

        public string Result() => sb.AppendLine($"errors: {errors.Count} {string.Join(" / ", errors.Take(5))}").ToString();

        public void Bind()
        {
            stats = Object.FindAnyObjectByType<PlayerStats>();
            lockOn = stats.GetComponent<LockOnSystem>();
            attack = stats.GetComponent<PlayerAttack>();
            stats.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            stats.maxStamina = stats.currentStamina = 100000f;
            stats.maxHealth = stats.currentHealth = 100000f;
        }

        public void TestIcon()
        {
            var canvas = new GameObject("TestCanvas").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            icon = new GameObject("TestLockIcon", typeof(Image)).GetComponent<RectTransform>();
            icon.SetParent(canvas.transform);
            icon.sizeDelta = new Vector2(16, 16);
            icon.gameObject.SetActive(false);
            lockOn.lockOnIcon = icon;
        }
    }

    static async Task Frames(int n) { for (var i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }
    static async Task Seconds(float s) { var until = Time.time + s; while (Time.time < until) await Awaitable.NextFrameAsync(); }

    static async Task Load(Rig rig, string scene)
    {
        SaveSystem.ClearSave();
        SceneManager.LoadScene(scene);
        await Frames(20);
        foreach (var story in Object.FindObjectsByType<StorySequenceUI>())
            for (var i = 0; i < 30 && Time.timeScale == 0f; i++)
                story.GetType().GetMethod("HandleNext", Private).Invoke(story, null);
        await Frames(3);
        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.enabled = false;
        foreach (var b in Object.FindObjectsByType<BossAI>()) b.enabled = false;
        rig.Bind();
    }

    static void Teleport(Rig rig, Vector3 pos)
    {
        var body = rig.stats.GetComponent<CharacterController>();
        body.enabled = false;
        rig.stats.transform.SetPositionAndRotation(pos, Quaternion.identity);
        body.enabled = true;
        Physics.SyncTransforms();
    }

    static async Task Look(Rig rig)
    {
        var move = rig.stats.GetComponent<ThirdPersonController>();
        typeof(ThirdPersonController).GetField("_cinemachineTargetYaw", Private).SetValue(move, 0f);
        typeof(ThirdPersonController).GetField("_cinemachineTargetPitch", Private).SetValue(move, 0f);
        await Seconds(1.5f);
    }

    static GameObject Box(string name, Vector3 centre, Vector3 size, int layer, bool trigger = false)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name; box.layer = layer;
        box.transform.position = centre; box.transform.localScale = size;
        box.GetComponent<Collider>().isTrigger = trigger;
        Physics.SyncTransforms();
        return box;
    }

    // An empty floor high above the level, player at its centre looking along +Z, level enemies removed.
    static async Task Arena(Rig rig)
    {
        await Load(rig, "Present");
        foreach (var e in Object.FindObjectsByType<EnemyHealth>()) Object.Destroy(e.gameObject);
        Box("TestFloor", new Vector3(0, 199.5f, 0), new Vector3(60, 1, 60), LayerMask.NameToLayer("Ground"));
        rig.home = new Vector3(0, 200.05f, -8);
        Teleport(rig, rig.home);
        await Look(rig);
        rig.TestIcon();
    }

    // Instantiated inactive so that no agent or AI ever starts.
    static EnemyHealth Spawn(string prefab, Vector3 position)
    {
        var holder = new GameObject("Holder");
        holder.SetActive(false);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{prefab}.prefab");
        var go = Object.Instantiate(asset, position, Quaternion.Euler(0, 180, 0), holder.transform);
        go.name = asset.name;
        foreach (var agent in go.GetComponentsInChildren<NavMeshAgent>()) Object.DestroyImmediate(agent);
        foreach (var ai in go.GetComponents<EnemyAI>()) ai.enabled = false;
        foreach (var ai in go.GetComponents<BossAI>()) ai.enabled = false;
        go.transform.SetParent(null, true);
        go.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Object.Destroy(holder);
        Physics.SyncTransforms();
        return go.GetComponent<EnemyHealth>();
    }

    static bool BarShown(Transform enemy)
    {
        var bar = enemy.GetComponent<EnemyHealthBar>();
        return bar != null && Get<GameObject>(bar, "uiCanvasObject").activeSelf;
    }

    public static async Task<string> Types()
    {
        using var rig = new Rig();
        await Arena(rig);
        rig.sb.AppendLine($"eye height {Get<float>(rig.lockOn, "eyeHeight"):F2}, sight mask {rig.lockOn.sightBlockers.value}");
        foreach (var prefab in Regular.Concat(Bosses))
        {
            var boss = Bosses.Contains(prefab);
            var enemy = Spawn(prefab, rig.home + Vector3.forward * (boss ? 10f : 7f));
            await Seconds(0.5f);
            var root = enemy.transform;
            var triggers = enemy.GetComponentsInChildren<Collider>(true).Where(c => c.isTrigger).ToArray();
            foreach (var on in new[] { true, false })
            {
                foreach (var t in triggers) t.enabled = on;
                Physics.SyncTransforms();
                await rig.Tap(Key.Q);
                await Seconds(0.6f);
                var point = root.Find("LockOn");
                var atPoint = point != null && rig.icon.gameObject.activeSelf &&
                              Vector2.Distance(rig.icon.position, Camera.main.WorldToScreenPoint(point.position)) < 5f;
                var bar = boss ? "n/a" : BarShown(root).ToString();
                rig.Check(rig.Target == root && rig.attack.lockedTarget == root && atPoint && (boss || BarShown(root)) &&
                          enemy.GetComponentsInChildren<EnemyHealth>(true).Length == 1,
                    $"{root.name} weapon/trigger colliders {(on ? "on" : "off")} ({triggers.Length}): target={rig.Target?.name ?? "none"} icon={atPoint} bar={bar}");
                await rig.Tap(Key.Q);
                rig.Check(rig.Unlocked, $"{root.name} unlock");
            }
            Object.Destroy(root.gameObject);
            await Frames(3);
        }

        var dead = Spawn(Regular[3], rig.home + Vector3.forward * 7f);
        await Frames(10);
        dead.TakeDamage(100000);
        foreach (var c in dead.GetComponentsInChildren<Collider>(true)) c.enabled = true; // the dead check alone must skip it
        Physics.SyncTransforms();
        await rig.Tap(Key.Q);
        rig.Check(rig.Unlocked, "a dead enemy is not lockable");
        return rig.Result();
    }

    public static async Task<string> Sight()
    {
        using var rig = new Rig();
        await Arena(rig);
        var enemy = Spawn(Regular[3], rig.home + Vector3.forward * 8f).transform;
        await Frames(10);
        var middle = rig.home + new Vector3(0, 3f, 4f);
        var wallSize = new Vector3(8f, 6f, 0.3f);

        foreach (var (label, layer, trigger, blocks) in new[] {
                     ("wall on Default", 0, false, true), ("wall on Ground", 3, false, true), ("wall on layer 8", 8, false, true),
                     ("trigger", 0, true, false), ("TransparentFX invisible wall", 1, false, false) })
        {
            var wall = Box("TestWall", middle, wallSize, layer, trigger);
            await rig.Tap(Key.Q);
            rig.Check(blocks ? rig.Target == null : rig.Target == enemy, $"{label}: {(rig.Target == null ? "not lockable" : "lockable")}");
            if (rig.Target != null) await rig.Tap(Key.Q);
            Object.DestroyImmediate(wall);
        }

        var between = Spawn(Regular[0], rig.home + Vector3.forward * 4f);
        await Frames(5);
        await rig.Tap(Key.Q);
        rig.Check(rig.Target != null, $"another enemy in between: target={rig.Target?.name}");
        if (rig.Target != null) await rig.Tap(Key.Q);
        Object.Destroy(between.gameObject);
        await Frames(5);

        // Walk behind a pillar with the lock on.
        var pillar = Box("TestPillar", rig.home + new Vector3(3f, 3f, 4f), new Vector3(1.5f, 6f, 1f), 0);
        async Task<float> Walk(float back)
        {
            Teleport(rig, rig.home);
            await Look(rig);
            if (rig.Target == null) await rig.Tap(Key.Q);
            Teleport(rig, rig.home + Vector3.right * 6f); // the line now crosses the pillar
            var start = Time.time;
            while (rig.Target != null && Time.time - start < back) await Frames(1);
            return Time.time - start;
        }
        var held = await Walk(1.0f);
        rig.Check(rig.Target == enemy, $"behind the pillar for {held:F2} s: lock kept");
        Teleport(rig, rig.home);
        await Seconds(1f);
        rig.Check(rig.Target == enemy, "out again: lock still there after another second");
        var lost = await Walk(4f);
        rig.Check(rig.Unlocked && lost > 1.4f && lost < 1.7f, $"stays behind: lock ended after {lost:F2} s, camera free={rig.CameraFree}");
        Object.DestroyImmediate(pillar);
        return rig.Result();
    }

    // Real level colliders: one per blocker layer, the line crossing it.
    public static async Task<string> Geometry()
    {
        using var rig = new Rig();
        var sight = typeof(LockOnSystem).GetMethod("HasLineOfSight", Private);
        foreach (var scene in new[] { "Prologue", "Present", "Future", "Past" })
        {
            await Load(rig, scene);
            var eye = Get<float>(rig.lockOn, "eyeHeight");
            var all = Object.FindObjectsByType<Collider>().Where(c => !c.isTrigger && !c.GetComponentInParent<EnemyHealth>()).ToArray();
            foreach (var layer in new[] { 0, 3, 8, 1 })
            {
                var sample = all.Where(c => c.gameObject.layer == layer && c.bounds.size.y > (layer == 3 ? 0.05f : 2f))
                                .OrderByDescending(c => c.name.Contains("Wall") || c.name.Contains("Crystal")).FirstOrDefault();
                if (sample == null) continue;
                var b = sample.bounds;
                var axis = layer == 3 ? Vector3.up : b.size.x < b.size.z ? Vector3.right : Vector3.forward;
                var reach = Vector3.Dot(b.extents, axis) + 0.5f;
                var from = b.center - axis * reach;
                var to = b.center + axis * reach;
                Teleport(rig, from - Vector3.up * eye);
                var clear = (bool)sight.Invoke(rig.lockOn, new object[] { to });
                Physics.Linecast(from, to, out var hit, rig.lockOn.sightBlockers, QueryTriggerInteraction.Ignore);
                var ok = layer == 1 ? hit.collider != sample : !clear;
                rig.Check(ok, $"{scene} layer {layer} '{sample.name}': blocked={!clear} first hit={(hit.collider ? hit.collider.name : "none")}");
            }
        }
        return rig.Result();
    }

    public static async Task<string> Switching()
    {
        using var rig = new Rig();
        await Arena(rig);
        var at = rig.home + Vector3.forward * 9f;
        var a = Spawn(Regular[3], at + Vector3.left * 3f).transform; a.name = "A-left";
        var b = Spawn(Regular[3], at).transform; b.name = "B-middle";
        var c = Spawn(Regular[3], at + Vector3.right * 3f).transform; c.name = "C-right";
        await Seconds(0.5f);
        string Now() => rig.Target?.name ?? "none";
        void Is(Transform expected, string label) => rig.Check(rig.Target == expected, $"{label}: {Now()} (expected {expected.name})");

        await rig.Tap(Key.Q); await Seconds(0.8f);
        Is(b, "first target is the one at the centre");
        await rig.Flick(-1f); Is(a, "flick left");
        await rig.Flick(1f); Is(b, "flick right 1");
        await rig.Flick(1f); Is(c, "flick right 2");
        await rig.Flick(1f); Is(c, "flick right with nobody there");
        await rig.Flick(-1f); Is(b, "flick left 1");
        rig.Check(rig.attack.lockedTarget == b && BarShown(b), "lockedTarget and bar follow the switch");

        await rig.Flick(-1f);
        await rig.Pad(Vector2.zero, Vector2.right, 4); await Seconds(2f); Is(b, "stick held right for 2 s, one step");
        await rig.Pad(Vector2.zero, Vector2.right * 0.5f, 4); await rig.Pad(Vector2.zero, Vector2.right, 4); await Seconds(0.8f);
        Is(b, "stick eased to half and pushed again, no step");
        await rig.Pad(Vector2.zero, Vector2.zero, 4); await rig.Flick(1f); Is(c, "after the stick returned");
        await rig.Flick(-1f); await rig.Flick(-1f); Is(a, "back to the left");

        var action = GameInput.Find("SwitchTarget");
        rig.Notch(1f);
        var seen = 0f;
        for (var i = 0; i < 3; i++) { await Frames(1); if (action.ReadValue<float>() != 0f) seen = action.ReadValue<float>(); }
        await Seconds(0.8f);
        Is(b, $"one notch up (action value {seen})");
        rig.Notch(-1f); await Seconds(0.8f); Is(a, "one notch down");

        var steps = 0;
        var last = rig.Target;
        var start = Time.time;
        for (var i = 0; i < 40; i++)
        {
            if (i < 5) rig.Notch(1f);
            await Frames(1);
            if (rig.Target != last) { steps++; last = rig.Target; }
            if (i == 4) rig.sb.AppendLine($"5 notches sent in {Time.time - start:F3} s");
        }
        rig.Check(steps == 1, $"5 notches: {steps} step(s), target {Now()}");

        await rig.Tap(Key.Q);
        await Look(rig);
        await rig.Flick(1f); rig.Notch(1f); await Frames(5);
        rig.Check(rig.Unlocked, "no switching while unlocked");

        // A stick already held when the lock starts does nothing until it returns.
        await Look(rig);
        await rig.Pad(Vector2.zero, Vector2.right, 1);
        await rig.Tap(Key.Q);
        var first = rig.Target;
        await Seconds(0.5f);
        rig.Check(first != null && rig.Target == first, $"stick held before the lock: {first?.name ?? "none"} then {Now()}");
        await rig.Pad(Vector2.zero, Vector2.zero);

        await rig.Tap(Key.Q);
        await Look(rig);
        await rig.Tap(Key.Q); await Seconds(1f);
        // A near enemy off to the side loses to a farther one at the centre.
        await rig.Tap(Key.Q);
        foreach (var t in new[] { a, b, c }) t.position += Vector3.forward * 100f; // out of range
        var nearSide = Spawn(Regular[3], rig.home + new Vector3(3f, 0f, 6f)).transform; nearSide.name = "near-side";
        var farCentre = Spawn(Regular[3], rig.home + Vector3.forward * 11f).transform; farCentre.name = "far-centre";
        await Look(rig);
        await rig.Tap(Key.Q); await Seconds(0.8f);
        Is(farCentre, "centre beats nearer");
        await rig.Flick(1f); Is(nearSide, "the near one was on screen");
        await rig.Tap(Key.Q);
        Object.Destroy(nearSide.gameObject); Object.Destroy(farCentre.gameObject);
        foreach (var t in new[] { a, b, c }) t.position -= Vector3.forward * 100f;
        await Frames(3);

        await Look(rig);
        await rig.Tap(Key.Q); await Seconds(1f);
        Is(b, "locked for the picture");

        Directory.CreateDirectory("Screenshots/phase1");
        rig.icon.gameObject.SetActive(false);
        rig.lockOn.lockOnIcon = null; // the picture shows the game as it is
        Picture("Screenshots/phase1/1f-lock.png");
        return rig.Result();
    }

    public static async Task<string> Death()
    {
        using var rig = new Rig();
        await Arena(rig);
        var at = rig.home + Vector3.forward * 9f;
        EnemyHealth New(string name, float x) { var e = Spawn(Regular[3], at + Vector3.right * x); e.name = name; return e; }

        var near = New("near", 0f); var side = New("side", 2f); var far = New("far", -4f);
        await Seconds(0.5f);
        await rig.Tap(Key.Q); await Seconds(0.8f);
        rig.Check(rig.Target == near.transform, $"2 others: locked {rig.Target?.name}");
        near.TakeDamage(100000); await Seconds(0.8f);
        rig.Check(rig.Target == side.transform && rig.attack.lockedTarget == side.transform && BarShown(side.transform),
            $"2 others: after the kill {rig.Target?.name} (expected side)");
        side.TakeDamage(100000); await Seconds(0.8f);
        rig.Check(rig.Target == far.transform, $"1 other: after the kill {rig.Target?.name} (expected far)");
        far.TakeDamage(100000); await Seconds(0.8f);
        rig.Check(rig.Unlocked, "0 others: unlocked, camera free");

        await Seconds(5f);
        var front = New("front", 0f);
        var behind = Spawn(Regular[3], rig.home + Vector3.back * 6f);
        await Seconds(0.5f);
        await rig.Tap(Key.Q); await Seconds(0.8f);
        front.TakeDamage(100000); await Seconds(0.8f);
        rig.Check(rig.Unlocked, "the only other enemy is off screen: unlocked");

        var gone = New("gone", 0f);
        await Seconds(0.5f);
        await rig.Tap(Key.Q);
        Object.Destroy(gone.gameObject); await Seconds(0.5f);
        rig.Check(rig.Unlocked, "target object destroyed: unlocked, camera free");

        var runaway = New("runaway", 0f);
        await Seconds(0.5f);
        await rig.Tap(Key.Q);
        runaway.transform.position = rig.home + Vector3.forward * 20f; await Seconds(0.3f);
        rig.Check(rig.Unlocked, "target out of radius: unlocked");
        return rig.Result();
    }

    public static async Task<string> Resets()
    {
        using var rig = new Rig();
        await Load(rig, "Prologue");
        rig.TestIcon();

        // A spawned enemy brought in front of the player at the bonfire.
        var bonfire = Object.FindObjectsByType<Checkpoint>().First();
        var spot = bonfire.transform.position + Vector3.up * 0.2f;
        async Task<EnemyHealth> LockSpawned()
        {
            Teleport(rig, spot);
            await Look(rig);
            var enemy = Object.FindObjectsByType<EnemyHealth>().First(e => e.GetComponent<EnemyAI>() != null && !e.IsDead);
            var agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            var eye = spot + Vector3.up * Get<float>(rig.lockOn, "eyeHeight");
            for (var angle = 0; angle < 360; angle += 15)
            {
                var dir = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                enemy.transform.position = spot + dir * 3f;
                Physics.SyncTransforms();
                var point = enemy.transform.Find("LockOn").position;
                if (Physics.Linecast(eye, point, rig.lockOn.sightBlockers, QueryTriggerInteraction.Ignore)) continue;
                var move = rig.stats.GetComponent<ThirdPersonController>();
                typeof(ThirdPersonController).GetField("_cinemachineTargetYaw", Private).SetValue(move, (float)angle);
                await Seconds(1.5f);
                await rig.Tap(Key.Q);
                if (rig.Target == enemy.transform) return enemy;
                if (rig.Target != null) await rig.Tap(Key.Q);
            }
            throw new Exception("no clear spot near the bonfire");
        }

        var target = await LockSpawned();
        rig.stats.currentHealth = 1f;
        // The bonfire's own mesh can push the player off the spot: stand on it again before resting.
        Teleport(rig, spot);
        await Frames(10);
        rig.Check(rig.Target != null, "still locked at the bonfire");
        await rig.Tap(Key.E); await Seconds(1f);
        rig.Check(rig.stats.currentHealth > 1f && target == null && rig.Unlocked, $"rest while locked: rested={rig.stats.currentHealth > 1f} respawned={target == null} unlocked, camera free={rig.CameraFree}");

        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.enabled = false;
        await LockSpawned();
        rig.stats.TakeDamage(10000000f); await Frames(60); // the death screen stops game time
        var death = Object.FindAnyObjectByType<DeathScreenUI>(FindObjectsInactive.Include);
        var button = Get<GameObject>(death, "root").GetComponentInChildren<Button>();
        button.onClick.Invoke(); await Frames(60);
        rig.Check(Time.timeScale == 1f && rig.stats.currentHealth > 0f && rig.Unlocked, $"death while locked: respawned hp={rig.stats.currentHealth:F0}, camera free={rig.CameraFree}");

        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.enabled = false;
        await LockSpawned();
        await Load(rig, "Present");
        rig.icon = null;
        await Seconds(0.5f);
        rig.Check(rig.Unlocked, $"scene change while locked: new scene unlocked, camera free={rig.CameraFree}");
        return rig.Result();
    }

    public static async Task<string> Moves()
    {
        using var rig = new Rig();
        await Arena(rig);
        var enemy = Spawn(Regular[3], rig.home + Vector3.forward * 8f).transform;
        await Seconds(0.5f);
        await rig.Tap(Key.Q); await Seconds(0.8f);
        var p = rig.stats.transform;
        float Off() => Vector3.Angle(p.forward, Vector3.ProjectOnPlane(enemy.position - p.position, Vector3.up));

        var start = p.position;
        await rig.Pad(Vector2.right, Vector2.zero, 2); await Seconds(0.8f);
        rig.Check(rig.Target == enemy && p.position.x - start.x > 0.5f && Off() < 25f,
            $"strafe: moved {p.position.x - start.x:F1} m right, {Off():F0} deg off the target");

        var roll = rig.stats.GetComponent<PlayerRoll>();
        var id = Get<int>(roll, "_rollId");
        start = p.position;
        await rig.Pad(Vector2.right, Vector2.zero, 4, GamepadButton.East);
        await rig.Pad(Vector2.zero, Vector2.zero, 2); await Seconds(1.5f);
        rig.Check(Get<int>(roll, "_rollId") == id + 1 && rig.Target == enemy && p.position.x - start.x > 0.5f && Off() < 10f,
            $"roll: moved {p.position.x - start.x:F1} m right, then {Off():F0} deg off the target");

        var stamina = rig.stats.currentStamina;
        await rig.Pad(Vector2.zero, Vector2.zero, 4, GamepadButton.RightShoulder);
        await rig.Pad(Vector2.zero, Vector2.zero, 2);
        var spent = stamina - rig.stats.currentStamina;
        await Seconds(0.3f);
        rig.Check(spent > 0f && rig.Target == enemy && Off() < 10f, $"attack: stamina -{spent:F0}, {Off():F0} deg off the target");
        return rig.Result();
    }

    // Batch mode has no screen to capture, so the canvases are drawn by the camera for one frame.
    static void Picture(string path)
    {
        var camera = Camera.main;
        var canvases = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        var target = new RenderTexture(1280, 720, 24);
        var previous = camera.targetTexture;
        camera.targetTexture = target;
        foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = camera; c.planeDistance = camera.nearClipPlane + 0.05f; }
        Canvas.ForceUpdateCanvases();
        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = null;
        foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
        camera.targetTexture = previous;
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image);
        Object.Destroy(target);
    }
}
