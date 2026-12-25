// Phase 1g checks: checkpoint after load, menu pause rule, look sensitivity, player tag. Start each entry in a fresh
// Play session from Main Menu (scenes are loaded by the entry itself):
//   unity command script run --file AgentScripts/Phase1Checks2.cs --entry Phase1Checks2.<Name> --timeout 300
// They write the real PlayerPrefs (Checkpoint deletes the save), so back the prefs file up first.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class Phase1Checks2
{
    // Same input plumbing as FlowCheck: events are queued from onBeforeUpdate so the game's update consumes them.
    sealed class Session : IDisposable
    {
        readonly InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
        readonly InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
        public Session()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.EnableDevice(Keyboard.current); InputSystem.EnableDevice(Mouse.current);
            InputSystem.onBeforeUpdate += Feed;
            Time.captureDeltaTime = 1f / 30f;
        }
        public void Dispose()
        {
            InputSystem.onBeforeUpdate -= Feed;
            Pending.Clear();
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            InputSystem.QueueStateEvent(Mouse.current, new MouseState());
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            Time.captureDeltaTime = 0f;
        }
    }

    static readonly Queue<Action> Pending = new Queue<Action>();
    static void Feed()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        while (Pending.Count > 0) Pending.Dequeue()();
    }

    static async Task Frames(int n) { for (var i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }
    static void Keys(params Key[] keys) => Pending.Enqueue(() => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)));
    static void Mouses(MouseState state) => Pending.Enqueue(() => InputSystem.QueueStateEvent(Mouse.current, state));
    static async Task Tap(Key key) { Keys(key); await Frames(3); Keys(); await Frames(3); }
    static async Task Click() { Mouses(new MouseState().WithButton(MouseButton.Left, true)); await Frames(3); Mouses(new MouseState()); await Frames(3); }

    static PlayerStats Player => Object.FindAnyObjectByType<PlayerStats>();
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    static object Field(object target, string name) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    static string Verdict(bool ok) => ok ? "PASS" : "FAIL";

    static async Task Load(string scene)
    {
        SceneManager.LoadScene(scene);
        await Frames(20);
    }

    static void Teleport(Vector3 pos)
    {
        var c = Player.GetComponent<CharacterController>();
        c.enabled = false;
        Player.transform.position = pos;
        c.enabled = true;
        Physics.SyncTransforms();
    }

    static async Task Die()
    {
        Player.TakeDamage(100000f);
        await Frames(5);
    }

    static async Task Respawn()
    {
        ((Button)Field(Find<DeathScreenUI>(), "respawnButton")).onClick.Invoke();
        await Frames(10);
    }

    // Save at a bonfire, go to Main Menu, Load Game, die: the player must come back at that bonfire.
    public static async Task<string> Checkpoint()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        foreach (var name in new[] { "Bonfire", "Bonfire (1)", null })
        {
            SaveSystem.ClearSave();
            await Load("Prologue");
            Vector3 expected;
            if (name != null)
            {
                var bonfire = Object.FindObjectsByType<Checkpoint>().First(c => c.name == name);
                bonfire.Activate();
                expected = bonfire.GetSpawnPosition();
            }
            else
            {
                // No bonfire used: the save holds the default spawn and must keep doing so.
                SaveSystem.SaveGame();
                expected = CheckpointManager.Instance.GetRespawnPosition();
            }
            await Load("Main Menu");
            Object.FindAnyObjectByType<MainMenuManager>().OpenLoadGame();
            await Frames(30);
            var loaded = Flat(Player.transform.position, expected);
            Teleport(expected + new Vector3(3f, 0.1f, 3f));
            await Frames(5);
            await Die();
            await Respawn();
            var d = Flat(Player.transform.position, expected);
            sb.AppendLine($"{Verdict(loaded < 0.5f && d < 0.5f)} {name ?? "no bonfire"}: saved={expected.ToString("F2")} loadedDist={loaded:F2} respawn={Player.transform.position.ToString("F2")} respawnDist={d:F2}");
        }
        return sb.ToString();
    }

    public static async Task<string> Menus()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        SaveSystem.ClearSave();
        await Load("Prologue");
        var pause = Find<PauseMenuUI>();
        var inventory = Find<CollectibleMenuUI>();
        var pauseRoot = (GameObject)Field(pause, "pauseRoot");
        var deathRoot = (GameObject)Field(Find<DeathScreenUI>(), "root");
        var story = Find<StorySequenceUI>();
        var storyRoot = (GameObject)Field(story, "root");

        string State() => $"ts={Time.timeScale} cursor={Cursor.visible}/{Cursor.lockState} pause={pauseRoot.activeSelf} inv={inventory.IsOpen}";
        bool Consistent()
        {
            var open = pauseRoot.activeSelf || inventory.IsOpen || deathRoot.activeSelf || storyRoot.activeSelf;
            return (Time.timeScale == 0f) == open && Cursor.visible == open && !(pauseRoot.activeSelf && inventory.IsOpen);
        }
        async Task Run(string label, params Key[] keys)
        {
            var steps = new List<string>();
            var ok = true;
            foreach (var key in keys)
            {
                await Tap(key);
                ok &= Consistent();
                steps.Add($"{(key == Key.Escape ? "Esc" : "Tab")}[{State()}]");
            }
            sb.AppendLine($"{Verdict(ok)} {label}: {string.Join(" ", steps)}");
        }
        void Reset()
        {
            if (inventory.IsOpen) inventory.CloseMenu();
            if (pauseRoot.activeSelf) pause.ResumeGame();
        }

        await Run("Esc Esc", Key.Escape, Key.Escape); Reset();
        await Run("Tab Tab", Key.Tab, Key.Tab); Reset();
        await Run("Tab Esc", Key.Tab, Key.Escape); Reset();
        await Run("Esc Tab Tab", Key.Escape, Key.Tab, Key.Tab); Reset();
        await Run("Esc Tab Esc", Key.Escape, Key.Tab, Key.Escape); Reset();

        await Die();
        await Run("death screen", Key.Escape, Key.Escape, Key.Tab, Key.Tab);
        Reset();
        await Respawn();
        if (deathRoot.activeSelf) sb.AppendLine("FAIL death screen still open");

        var sequence = (StorySequenceData)Field(Find<PrologueBossTransition>(), "storySequence");
        story.ShowSequence(sequence, null);
        await Frames(3);
        await Run("story screen", Key.Escape, Key.Escape, Key.Tab, Key.Tab);
        Reset();
        return sb.ToString();
    }

    // Attack and lock-on must ignore input while paused, and still work afterwards.
    public static async Task<string> PausedInput()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        SaveSystem.ClearSave();
        await Load("Prologue");
        var player = Player;
        var attack = player.GetComponent<PlayerAttack>();
        var lockOn = player.GetComponent<LockOnSystem>();
        var enemy = Object.FindObjectsByType<EnemyAI>().OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).First();
        enemy.enabled = false;
        player.maxHealth = player.currentHealth = 5000f;
        // Open floor 4 m from the enemy: a spot against a wall makes the game refuse the lock, rightly.
        var clear = Enumerable.Range(0, 24).Select(i => i * 15f).First(a =>
            UnityEngine.AI.NavMesh.SamplePosition(enemy.transform.position - Quaternion.Euler(0f, a, 0f) * Vector3.forward * 4f, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas)
            && !UnityEngine.AI.NavMesh.Raycast(enemy.transform.position, hit.position, out var wall, UnityEngine.AI.NavMesh.AllAreas));
        Teleport(enemy.transform.position - Quaternion.Euler(0f, clear, 0f) * Vector3.forward * 4f + Vector3.up * 0.1f);
        player.transform.rotation = Quaternion.Euler(0f, clear, 0f);
        // Point the camera at the enemy, because lock-on only takes targets on screen.
        var controller = player.GetComponent<ThirdPersonController>();
        controller.GetType().GetField("_cinemachineTargetYaw", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, clear);
        await Frames(60);

        var pause = Find<PauseMenuUI>();
        pause.OpenPauseMenu();
        player.RestoreFull();
        var stamina = player.currentStamina;
        await Click();
        await Tap(Key.Q);
        var pausedStamina = player.currentStamina;
        var pausedTarget = lockOn.GetCurrentTarget();
        sb.AppendLine($"{Verdict(pausedStamina == stamina)} paused click: stamina {stamina}->{pausedStamina}");
        sb.AppendLine($"{Verdict(pausedTarget == null)} paused Q: target={(pausedTarget ? pausedTarget.name : "none")}");
        if (pausedTarget) await Tap(Key.Q);
        pause.ResumeGame();
        await Frames(30);

        await Tap(Key.Q);
        var target = lockOn.GetCurrentTarget();
        sb.AppendLine($"{Verdict(target != null)} unpaused Q: target={(target ? target.name : "none")}");
        player.RestoreFull();
        stamina = player.currentStamina;
        await Click();
        sb.AppendLine($"{Verdict(player.currentStamina < stamina)} unpaused click: stamina {stamina}->{player.currentStamina:F0}");
        return sb.ToString();
    }

    // Degrees of camera yaw and pitch per mouse unit. The first line uses whatever the prefs hold, so a second run
    // in a new Play session shows that the value survives a restart.
    public static async Task<string> Sensitivity()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        var stored = PlayerPrefs.HasKey("LookSensitivity") ? GameSettings.LookSensitivity.ToString("F2") : "no key";
        SaveSystem.ClearSave();
        await Load("Prologue");
        var controller = Player.GetComponent<ThirdPersonController>();
        float Read(string name) => (float)Field(controller, name);
        var values = new float?[] { null, 1f, 2f, 0.5f };
        foreach (var value in values)
        {
            if (value.HasValue) GameSettings.LookSensitivity = value.Value;
            await Frames(10);
            var yaw = Read("_cinemachineTargetYaw");
            var pitch = Read("_cinemachineTargetPitch");
            Mouses(new MouseState { delta = new Vector2(20f, 4f) });
            await Frames(3);
            Mouses(new MouseState());
            await Frames(3);
            var scheme = Player.GetComponent<PlayerInput>().currentControlScheme;
            sb.AppendLine($"sensitivity={(value.HasValue ? value.Value.ToString("F2") : "from prefs: " + stored)} scheme={scheme} yawPerUnit={(Read("_cinemachineTargetYaw") - yaw) / 20f:F4} pitchPerUnit={(Read("_cinemachineTargetPitch") - pitch) / 4f:F4}");
        }
        GameSettings.LookSensitivity = 2f;
        GameSettings.Save();
        return sb.ToString();
    }

    // Past, loaded five times: every enemy must target the object that holds PlayerStats.
    public static async Task<string> PastTargets()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        SaveSystem.ClearSave();
        for (var load = 1; load <= 5; load++)
        {
            await Load("Main Menu");
            await Load("Past");
            var real = Player.transform;
            var enemies = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)
                .Where(m => m is EnemyAI || m is BossSkeletonAI || m is BossInfinianAI || m is BossAmberDragonkinAI)
                .Select(m => (m.name, target: (Transform)m.GetType().GetField("player").GetValue(m), active: m.isActiveAndEnabled))
                .ToArray();
            var found = enemies.Where(e => e.active).ToArray();
            var wrong = found.Where(e => e.target != real).ToArray();
            sb.AppendLine($"{Verdict(found.Length > 0 && wrong.Length == 0)} load {load}: tagged={GameObject.FindGameObjectsWithTag("Player").Length} activeEnemies={found.Length} wrongTarget={wrong.Length} [{string.Join(", ", enemies.Select(e => $"{e.name}>{(e.target ? e.target.name : "unset")}{(e.active ? "" : "(inactive)")}"))}]");
        }
        return sb.ToString();
    }
}
