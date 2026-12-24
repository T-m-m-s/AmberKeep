// Runtime-only play-through checks with queued Input System events. Each entry runs in a live Play session:
//   unity command script run --file AgentScripts/FlowCheck.cs --entry FlowCheck.<Name> --timeout 300
// NewGame and Load start from Main Menu. It writes the real PlayerPrefs, so back them up first.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class FlowCheck
{
    // Lets queued input reach an unfocused editor and keeps game time steady; both restored on dispose.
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
            Time.captureDeltaTime = 1f / 15f; // coarse: a hidden Game view ticks about once a second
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

    static string Done(StringBuilder sb)
    {
        if (Taps.Count > 0) sb.AppendLine("taps: " + string.Join("; ", Taps));
        System.IO.Directory.CreateDirectory("Logs");
        System.IO.File.AppendAllText("Logs/flow.txt", sb.ToString());
        return sb.ToString();
    }

    // Queued from onBeforeUpdate so the game's own input update consumes it: an unfocused editor's update can take it first.
    static readonly Queue<Action> Pending = new Queue<Action>();
    static void Feed()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        while (Pending.Count > 0) Pending.Dequeue()();
    }
    static void Keys(params Key[] keys) => Pending.Enqueue(() => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)));
    static void Buttons(bool left, bool right) => Pending.Enqueue(() => InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right)));
    // n is in thirtieths of a second of game time.
    static async Task Frames(int n) { for (var i = 0; i < Math.Max(2, n / 2); i++) await Awaitable.NextFrameAsync(); }
    static readonly List<string> Taps = new List<string>();
    static async Task Tap(Key key)
    {
        Keys(key);
        var seen = -1;
        for (var i = 0; i < 6 && seen < 0; i++) { await Awaitable.NextFrameAsync(); if (Keyboard.current[key].isPressed) seen = i; }
        await Frames(2); Keys(); await Frames(2);
        Taps.Add($"{key}@{seen} enabled={Keyboard.current.enabled} frame={Time.frameCount} ts={Time.timeScale}");
    }
    static string Scene => SceneManager.GetActiveScene().name;
    static PlayerStats Player => Object.FindAnyObjectByType<PlayerStats>();
    static T Get<T>() where T : Component => Player.GetComponent<T>();

    static void Teleport(Vector3 pos, Vector3 lookAt)
    {
        var c = Get<CharacterController>();
        c.enabled = false;
        var flat = lookAt - pos; flat.y = 0;
        Player.transform.SetPositionAndRotation(pos, flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat) : Player.transform.rotation);
        c.enabled = true;
        Physics.SyncTransforms();
    }

    static Button ButtonCalling(string method) => Object.FindObjectsByType<Button>(FindObjectsInactive.Include)
        .First(b => Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentMethodName(i) == method));

    static async Task WaitScene(string name)
    {
        for (var i = 0; i < 600 && Scene != name; i++) await Awaitable.NextFrameAsync();
        await Frames(30);
    }

    static string Inventory => CollectiblesInventory.Instance ? "[" + string.Join(",", CollectiblesInventory.Instance.GetCollectedIds()) + "]" : "no inventory";

    static string Saved => $"saved scene={SaveSystem.GetSavedScene()} pos={SaveSystem.GetSavedPosition()} collectibles=[{string.Join(",", SaveSystem.GetSavedCollectibleIds())}] hasSave={SaveSystem.HasSave()}";

    public static async Task<string> NewGame()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        await Frames(5);
        var button = ButtonCalling("NewGame");
        sb.AppendLine($"start scene={Scene} button={button.name} active={button.isActiveAndEnabled}; {Saved}");
        button.onClick.Invoke();
        await Frames(3);
        var clicks = 0;
        while (Scene == "Main Menu" && clicks < 30)
        {
            // The story's button is wired in code, so take the reference the component holds.
            var story = Object.FindAnyObjectByType<StorySequenceUI>();
            var next = new UnityEditor.SerializedObject(story).FindProperty("nextButton").objectReferenceValue as Button;
            next.onClick.Invoke();
            clicks++;
            await Frames(3);
        }
        await WaitScene("Prologue");
        sb.AppendLine($"storyClicks={clicks} scene={Scene} timeScale={Time.timeScale} player={Player.transform.position} hp={Player.currentHealth} {Inventory} inputDevices kb={Keyboard.current != null} mouse={Mouse.current != null}");
        return Done(sb);
    }

    static async Task<string> Watch(int frames, Func<string> sample)
    {
        var seen = new List<string>();
        for (var i = 0; i < frames / 2; i++)
        {
            await Awaitable.NextFrameAsync();
            var s = sample();
            if (seen.Count == 0 || seen[^1] != s) seen.Add(s);
        }
        return string.Join(" > ", seen.Take(12));
    }

    static string AttackState(Animator a)
    {
        var names = new[] { "Attack_1", "Attack_2", "Attack_3", "Attack_H_1", "Attack_H_2" };
        for (var layer = 0; layer < 2; layer++)
            foreach (var n in names)
                if (a.GetCurrentAnimatorStateInfo(layer).IsName(n)) return n;
        return "none";
    }

    public static async Task<string> Controls()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        var player = Player;
        var anim = Get<Animator>();
        var attack = Get<PlayerAttack>();
        var roll = Get<PlayerRoll>();
        await Frames(30);

        var p0 = player.transform.position;
        Keys(Key.W); await Frames(30); var moveValue = Get<StarterAssetsInputs>().move; Keys(); await Frames(20);
        sb.AppendLine($"move(W 1 s): input={moveValue} distance={Vector3.Distance(p0, player.transform.position):F2}");

        foreach (var heavy in new[] { false, true })
        {
            player.RestoreFull(); await Frames(45);
            var stamina = player.currentStamina;
            var keys = heavy ? new[] { Key.LeftShift } : new Key[0];
            Keys(keys); await Frames(2); Buttons(true, false); await Frames(2); Buttons(false, false);
            var box = false;
            var states = await Watch(60, () => { box |= attack.swordCollider.enabled; return AttackState(anim); });
            Keys();
            sb.AppendLine($"{(heavy ? "heavy" : "light")} attack: states={states} swordColliderOpened={box} stamina {stamina:F0}->{player.currentStamina:F0}");
        }

        await Frames(60); player.RestoreFull();
        var r0 = player.transform.position;
        var rolled = false;
        Keys(Key.LeftAlt); await Frames(2); Keys();
        await Watch(45, () => { rolled |= roll.IsRolling; return ""; });
        sb.AppendLine($"roll(LeftAlt): IsRolling seen={rolled} distance={Vector3.Distance(r0, player.transform.position):F2} stillRolling={roll.IsRolling}");

        await Frames(30);
        Buttons(false, true); await Frames(20); var blocking = anim.GetBool("Blocking"); Buttons(false, false); await Frames(20);
        sb.AppendLine($"block(right button): Blocking held={blocking} released={anim.GetBool("Blocking")}");

        player.currentHealth = 50; var charges = player.CurrentHealCharges;
        await Tap(Key.R); await Frames(30);
        sb.AppendLine($"heal(R): health 50->{player.currentHealth} charges {charges}->{player.CurrentHealCharges}");

        var enemy = Object.FindObjectsByType<EnemyAI>().OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).First();
        NavMesh.SamplePosition(enemy.transform.position + enemy.transform.forward * 8f, out var hit, 6f, NavMesh.AllAreas);
        player.maxHealth = player.currentHealth = 5000;
        Teleport(hit.position + Vector3.up * 0.1f, enemy.transform.position);
        await Frames(20);
        var lockOn = Get<LockOnSystem>();
        await Tap(Key.Q); await Frames(10);
        var target = lockOn.GetCurrentTarget();
        sb.AppendLine($"lock on(Q) near {enemy.name} d={Vector3.Distance(player.transform.position, enemy.transform.position):F1}: target={(target ? target.name : "none")}");
        await Tap(Key.Q); await Frames(10);
        sb.AppendLine($"unlock(Q): target={(lockOn.GetCurrentTarget() ? "still set" : "none")}");
        return Done(sb);
    }

    // Any level with regular enemies.
    public static async Task<string> Enemy()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        var player = Player;
        await Frames(10);
        var enemy = Object.FindObjectsByType<EnemyAI>().Where(e => Mathf.Abs(e.transform.position.y) < 1f)
            .OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).First();
        var agent = enemy.GetComponent<NavMeshAgent>();
        var health = enemy.GetComponent<EnemyHealth>();
        NavMeshHit hit = default;
        for (var a = 0; a < 360; a += 45)
        {
            var want = enemy.transform.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 10f;
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(want, out hit, 1.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(enemy.transform.position, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) break;
        }
        player.maxHealth = player.currentHealth = 5000;
        Teleport(hit.position + Vector3.up * 0.1f, enemy.transform.position);
        var start = enemy.transform.position;
        var startDistance = Vector3.Distance(start, player.transform.position);
        var states = new List<string>();
        var onMesh = agent.isOnNavMesh;
        var minDistance = startDistance;
        var weapons = enemy.GetComponentsInChildren<EnemyWeaponDamage>(true).Select(w => w.GetComponent<Collider>()).ToList();
        var body = player.GetComponent<CharacterController>();
        var logs = new List<string>();
        Application.LogCallback onLog = (m, t, k) => { if (m.Contains("subito") || m.Contains("PARATO") || m.Contains("vuoto")) logs.Add(m); };
        Application.logMessageReceived += onLog;
        int weaponOn = 0, attacks = 0; float gap = 999; var wasAttacking = false; var clips = new List<string>();
        for (var f = 0; f < 450 && player.currentHealth >= 5000; f++)
        {
            await Awaitable.NextFrameAsync();
            if (states.Count == 0 || states[^1] != enemy.currentState.ToString()) states.Add(enemy.currentState.ToString());
            minDistance = Mathf.Min(minDistance, Vector3.Distance(enemy.transform.position, player.transform.position));
            var anim = enemy.GetComponent<Animator>();
            var clip = string.Join("+", anim.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name));
            var attacking = clip.IndexOf("attack", StringComparison.OrdinalIgnoreCase) >= 0;
            if (attacking && !wasAttacking) { attacks++; if (!clips.Contains(clip)) clips.Add(clip); }
            wasAttacking = attacking;
            foreach (var w in weapons.Where(w => w.enabled))
            {
                weaponOn++;
                var chest = body.bounds.center;
                gap = Mathf.Min(gap, Vector3.Distance(w.bounds.ClosestPoint(chest), chest));
            }
        }
        Application.logMessageReceived -= onLog;
        sb.AppendLine($"attack clips started={attacks} [{string.Join(",", clips)}] weaponColliders={weapons.Count} framesEnabled={weaponOn} closestGapToChest={gap:F2} damageLogs={logs.Count}");
        sb.AppendLine($"{enemy.name}: onNavMesh={onMesh} states={string.Join(">", states)} distance {startDistance:F1}->{minDistance:F1} walked={Vector3.Distance(start, enemy.transform.position):F1} playerDamage={5000 - player.currentHealth}");

        var enemyHp = new List<int> { health.currentHealth };
        var swings = 0;
        for (var f = 0; f < 450 && health && !health.IsDead; f++)
        {
            if (f % 15 == 0)
            {
                player.currentHealth = 5000; player.RestoreFull();
                var away = player.transform.position - enemy.transform.position; away.y = 0;
                Teleport(enemy.transform.position + away.normalized * 2f + Vector3.up * 0.05f, enemy.transform.position);
                Buttons(true, false); swings++;
            }
            if (f % 15 == 2) Buttons(false, false);
            await Awaitable.NextFrameAsync();
            if (health && health.currentHealth != enemyHp[^1]) enemyHp.Add(health.currentHealth);
        }
        var dead = !health || health.IsDead;
        var deathLog = $"enemy health {string.Join(">", enemyHp)} swings={swings} dead={dead}";
        await Frames(150);
        sb.AppendLine($"{deathLog} destroyedAfterDeath={!health}");
        return Done(sb);
    }

    // Present or Future.
    public static async Task<string> Boss()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        var player = Player;
        await Frames(10);
        var boss = Object.FindObjectsByType<EnemyHealth>().First(e => e.name.StartsWith("Boss"));
        var anim = boss.GetComponent<Animator>();
        var trigger = Object.FindAnyObjectByType<BossRoomTrigger>();
        var hud = Object.FindAnyObjectByType<BossHealthHUD>(FindObjectsInactive.Include);
        var so = new UnityEditor.SerializedObject(trigger);
        var bar = so.FindProperty("bossHealthBarUI").objectReferenceValue as GameObject;
        var barBefore = bar && bar.activeInHierarchy;
        player.maxHealth = player.currentHealth = 100000;
        Teleport(trigger.GetComponent<Collider>().bounds.center, boss.transform.position);
        await Frames(15);
        sb.AppendLine($"{boss.name}: trigger {trigger.name} healthBar before={barBefore} after={(bar && bar.activeInHierarchy)}");
        Teleport(boss.transform.position + boss.transform.forward * 9f + Vector3.up * 0.1f, boss.transform.position);
        var start = boss.transform.position;
        var states = new List<int>();
        float travelled = 0; var last = start;
        for (var f = 0; f < 450; f++)
        {
            await Awaitable.NextFrameAsync();
            travelled += Vector3.Distance(last, boss.transform.position); last = boss.transform.position;
            var h = anim.GetCurrentAnimatorStateInfo(0).shortNameHash;
            if (states.Count == 0 || states[^1] != h) states.Add(h);
        }
        var clips = anim.runtimeAnimatorController.animationClips.Length;
        var slider = bar ? bar.GetComponentInChildren<Slider>() : null;
        var v0 = slider ? slider.value : -1;
        boss.TakeDamage(10); // direct call, only to see the bar follow
        await Frames(3);
        var label = bar ? string.Join("/", bar.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text)) : "";
        sb.AppendLine($"30 s game time: travelled={travelled:F1} m, net={Vector3.Distance(start, boss.transform.position):F1} m, animatorStateChanges={states.Count - 1} distinctStates={states.Distinct().Count()} playerDamage={100000 - player.currentHealth} bar='{label}' slider {v0}->{(slider ? slider.value : -1)} of {(slider ? slider.maxValue : -1)}");
        return Done(sb);
    }

    // In a Play session that started at Main Menu (so the inventory exists): loads Present, picks an item up, rests.
    public static async Task<string> Rest()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        SceneManager.LoadScene("Present");
        await WaitScene("Present");
        var player = Player;
        player.maxHealth = player.currentHealth = 5000;
        var pickup = Object.FindObjectsByType<CollectiblePickup>().OrderBy(p => p.transform.position.y).First(); // ground level, so the player cannot fall out of the trigger
        var id = pickup.CollectibleId; var pickupPos = pickup.transform.position;
        Teleport(new Vector3(pickupPos.x, pickupPos.y - 1.7f, pickupPos.z), pickupPos + Vector3.forward);
        await Frames(15);
        await Tap(Key.E); await Frames(15);
        sb.AppendLine($"scene={Scene} pickup {id} at {pickupPos}: inventory={Inventory} destroyed={!pickup}");
        var fire = Object.FindObjectsByType<Checkpoint>().OrderBy(c => c.transform.position.y).First();
        Teleport(fire.transform.position + fire.transform.forward * 1.2f + Vector3.up * 0.1f, fire.transform.position);
        await Frames(15);
        player.currentHealth = 100;
        await Tap(Key.E); await Frames(15);
        sb.AppendLine($"bonfire {fire.name} spawn={fire.GetSpawnPosition()}: health 100->{player.currentHealth} {Saved}");
        return Done(sb);
    }

    // Why did an interact press not register? Samples the trigger flag and the key each frame.
    public static async Task<string> Probe()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        var player = Player;
        var pickup = Object.FindObjectsByType<CollectiblePickup>().OrderBy(p => p.transform.position.y).First();
        var inside = typeof(CollectiblePickup).GetField("playerInside", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var at = pickup.transform.position;
        Teleport(new Vector3(at.x, at.y - 1.7f, at.z), at + Vector3.forward);
        for (var i = 0; i < 16; i++)
        {
            if (i == 8) Keys(Key.E);
            if (i == 11) Keys();
            await Awaitable.NextFrameAsync();
            sb.Append($"{i}: inside={(pickup ? inside.GetValue(pickup) : "gone")} e={Keyboard.current.eKey.isPressed}/{Keyboard.current.eKey.wasPressedThisFrame} y={player.transform.position.y:F2}; ");
        }
        return Done(sb.AppendLine());
    }

    public static async Task<string> Load()
    {
        using var _ = new Session();
        var sb = new StringBuilder();
        await Frames(5);
        var expected = SaveSystem.GetSavedPosition();
        var scene = SaveSystem.GetSavedScene();
        sb.AppendLine($"before: scene={Scene} {Saved}");
        if (!SaveSystem.HasSave()) return Done(sb.AppendLine("no save to load"));
        ButtonCalling("OpenLoadGame").onClick.Invoke();
        await WaitScene(scene);
        await Frames(30);
        var pickups = Object.FindObjectsByType<CollectiblePickup>();
        sb.AppendLine($"after: scene={Scene} player={Player.transform.position} offsetFromSaved={Vector3.Distance(expected, Player.transform.position):F2} inventory={Inventory} savedPickupStillPresent={pickups.Any(p => SaveSystem.GetSavedCollectibleIds().Contains(p.CollectibleId))} pickupsLeft={pickups.Length} maxHealth={Player.maxHealth} healCharges={Player.CurrentHealCharges} timeScale={Time.timeScale}");
        return Done(sb);
    }
}
