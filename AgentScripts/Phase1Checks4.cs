// Phase 1e checks: input actions, gamepad, paused game, menus with a pad. Run each entry in a fresh Play session
// (scenes are loaded by the entry itself):
//   unity command script run --file AgentScripts/Phase1Checks4.cs --entry Phase1Checks4.<Name> --timeout 600
// Entries: Table, Attacks, Paused, PadOnly, Screens, Switching, SaveExit. PadOnly removes keyboard and mouse and puts them back.
// They write the real PlayerPrefs, so back the prefs file up first.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class Phase1Checks4
{
    sealed class Rig : IDisposable
    {
        readonly InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
        readonly InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
        public readonly Gamepad pad;
        public readonly List<string> errors = new List<string>();
        public Rig()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            if (Keyboard.current != null) InputSystem.EnableDevice(Keyboard.current);
            if (Mouse.current != null) InputSystem.EnableDevice(Mouse.current);
            pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.onBeforeUpdate += Feed;
            Application.logMessageReceived += OnLog;
            Time.captureDeltaTime = 1f / 30f;
        }
        public void Dispose()
        {
            InputSystem.onBeforeUpdate -= Feed;
            Application.logMessageReceived -= OnLog;
            Pending.Clear();
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            Time.captureDeltaTime = 0f;
        }
        void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + message);
        }
    }

    static readonly Queue<Action> Pending = new Queue<Action>();
    static void Feed()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        while (Pending.Count > 0) Pending.Dequeue()();
    }

    static async Task Frames(int n) { for (var i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }
    static async Task Seconds(float s) { var until = Time.time + s; while (Time.time < until) await Awaitable.NextFrameAsync(); }
    static void Queue(InputDevice device, GamepadState state) => Pending.Enqueue(() => InputSystem.QueueStateEvent(device, state));

    // One control, pressed or released: "k.e", "m.left", "p.south". Keys pressed together are kept.
    static readonly HashSet<Key> Keys = new HashSet<Key>();
    static MouseState mouse;
    static GamepadState padState;

    static void Set(Rig rig, string control, bool down)
    {
        var parts = control.Split('.');
        if (parts[0] == "k")
        {
            var key = (Key)Enum.Parse(typeof(Key), parts[1]);
            if (down) Keys.Add(key); else Keys.Remove(key);
            var state = new KeyboardState(Keys.ToArray());
            Pending.Enqueue(() => InputSystem.QueueStateEvent(Keyboard.current, state));
        }
        else if (parts[0] == "m")
        {
            mouse = mouse.WithButton((MouseButton)Enum.Parse(typeof(MouseButton), parts[1]), down);
            var state = mouse;
            Pending.Enqueue(() => InputSystem.QueueStateEvent(Mouse.current, state));
        }
        else
        {
            if (parts[1] == "LT") padState.leftTrigger = down ? 1f : 0f;
            else if (parts[1] == "RT") padState.rightTrigger = down ? 1f : 0f;
            else
            {
                var bit = 1u << (int)Enum.Parse(typeof(GamepadButton), parts[1]);
                padState.buttons = down ? padState.buttons | bit : padState.buttons & ~bit;
            }
            Queue(rig.pad, padState);
        }
    }

    static async Task Tap(Rig rig, string control, int held = 3)
    {
        Set(rig, control, true); await Frames(held); Set(rig, control, false); await Frames(3);
    }

    static async Task Sticks(Rig rig, Vector2 left, Vector2 right)
    {
        padState.leftStick = left; padState.rightStick = right;
        Queue(rig.pad, padState);
        await Frames(1);
    }

    static async Task Release(Rig rig)
    {
        Keys.Clear(); mouse = default; padState = default;
        if (Keyboard.current != null) Pending.Enqueue(() => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()));
        if (Mouse.current != null) Pending.Enqueue(() => InputSystem.QueueStateEvent(Mouse.current, new MouseState()));
        Queue(rig.pad, padState);
        await Frames(3);
    }

    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Get<T>(object o, string name) => (T)o.GetType().GetField(name, Private).GetValue(o);
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    static PlayerStats Player => Object.FindAnyObjectByType<PlayerStats>();
    static string Yes(bool ok) => ok ? "yes" : "NO";
    static string Verdict(bool ok) => ok ? "PASS" : "FAIL";
    static string Selected => EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
        ? EventSystem.current.currentSelectedGameObject.name : "none";

    static void Teleport(Vector3 pos, Quaternion? facing = null)
    {
        var c = Player.GetComponent<CharacterController>();
        c.enabled = false;
        Player.transform.SetPositionAndRotation(pos, facing ?? Player.transform.rotation);
        c.enabled = true;
        Physics.SyncTransforms();
    }

    static void Refill()
    {
        var p = Player;
        p.maxStamina = p.currentStamina = 100000f;
        p.maxHealth = 100000f; p.currentHealth = 50000f;
    }

    static async Task CloseStory()
    {
        foreach (var story in Object.FindObjectsByType<StorySequenceUI>())
            for (var i = 0; i < 30 && Time.timeScale == 0f; i++)
                story.GetType().GetMethod("HandleNext", Private).Invoke(story, null);
        await Frames(3);
    }

    // Prologue with the enemies off, the player at a free spot.
    static async Task<Vector3> LoadPrologue()
    {
        SaveSystem.ClearSave();
        SceneManager.LoadScene("Prologue");
        await Frames(20);
        await CloseStory();
        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.enabled = false;
        foreach (var b in Object.FindObjectsByType<BossAI>()) b.enabled = false;
        Player.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Refill();
        await Seconds(1.5f);
        return Player.transform.position;
    }

    // Render with the HUD: batch mode has no screen to capture, so the canvas is drawn by the camera for one frame.
    static void Picture(string path)
    {
        var camera = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        var temporary = camera == null ? new GameObject("PictureCamera").AddComponent<Camera>() : null;
        if (temporary != null) camera = temporary;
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
        Directory.CreateDirectory("Screenshots/phase1");
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image);
        if (temporary != null) Object.DestroyImmediate(temporary.gameObject);
        Object.Destroy(target);
    }

    // Every action on each device, judged by what the game does.
    public static async Task<string> Table()
    {
        using var rig = new Rig();
        var sb = new StringBuilder("| action | control | works |\n");
        await Release(rig);
        var home = await LoadPrologue();
        var p = Player;
        var roll = p.GetComponent<PlayerRoll>();
        var anim = p.GetComponent<Animator>();
        var lockOn = p.GetComponent<LockOnSystem>();
        var input = p.GetComponent<StarterAssetsInputs>();
        var facing = p.transform.rotation;
        void Row(string action, string control, bool ok, string note = "") => sb.AppendLine($"| {action} | {control} | {Yes(ok)} {note}|");
        async Task Reset()
        {
            await Release(rig);
            await Seconds(1.6f);
            Teleport(home, facing);
            Refill();
            await Frames(5);
        }

        foreach (var control in new[] { "k.W", "stick" })
        {
            await Reset();
            if (control == "stick") await Sticks(rig, Vector2.up, Vector2.zero); else Set(rig, control, true);
            await Seconds(0.8f);
            Row("Move", control, Vector3.Distance(p.transform.position, home) > 0.5f);
        }

        var yaw = typeof(ThirdPersonController).GetField("_cinemachineTargetYaw", Private);
        var move = p.GetComponent<ThirdPersonController>();
        await Reset();
        var y0 = (float)yaw.GetValue(move);
        Pending.Enqueue(() => InputSystem.QueueDeltaStateEvent(Mouse.current.delta, new Vector2(100f, 0f)));
        await Frames(3);
        Row("Look", "mouse", Mathf.Abs((float)yaw.GetValue(move) - y0) > 1f);
        await Reset();
        await Sticks(rig, Vector2.zero, Vector2.right);
        await Frames(5);
        y0 = (float)yaw.GetValue(move); var t0 = Time.time;
        await Frames(15);
        var speed = Mathf.DeltaAngle(y0, (float)yaw.GetValue(move)) / (Time.time - t0);
        Row("Look", "right stick", Mathf.Abs(speed) > 1f, $"({speed:F0} deg/s at full tilt) ");

        foreach (var control in new[] { "k.Space", "p.South" })
        {
            await Reset();
            var top = home.y;
            Set(rig, control, true);
            for (var i = 0; i < 20; i++) { await Frames(1); top = Mathf.Max(top, p.transform.position.y); }
            Row("Jump", control, top - home.y > 0.3f);
        }

        foreach (var control in new[] { "k.LeftShift", "p.LT", "p.LeftStick" })
        {
            await Reset();
            if (control.StartsWith("k")) Set(rig, "k.W", true); else await Sticks(rig, Vector2.up, Vector2.zero);
            await Seconds(0.6f);
            var walk = p.GetComponent<CharacterController>().velocity.magnitude;
            Set(rig, control, true);
            // Top speed, not the last one: the room is small and the player reaches a wall.
            var run = 0f;
            for (var i = 0; i < 24; i++) { await Frames(1); run = Mathf.Max(run, p.GetComponent<CharacterController>().velocity.magnitude); }
            Set(rig, control, false);
            await Frames(3);
            Row("Sprint", control, run > walk * 1.3f && !input.sprint, $"({walk:F1} to {run:F1} m/s) ");
        }

        foreach (var (action, controls, cost) in new[] { ("Light attack", "m.Left|p.RightShoulder", p.GetComponent<PlayerAttack>().attackStaminaCost),
                     ("Heavy attack", "k.LeftShift+m.Left|p.RT", p.GetComponent<PlayerAttack>().heavyAttackStaminaCost) })
            foreach (var control in controls.Split('|'))
            {
                await Reset();
                var before = p.currentStamina;
                var chord = control.Split('+');
                foreach (var c in chord) { Set(rig, c, true); await Frames(1); }
                await Frames(10);
                Row(action, control, Mathf.Approximately(before - p.currentStamina, cost), $"(stamina -{before - p.currentStamina:F0}) ");
            }

        foreach (var control in new[] { "m.Right", "p.LeftShoulder" })
        {
            await Reset();
            Set(rig, control, true);
            await Frames(10);
            var held = anim.GetBool("Blocking");
            Set(rig, control, false);
            await Frames(5);
            Row("Block", control, held && !anim.GetBool("Blocking"));
        }

        foreach (var control in new[] { "k.LeftAlt", "p.East" })
        {
            await Reset();
            var id = Get<int>(roll, "_rollId");
            await Tap(rig, control);
            Row("Roll", control, Get<int>(roll, "_rollId") == id + 1);
        }

        var enemy = Object.FindObjectsByType<EnemyAI>().OrderBy(e => Vector3.Distance(e.transform.position, home)).First();
        // Open floor 4 m from the enemy: a spot against a wall makes the game refuse the lock, rightly.
        var clear = Enumerable.Range(0, 24).Select(i => i * 15f).First(a =>
            UnityEngine.AI.NavMesh.SamplePosition(enemy.transform.position - Quaternion.Euler(0f, a, 0f) * Vector3.forward * 4f, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas)
            && !UnityEngine.AI.NavMesh.Raycast(enemy.transform.position, hit.position, out _, UnityEngine.AI.NavMesh.AllAreas));
        foreach (var control in new[] { "k.Q", "m.Middle", "p.RightStick" })
        {
            await Reset();
            Teleport(enemy.transform.position - Quaternion.Euler(0f, clear, 0f) * Vector3.forward * 4f + Vector3.up * 0.1f, Quaternion.Euler(0f, clear, 0f));
            yaw.SetValue(move, clear);
            await Seconds(2f);
            await Tap(rig, control);
            var target = lockOn.GetCurrentTarget();
            await Tap(rig, control);
            Row("Lock-on", control, target != null && lockOn.GetCurrentTarget() == null);
        }

        foreach (var control in new[] { "k.R", "p.North", "p.DpadUp" })
        {
            await Reset();
            p.RefillHeals();
            var before = p.CurrentHealCharges;
            await Tap(rig, control);
            Row("Heal", control, p.CurrentHealCharges == before - 1);
        }

        foreach (var control in new[] { "k.E", "p.West", "p.South" })
        {
            await Reset();
            var bonfire = Object.FindObjectsByType<Checkpoint>().First();
            Teleport(bonfire.transform.position + Vector3.up * 0.2f);
            await Frames(10);
            p.currentHealth = 1f;
            await Tap(rig, control);
            var rested = p.currentHealth > 1f;
            if (control == "p.South") Row("Interact (must not, South is Jump)", control, !rested);
            else Row("Interact", control, rested);
        }

        var pause = Find<PauseMenuUI>();
        var inventory = Find<CollectibleMenuUI>();
        foreach (var control in new[] { "k.Tab", "p.Select" })
        {
            await Reset();
            await Tap(rig, control);
            var open = inventory.IsOpen;
            await Tap(rig, control);
            Row("Inventory open/close", control, open && !inventory.IsOpen);
        }
        foreach (var control in new[] { "k.Escape", "p.Start" })
        {
            await Reset();
            await Tap(rig, control);
            var open = pause.IsPaused;
            await Tap(rig, control);
            Row("Pause open/close", control, open && !pause.IsPaused);
        }

        await Reset();
        var sw = GameInput.Find("SwitchTarget");
        Pending.Enqueue(() => InputSystem.QueueDeltaStateEvent(Mouse.current.scroll, new Vector2(0f, 1f)));
        var seen = 0f;
        for (var i = 0; i < 4; i++) { await Frames(1); seen = Mathf.Max(seen, Mathf.Abs(sw.ReadValue<float>())); }
        Row("SwitchTarget (unused)", "mouse wheel", seen > 0f);
        await Sticks(rig, Vector2.zero, Vector2.left);
        await Frames(3);
        Row("SwitchTarget (unused)", "right stick X", sw.ReadValue<float>() < -0.5f);

        await Release(rig);
        sb.AppendLine($"errors: {rig.errors.Count} {string.Join(" / ", rig.errors.Take(5))}");
        return sb.ToString();
    }

    // Shift + click and RT give one heavy attack; click and RB give one light attack.
    public static async Task<string> Attacks()
    {
        using var rig = new Rig();
        var sb = new StringBuilder();
        await Release(rig);
        await LoadPrologue();
        var p = Player;
        var attack = p.GetComponent<PlayerAttack>();
        var anim = p.GetComponent<Animator>();

        async Task Run(string label, float cost, params string[] chord)
        {
            await Release(rig);
            await Seconds(2.5f);
            Refill();
            var before = p.currentStamina;
            var states = new HashSet<string>();
            var low = before; // stamina regenerates during the window, so keep the lowest value
            foreach (var c in chord) { Set(rig, c, true); await Frames(2); low = Mathf.Min(low, p.currentStamina); }
            foreach (var c in chord.Reverse()) Set(rig, c, false);
            var until = Time.time + 2f;
            while (Time.time < until)
            {
                await Frames(1);
                low = Mathf.Min(low, p.currentStamina);
                foreach (var name in new[] { "Attack_1", "Attack_2", "Attack_3", "Attack_H_1", "Attack_H_2" })
                    if (anim.GetCurrentAnimatorStateInfo(1).IsName(name) || anim.GetCurrentAnimatorStateInfo(0).IsName(name)) states.Add(name);
            }
            var spent = before - low;
            sb.AppendLine($"{Verdict(Mathf.Approximately(spent, cost))} {label}: stamina -{spent:F0} (expected {cost:F0}) states {string.Join(",", states)}");
        }

        var light = attack.attackStaminaCost;
        var heavy = attack.heavyAttackStaminaCost;
        await Run("click", light, "m.Left");
        await Run("LShift then click", heavy, "k.LeftShift", "m.Left");
        await Run("RShift then click", heavy, "k.RightShift", "m.Left");
        await Run("click held, then Shift (light only)", light, "m.Left", "k.LeftShift");
        await Run("Shift alone", 0f, "k.LeftShift");
        await Run("RB", light, "p.RightShoulder");
        await Run("RT", heavy, "p.RT");

        sb.AppendLine($"errors: {rig.errors.Count} {string.Join(" / ", rig.errors.Take(5))}");
        return sb.ToString();
    }

    // With each pausing screen open nothing in the game reacts, and the closing press does nothing in the game.
    public static async Task<string> Paused()
    {
        using var rig = new Rig();
        var sb = new StringBuilder();
        await Release(rig);
        var home = await LoadPrologue();
        var p = Player;
        var roll = p.GetComponent<PlayerRoll>();
        var anim = p.GetComponent<Animator>();
        var lockOn = p.GetComponent<LockOnSystem>();
        var input = p.GetComponent<StarterAssetsInputs>();
        var pause = Find<PauseMenuUI>();
        var inventory = Find<CollectibleMenuUI>();
        var pauseRoot = Get<GameObject>(pause, "pauseRoot");
        var deathRoot = Get<GameObject>(Find<DeathScreenUI>(), "root");
        var story = Find<StorySequenceUI>();
        var storyRoot = Get<GameObject>(story, "root");

        // Next to a bonfire and an enemy, so that Interact and Lock-on would have something to do.
        var bonfire = Object.FindObjectsByType<Checkpoint>().First();
        Teleport(bonfire.transform.position + Vector3.up * 0.2f);
        await Seconds(1f);
        var spot = p.transform.position;

        string Snapshot() => $"{p.transform.position:F1} roll={Get<int>(roll, "_rollId")} st={p.currentStamina:F0} hp={p.currentHealth:F0} heals={p.CurrentHealCharges} lock={lockOn.GetCurrentTarget() != null} block={anim.GetBool("Blocking")} jump={input.jump}";

        // Gameplay controls that no menu uses to close or confirm.
        var controls = new[] { "k.E", "k.R", "k.Q", "k.Space", "k.LeftAlt", "m.Right", "m.Middle",
            "p.RightShoulder", "p.RT", "p.LeftShoulder", "p.West", "p.North", "p.RightStick", "p.LeftStick", "p.LT" };

        async Task NoReaction(string screen, params string[] extra)
        {
            p.currentHealth = 100f; p.RefillHeals();
            await Frames(3);
            var before = Snapshot();
            foreach (var c in controls.Concat(extra)) await Tap(rig, c, 2);
            var after = Snapshot();
            sb.AppendLine($"{Verdict(before == after && Time.timeScale == 0f)} {screen}, no reaction to {controls.Length + extra.Length} controls" + (before == after ? "" : $": {before} -> {after}"));
        }

        async Task Closes(string label, string control, Func<bool> open)
        {
            p.currentStamina = 100000f;
            await Frames(2);
            var id = Get<int>(roll, "_rollId");
            var st = p.currentStamina;
            var hp = p.currentHealth;
            var top = p.transform.position.y;
            var y = top;
            var jumped = false;
            Set(rig, control, true);
            await Frames(3);
            Set(rig, control, false);
            for (var i = 0; i < 20; i++) { await Frames(1); top = Mathf.Max(top, p.transform.position.y); jumped |= anim.GetBool("Jump"); }
            var closed = !open() && Time.timeScale == 1f;
            var quiet = Get<int>(roll, "_rollId") == id && !jumped && top - y < 0.2f && p.currentStamina >= st && p.currentHealth == hp;
            sb.AppendLine($"{Verdict(closed && quiet)} {label}: closed={closed} rolled={Get<int>(roll, "_rollId") != id} jumped={jumped} rise={top - y:F2} selectedAfter={Selected}");
        }

        foreach (var close in new[] { "p.East", "p.Start", "k.Escape" })
        {
            await Tap(rig, close == "k.Escape" ? "k.Escape" : "p.Start");
            sb.AppendLine($"pause open={pauseRoot.activeSelf} selected={Selected}");
            if (close == "p.East") await NoReaction("pause", "p.DpadUp");
            await Closes($"pause closed with {close}", close, () => pauseRoot.activeSelf);
        }

        foreach (var close in new[] { "p.East", "p.Select", "p.Start", "k.Tab" })
        {
            await Tap(rig, close == "k.Tab" ? "k.Tab" : "p.Select");
            sb.AppendLine($"inventory open={inventory.IsOpen} selected={Selected}");
            if (close == "p.East") await NoReaction("inventory", "p.South", "p.DpadUp");
            await Closes($"inventory closed with {close}", close, () => inventory.IsOpen);
        }

        p.TakeDamage(1000000f);
        await Frames(10);
        sb.AppendLine($"death open={deathRoot.activeSelf} selected={Selected}");
        await NoReaction("death", "p.East", "p.Start", "p.Select", "p.DpadUp", "k.Escape", "k.Tab");
        sb.AppendLine($"death still open={deathRoot.activeSelf} pause={pauseRoot.activeSelf} inv={inventory.IsOpen} selected={Selected}");
        await Tap(rig, "p.DpadDown");
        sb.AppendLine($"death on pad again selected={Selected}");
        await Tap(rig, "p.South");
        await Frames(10);
        sb.AppendLine($"{Verdict(!deathRoot.activeSelf && Time.timeScale == 1f)} death closed with A; jump={anim.GetBool("Jump")}");
        await Seconds(1.5f);

        var sequence = Get<StorySequenceData>(Find<PrologueBossTransition>(), "storySequence");
        story.ShowSequence(sequence, null);
        await Frames(5);
        sb.AppendLine($"story open={storyRoot.activeSelf} selected={Selected}");
        await NoReaction("story", "p.East", "p.Start", "p.Select", "k.Escape", "k.Tab");
        await Tap(rig, "p.DpadDown"); // back to the pad after the keys above: focus returns
        sb.AppendLine($"story on pad again selected={Selected}");
        for (var i = 1; i < sequence.slides.Count; i++) await Tap(rig, "p.South");
        await Closes("story closed with A", "p.South", () => storyRoot.activeSelf);

        // Alt-tab back into an open menu must not lock the cursor.
        await Tap(rig, "p.Start");
        input.SendMessage("OnApplicationFocus", true);
        await Frames(2);
        sb.AppendLine($"{Verdict(Cursor.lockState == CursorLockMode.None)} focus with pause open: cursor {Cursor.lockState}");
        await Tap(rig, "p.Start");

        sb.AppendLine($"errors: {rig.errors.Count} {string.Join(" / ", rig.errors.Take(5))}");
        return sb.ToString();
    }

    // No keyboard, no mouse: Main Menu to respawn.
    public static async Task<string> PadOnly()
    {
        var removed = InputSystem.devices.Where(d => d is Keyboard || d is Mouse).ToArray();
        foreach (var device in removed) InputSystem.RemoveDevice(device);
        using var rig = new Rig();
        var sb = new StringBuilder($"keyboard={Keyboard.current != null} mouse={Mouse.current != null}\n");
        try
        {
            Keys.Clear(); mouse = default; padState = default;
            SceneManager.LoadScene("Main Menu");
            await Frames(20);
            sb.AppendLine($"main menu selected={Selected}");
            Picture("Screenshots/phase1/1e-menu-pad.png");

            // Options and back, Load Game is skipped without a save.
            await Tap(rig, "p.DpadRight"); await Tap(rig, "p.DpadRight");
            sb.AppendLine($"after right x2: {Selected}");
            var menu = Find<MainMenuManager>();
            var options = Get<GameObject>(menu, "optionsPanel");
            for (var i = 0; i < 3 && Selected != "Optionsbutton"; i++) await Tap(rig, "p.DpadRight");
            await Tap(rig, "p.South");
            sb.AppendLine($"{Verdict(options.activeSelf)} options opened, selected={Selected}");
            Picture("Screenshots/phase1/1e-options-pad.png");
            var slider = EventSystem.current.currentSelectedGameObject?.GetComponent<Slider>();
            if (slider != null)
            {
                var value = slider.value;
                await Tap(rig, "p.DpadLeft");
                sb.AppendLine($"slider {value:F2} -> {slider.value:F2}");
                await Tap(rig, "p.DpadRight");
                slider.value = value;
            }
            await Tap(rig, "p.DpadDown");
            sb.AppendLine($"down from slider: {Selected}");
            await Tap(rig, "p.East");
            sb.AppendLine($"{Verdict(!options.activeSelf)} East left options, selected={Selected}");

            for (var i = 0; i < 4 && Selected != "NewGameButton"; i++) await Tap(rig, "p.DpadLeft");
            await Tap(rig, "p.South");
            await Frames(10);
            var presses = 0;
            for (; presses < 30 && SceneManager.GetActiveScene().name == "Main Menu"; presses++)
            {
                if (presses == 0) sb.AppendLine($"story selected={Selected}");
                await Tap(rig, "p.South");
            }
            await Frames(20);
            sb.AppendLine($"{Verdict(SceneManager.GetActiveScene().name != "Main Menu")} story done after {presses} A presses, scene={SceneManager.GetActiveScene().name} ts={Time.timeScale}");

            var p = Player;
            foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.enabled = false;
            p.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var scheme = p.GetComponent<PlayerInput>().currentControlScheme;
            await Seconds(2f);
            var home = p.transform.position;
            await Sticks(rig, Vector2.up, Vector2.zero);
            await Seconds(1f);
            await Sticks(rig, Vector2.zero, Vector2.zero);
            sb.AppendLine($"{Verdict(Vector3.Distance(home, p.transform.position) > 0.5f)} walked {Vector3.Distance(home, p.transform.position):F1} m, scheme={scheme}");

            await Seconds(1f);
            var st = p.currentStamina;
            await Tap(rig, "p.RightShoulder");
            sb.AppendLine($"{Verdict(p.currentStamina < st)} attack");
            await Seconds(3f);
            Set(rig, "p.LeftShoulder", true); await Frames(8);
            var blocking = p.GetComponent<Animator>().GetBool("Blocking");
            Set(rig, "p.LeftShoulder", false); await Frames(5);
            sb.AppendLine($"{Verdict(blocking)} block");
            var roll = p.GetComponent<PlayerRoll>();
            var id = Get<int>(roll, "_rollId");
            await Tap(rig, "p.East");
            sb.AppendLine($"{Verdict(Get<int>(roll, "_rollId") == id + 1)} roll");
            await Seconds(2f);

            var bonfire = Object.FindObjectsByType<Checkpoint>().First();
            Teleport(bonfire.transform.position + Vector3.up * 0.2f);
            await Frames(10);
            var prompts = Get<GameObject>(InteractionPromptUI.Instance, "root").GetComponentInChildren<TMP_Text>(true);
            sb.AppendLine($"prompt: {prompts.text}");
            p.currentHealth = 1f;
            await Tap(rig, "p.West");
            sb.AppendLine($"{Verdict(p.currentHealth == p.maxHealth)} rested, prompt: {prompts.text}");
            await Seconds(0.5f);
            Picture("Screenshots/phase1/1e-prompt-pad.png");

            var pause = Find<PauseMenuUI>();
            await Tap(rig, "p.Start");
            sb.AppendLine($"pause={pause.IsPaused} selected={Selected}");
            await Frames(5);
            Picture("Screenshots/phase1/1e-pause-pad.png");
            await Tap(rig, "p.Start");
            var inventory = Find<CollectibleMenuUI>();
            await Tap(rig, "p.Select");
            sb.AppendLine($"{Verdict(!pause.IsPaused && inventory.IsOpen)} pause closed, inventory open, selected={Selected}");
            await Tap(rig, "p.East");
            sb.AppendLine($"{Verdict(!inventory.IsOpen)} inventory closed");

            // Inventory with every item, opened twice: the list must scroll with the selection.
            var all = UnityEditor.AssetDatabase.FindAssets("t:CollectibleData")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<CollectibleData>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).ToList();
            foreach (var item in all.Where(a => !a.id.StartsWith("shard"))) CollectiblesInventory.Instance.AddCollectible(item);
            // Copies, so that the list overflows its view whatever the screen shape.
            foreach (var item in all.Where(a => !a.id.StartsWith("shard")).Take(8))
            {
                var copy = Object.Instantiate(item);
                copy.name = item.name + "_copy";
                var itemId = typeof(CollectibleData).GetField("itemId") ?? typeof(CollectibleData).GetField("itemId", Private);
                itemId.SetValue(copy, item.id + "_copy");
                CollectiblesInventory.Instance.AddCollectible(copy);
            }
            var content = Get<Transform>(inventory, "contentParent");
            for (var open = 0; open < 2; open++)
            {
                await Tap(rig, "p.Select");
                var first = Selected;
                for (var i = 0; i < content.childCount + 2; i++) await Tap(rig, "p.DpadDown", 2);
                var current = EventSystem.current.currentSelectedGameObject;
                var last = current != null && current.transform == content.GetChild(content.childCount - 1);
                var view = content.GetComponentInParent<ScrollRect>().viewport;
                var item = last ? RectTransformUtility.CalculateRelativeRectTransformBounds(view, current.transform) : default;
                last &= item.min.y >= view.rect.yMin - 6f && item.max.y <= view.rect.yMax + 6f;
                sb.AppendLine($"  content height {((RectTransform)content).rect.height:F0}, view {view.rect.height:F0}, selected y {item.min.y:F0}..{item.max.y:F0} of {view.rect.yMin:F0}..{view.rect.yMax:F0}");
                sb.AppendLine($"{Verdict(last)} inventory open {open + 1}: {content.childCount} items, first={first}, reaches the last={last}");
                if (open == 1) await Frames(3);
                if (open == 1)
                {
                    // Back to the top: the picture is 16:9, batch mode is not, and only the top is visible in both.
                    for (var i = 0; i < content.childCount + 2; i++) await Tap(rig, "p.DpadUp", 2);
                    Picture("Screenshots/phase1/1e-inventory-pad.png");
                }
                await Tap(rig, "p.South");
                await Tap(rig, "p.East");
            }

            p.TakeDamage(1000000f);
            await Frames(10);
            sb.AppendLine($"death selected={Selected}");
            Picture("Screenshots/phase1/1e-death-pad.png");
            await Tap(rig, "p.South");
            await Frames(15);
            sb.AppendLine($"{Verdict(Time.timeScale == 1f && p.currentHealth > 0f)} respawned hp={p.currentHealth:F0}");
        }
        catch (Exception e) { sb.AppendLine("FAIL " + e); }
        finally
        {
            foreach (var device in removed) InputSystem.AddDevice(device);
        }
        sb.AppendLine($"errors: {rig.errors.Count} {string.Join(" / ", rig.errors.Take(5))}");
        return sb.ToString();
    }

    // The screens PadOnly does not reach: Load Game panel, level complete window, final screen.
    public static async Task<string> Screens()
    {
        using var rig = new Rig();
        var sb = new StringBuilder();
        await Release(rig);
        await Tap(rig, "p.DpadDown");

        SceneManager.LoadScene("Main Menu");
        await Frames(20);
        var menu = Find<MainMenuManager>();
        var load = Get<GameObject>(menu, "loadGamePanel");
        load.SetActive(true);
        Get<GameObject>(menu, "menuBox").SetActive(false);
        await Frames(3);
        sb.AppendLine($"load panel selected={Selected}");
        await Tap(rig, "p.East");
        sb.AppendLine($"{Verdict(!load.activeSelf)} East left the load panel, selected={Selected}");

        SceneManager.LoadScene("Present");
        await Frames(20);
        await CloseStory();
        var complete = Find<LevelCompleteUI>();
        complete.GetType().GetField("storySequenceUI", Private).SetValue(complete, null);
        complete.Show();
        await Frames(5);
        sb.AppendLine($"{Verdict(Selected == "NextLevel")} level complete selected={Selected}");
        Picture("Screenshots/phase1/1e-level-complete-pad.png");
        await Tap(rig, "p.South");
        await Frames(20);
        sb.AppendLine($"{Verdict(SceneManager.GetActiveScene().name == "Future")} A goes on, scene={SceneManager.GetActiveScene().name}");

        SceneManager.LoadScene("Past");
        await Frames(20);
        await CloseStory();
        var final = Find<FinalGameController>();
        final.GetType().GetMethod("ShowFinalScreen", Private).Invoke(final, null);
        await Frames(5);
        sb.AppendLine($"{Verdict(Selected == "QuitGame")} final screen selected={Selected}");
        Time.timeScale = 1f;

        sb.AppendLine($"errors: {rig.errors.Count} {string.Join(" / ", rig.errors.Take(5))}");
        return sb.ToString();
    }

    // Pause, Save And Exit, then A on Main Menu must load the save, not erase it with New Game.
    public static async Task<string> SaveExit()
    {
        using var rig = new Rig();
        var sb = new StringBuilder();
        await Release(rig);
        string Calls() => EventSystem.current?.currentSelectedGameObject?.GetComponent<Button>() is Button b && b.onClick.GetPersistentEventCount() > 0
            ? b.onClick.GetPersistentMethodName(0) : "none";
        string Scene() => SceneManager.GetActiveScene().name;
        async Task ToSaveAndExit()
        {
            await Tap(rig, "p.Start");
            for (var i = 0; i < 6 && Calls() != "SaveAndExit"; i++) await Tap(rig, "p.DpadDown");
        }

        foreach (var held in new[] { false, true })
        {
            await LoadPrologue();
            var bonfire = Object.FindObjectsByType<Checkpoint>().First(c => c.name == "Bonfire (1)");
            Teleport(bonfire.transform.position + Vector3.up * 0.2f);
            await Frames(10);
            await Tap(rig, "p.West");
            var expected = bonfire.GetSpawnPosition();
            await Seconds(1f);
            await ToSaveAndExit();
            sb.AppendLine($"pause selected={Selected} calls {Calls()}");
            if (held)
            {
                Set(rig, "p.South", true);
                await Frames(60);
                sb.AppendLine($"{Verdict(Scene() == "Main Menu" && Calls() == "OpenLoadGame" && SaveSystem.HasSave())} A held for 60 frames: scene={Scene()} selected={Selected} save={SaveSystem.HasSave()}");
                Set(rig, "p.South", false);
                await Frames(5);
                sb.AppendLine($"{Verdict(Scene() == "Main Menu")} after release: scene={Scene()}");
                // The mouse keeps its old behaviour: nothing is selected for it.
                Pending.Enqueue(() => InputSystem.QueueDeltaStateEvent(Mouse.current.delta, new Vector2(10f, 0f)));
                await Frames(3);
                sb.AppendLine($"{Verdict(Selected == "none")} mouse moved: selected={Selected}");
            }
            else
            {
                for (var i = 0; i < 3; i++) await Tap(rig, "p.South", 2);
                await Frames(60);
                var d = Vector3.Distance(Player.transform.position, expected);
                sb.AppendLine($"{Verdict(SaveSystem.HasSave() && Scene() == "Prologue" && d < 1.5f)} A three times: save={SaveSystem.HasSave()} scene={Scene()} distance from bonfire={d:F2}");
            }
        }

        SaveSystem.ClearSave();
        SceneManager.LoadScene("Main Menu");
        await Frames(20);
        await Tap(rig, "p.DpadUp");
        var first = Calls();
        await Tap(rig, "p.South");
        var story = Get<GameObject>(Find<StorySequenceUI>(), "root");
        sb.AppendLine($"{Verdict(first == "NewGame" && story.activeSelf)} no save: first={first}, A opens the New Game story={story.activeSelf}");
        sb.AppendLine($"errors: {rig.errors.Count} {string.Join(" / ", rig.errors.Take(5))}");
        return sb.ToString();
    }

    // Changing device in the middle of play: control scheme, prompts, HUD hint, camera, first press.
    public static async Task<string> Switching()
    {
        using var rig = new Rig();
        var sb = new StringBuilder();
        await Release(rig);
        var home = await LoadPrologue();
        var p = Player;
        var player = p.GetComponent<PlayerInput>();
        var roll = p.GetComponent<PlayerRoll>();
        var move = p.GetComponent<ThirdPersonController>();
        var yaw = typeof(ThirdPersonController).GetField("_cinemachineTargetYaw", Private);
        var bonfire = Object.FindObjectsByType<Checkpoint>().First();
        var hint = InteractionPromptUI.Instance.transform.root.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.text == "[R]" || t.text == "[Y]");
        var label = Get<GameObject>(InteractionPromptUI.Instance, "root").GetComponentInChildren<TMP_Text>(true);

        async Task State(string after, bool pad)
        {
            await Frames(3);
            var y0 = (float)yaw.GetValue(move);
            if (pad) { await Sticks(rig, Vector2.zero, Vector2.right); await Frames(6); await Sticks(rig, Vector2.zero, Vector2.zero); }
            else { Pending.Enqueue(() => InputSystem.QueueDeltaStateEvent(Mouse.current.delta, new Vector2(100f, 0f))); await Frames(6); }
            var turned = Mathf.DeltaAngle(y0, (float)yaw.GetValue(move));
            var ok = player.currentControlScheme == (pad ? "Gamepad" : "KeyboardMouse") && label.text.StartsWith(pad ? "[X]" : "[E]")
                     && hint != null && hint.text == (pad ? "[Y]" : "[R]") && Mathf.Abs(turned) > 1f;
            sb.AppendLine($"{Verdict(ok)} {after}: scheme={player.currentControlScheme} prompt='{label.text}' heal hint='{hint?.text}' camera turned {turned:F0} deg");
        }

        Teleport(bonfire.transform.position + Vector3.up * 0.2f);
        await Seconds(1f);
        await Tap(rig, "k.LeftShift");
        await State("keyboard", false);
        for (var i = 0; i < 2; i++)
        {
            await Tap(rig, "p.LeftStick");
            await State("pad", true);
            await Tap(rig, "k.LeftShift");
            await State("keyboard", false);
        }

        // The very first press on the other device must already act.
        foreach (var control in new[] { "p.East", "k.LeftAlt", "p.East" })
        {
            await Seconds(1.6f);
            Refill();
            var id = Get<int>(roll, "_rollId");
            await Tap(rig, control);
            sb.AppendLine($"{Verdict(Get<int>(roll, "_rollId") == id + 1)} first press {control} rolls (scheme {player.currentControlScheme})");
        }

        // A tutorial text follows the device while it is on screen.
        var text = Get<TMP_Text>(TutorialHUDUI.Instance, "contentText");
        foreach (var trigger in Object.FindObjectsByType<TutorialMessageTrigger>())
        {
            TutorialHUDUI.Instance.Show("Tutorial", Get<string>(trigger, "content"));
            await Tap(rig, "p.LeftStick");
            var padText = text.text;
            await Tap(rig, "k.LeftShift");
            if (padText != text.text) sb.AppendLine($"tutorial on pad: {padText.Replace("\n", " ")}");
        }

        await Release(rig);
        sb.AppendLine($"errors: {rig.errors.Count} {string.Join(" / ", rig.errors.Take(5))}");
        return sb.ToString();
    }
}
