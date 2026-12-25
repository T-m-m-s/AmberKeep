// Phase 1d checks: dodge window, roll buffer, roll cancel, block reaction, mashing. Open Present, enter Play mode, then:
//   unity command script run --file AgentScripts/Phase1Checks3.cs --entry Phase1Checks3.<Name> --timeout 600
// Run each entry in a fresh Play session. Input is simulated; the story panel is closed by the entry.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class Phase1Checks3
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Get<T>(object o, string name) => (T)o.GetType().GetField(name, Private).GetValue(o);
    static void Set(object o, string name, object value) => o.GetType().GetField(name, Private).SetValue(o, value);
    static string Verdict(bool ok) => ok ? "PASS" : "FAIL";

    // Events are queued from onBeforeUpdate so the game's update consumes them.
    sealed class Rig : IDisposable
    {
        readonly InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
        readonly InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
        readonly Queue<Action> pending = new Queue<Action>();
        readonly HashSet<Key> keys = new HashSet<Key>();
        bool left, right;

        public PlayerStats stats; public PlayerRoll roll; public PlayerAttack attack; public ThirdPersonController move;
        public Animator anim; public CharacterController body; public Vector3 home; public Quaternion facing;
        public readonly List<string> complaints = new List<string>();

        public Rig(int fps)
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.EnableDevice(Keyboard.current); InputSystem.EnableDevice(Mouse.current);
            InputSystem.onBeforeUpdate += Feed;
            Application.logMessageReceived += OnLog;
            Time.captureDeltaTime = 1f / fps;
            stats = Object.FindAnyObjectByType<PlayerStats>();
            roll = stats.GetComponent<PlayerRoll>(); attack = stats.GetComponent<PlayerAttack>();
            move = stats.GetComponent<ThirdPersonController>(); anim = stats.GetComponent<Animator>();
            body = stats.GetComponent<CharacterController>();
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; // batch mode renders nothing: bones would freeze
        }

        public async Task Start()
        {
            foreach (var story in Object.FindObjectsByType<StorySequenceUI>())
                for (var i = 0; i < 30 && Time.timeScale == 0f; i++)
                    story.GetType().GetMethod("HandleNext", Private).Invoke(story, null);
            foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.gameObject.SetActive(false);
            foreach (var b in Object.FindObjectsByType<BossAI>()) b.gameObject.SetActive(false);
            stats.maxHealth = stats.currentHealth = 100000f;
            await Seconds(1.5f);
            home = stats.transform.position; facing = stats.transform.rotation;
            Refill();
        }

        public void Refill() { stats.maxStamina = stats.currentStamina = 100000f; stats.currentHealth = stats.maxHealth; }

        public void Home()
        {
            body.enabled = false;
            stats.transform.SetPositionAndRotation(home, facing);
            body.enabled = true;
        }

        void OnLog(string message, string trace, LogType type)
        {
            if (type != LogType.Log || message.Contains("DEADLOCK") || message.Contains("does not exist"))
                if (!message.StartsWith("Stamina")) complaints.Add(type + ": " + message);
        }

        void Feed()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            while (pending.Count > 0) pending.Dequeue()();
        }

        void SendKeys() { var state = new KeyboardState(keys.ToArray()); pending.Enqueue(() => InputSystem.QueueStateEvent(Keyboard.current, state)); }
        void SendMouse()
        {
            var state = new MouseState().WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right);
            pending.Enqueue(() => InputSystem.QueueStateEvent(Mouse.current, state));
        }
        public void Hold(Key key, bool down) { if (down) keys.Add(key); else keys.Remove(key); SendKeys(); }
        public void LeftButton(bool down) { left = down; SendMouse(); }
        public void Block(bool down) { right = down; SendMouse(); }

        public async Task Tap(Key key) { Hold(key, true); await Frames(2); Hold(key, false); await Frames(1); }
        public async Task Click(bool heavy = false)
        {
            if (heavy) Hold(Key.LeftShift, true);
            LeftButton(true); await Frames(2); LeftButton(false);
            if (heavy) Hold(Key.LeftShift, false);
            await Frames(1);
        }

        public int RollId => Get<int>(roll, "_rollId");
        public float RollStart => Get<float>(roll, "_lastRollStartTime");
        public bool HitboxLive => attack.swordCollider.enabled || Get<bool>(attack.swordCollider.GetComponent<SwordHitbox>(), "isCheckingHits");

        public void Dispose()
        {
            InputSystem.onBeforeUpdate -= Feed;
            Application.logMessageReceived -= OnLog;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            InputSystem.QueueStateEvent(Mouse.current, new MouseState());
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            Time.captureDeltaTime = 0f;
        }
    }

    static async Task Frames(int n) { for (var i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }
    static async Task Seconds(float s) { var until = Time.time + s; while (Time.time < until) await Awaitable.NextFrameAsync(); }
    static async Task<bool> Until(Func<bool> done, float seconds)
    {
        var until = Time.time + seconds;
        while (Time.time < until && !done()) await Awaitable.NextFrameAsync();
        return done();
    }

    // Task 1. Times are from the roll's start. No collectible raises the multiplier, so it is set by reflection.
    public static async Task<string> Window()
    {
        var sb = new StringBuilder();
        foreach (var fps in new[] { 60, 30 })
            foreach (var multiplier in new[] { 1f, 1.5f, 3f })
            {
                using var rig = new Rig(fps);
                await rig.Start();
                Set(rig.stats, "dodgeWindowMultiplier", multiplier);
                rig.Home();
                var id = rig.RollId;
                await rig.Tap(Key.LeftAlt);
                await Until(() => rig.RollId != id, 1f);
                var start = rig.RollStart;
                float open = -1f, close = -1f, rollEnd = -1f;
                var hits = new[] { 0.05f, 0.3f, 0.6f, 0.9f };
                var results = new List<string>();
                var next = 0;
                var consistent = true;
                while (Time.time - start < 1.3f)
                {
                    var t = Time.time - start;
                    var on = rig.roll.IFramesActive;
                    if (on && open < 0f) open = t;
                    if (!on && open >= 0f && close < 0f) close = t;
                    if (!rig.roll.IsRolling && rollEnd < 0f) rollEnd = t;
                    if (next < hits.Length && t >= hits[next] - 0.001f)
                    {
                        var result = rig.stats.ReceiveHit(10f, rig.stats.transform.position - rig.stats.transform.forward, null);
                        consistent &= result == (on ? HitResult.Dodged : HitResult.Damaged);
                        results.Add($"{hits[next]}={result}");
                        next++;
                    }
                    await Awaitable.NextFrameAsync();
                }
                var length = close - open;
                var expected = Mathf.Min(0.36f * multiplier, rollEnd - open);
                var ok = consistent && results.Count == 4 && open > 0.15f && open < 0.3f && Mathf.Abs(length - expected) <= 1.5f / fps && close <= rollEnd + 0.001f;
                if (multiplier == 1f) ok &= string.Join(" ", results) == "0.05=Damaged 0.3=Dodged 0.6=Damaged 0.9=Damaged";
                sb.AppendLine($"{Verdict(ok)} fps={fps} x{multiplier}: open={open:F3} close={close:F3} length={length:F3} rollEnd={rollEnd:F3} | {string.Join(" ", results)}");
            }
        return sb.ToString();
    }

    // Task 2. second < 0 means a double tap.
    public static async Task<string> Buffer()
    {
        var sb = new StringBuilder();
        foreach (var fps in new[] { 60, 30 })
            foreach (var second in new[] { 0.3f, 0.7f, 0.9f, -1f })
            {
                using var rig = new Rig(fps);
                await rig.Start();
                await Seconds(0.5f);
                rig.Home();
                rig.stats.staminaRegenRate = 0f;
                var stamina = rig.stats.currentStamina;
                var id = rig.RollId;
                await rig.Tap(Key.LeftAlt);
                await Until(() => rig.RollId != id, 1f);
                var first = rig.RollStart;
                // Per roll: duration and length of its dodge window.
                var rolls = new SortedDictionary<int, (float duration, float window)>();
                var until = Time.time + 3f;
                // The second press happens inside the sampling loop, so both windows are measured in full.
                var pressAt = second < 0f ? 0.1f : second;
                var frame = -1;
                while (Time.time < until)
                {
                    if (frame < 0 && Time.time - first >= pressAt - 0.001f) { rig.Hold(Key.LeftAlt, true); frame = 0; }
                    else if (frame >= 0 && ++frame == 2) rig.Hold(Key.LeftAlt, false);
                    if (rig.roll.IsRolling)
                    {
                        rolls.TryGetValue(rig.RollId, out var r);
                        r.duration = Time.time - rig.RollStart;
                        if (rig.roll.IFramesActive) r.window += Time.deltaTime;
                        rolls[rig.RollId] = r;
                    }
                    await Awaitable.NextFrameAsync();
                }
                var want = second >= 0.65f ? 2 : 1;
                var spent = stamina - rig.stats.currentStamina;
                var ok = rig.RollId - id == want && Mathf.Approximately(spent, rig.roll.rollStaminaCost * want)
                    && rolls.Values.All(r => r.duration > 0.85f && r.duration < 1.05f && r.window > 0.3f && r.window < 0.42f)
                    && !rig.roll.IsRolling && !rig.anim.GetBool("IsRolling") && rig.body.height == 3f && rig.complaints.Count == 0;
                sb.AppendLine($"{Verdict(ok)} fps={fps} {(second < 0f ? "double tap" : "second press at " + second)}: rolls={rig.RollId - id} stamina={spent} " +
                    string.Join(" ", rolls.Values.Select(r => $"[{r.duration:F2}s window {r.window:F2}s]")) + string.Join(";", rig.complaints));
            }
        return sb.ToString();
    }

    static bool InState(Animator anim, int layer, string name) =>
        anim.GetCurrentAnimatorStateInfo(layer).IsName(name) || (anim.IsInTransition(layer) && anim.GetNextAnimatorStateInfo(layer).IsName(name));
    static readonly string[] Attacks = { "Attack_1", "Attack_2", "Attack_3", "Attack_H_1", "Attack_H_2" };
    static bool Attacking(Animator anim) => Attacks.Any(a => InState(anim, 1, a) || InState(anim, 0, a));

    // Task 3. Attack_2, Attack_3 and Attack_H_2 are reached through their combos.
    public static async Task<string> Cancel(int tries)
    {
        using var rig = new Rig(30);
        await rig.Start();
        var random = new System.Random(1);
        var sb = new StringBuilder();
        foreach (var target in Attacks)
        {
            int good = 0, ran = 0, early = 0;
            var faults = new List<string>();
            var moments = new List<float>();
            var heavy = target.Contains("_H_");
            var chain = heavy ? (target == "Attack_H_2" ? 2 : 1) : int.Parse(target.Substring(target.Length - 1));
            for (var n = 0; n < tries; n++)
            {
                await Until(() => !rig.roll.IsRolling && !Attacking(rig.anim), 5f);
                await Seconds(0.6f);
                rig.Home(); rig.Refill();
                await rig.Click(heavy);
                var step = 1;
                var until = Time.time + 6f;
                while (Time.time < until && !InState(rig.anim, 1, target))
                {
                    var info = rig.anim.GetCurrentAnimatorStateInfo(1);
                    var previous = heavy ? $"Attack_H_{step}" : $"Attack_{step}";
                    if (step < chain && info.IsName(previous) && !rig.anim.IsInTransition(1) && info.normalizedTime > 0.2f)
                    {
                        await rig.Click(heavy);
                        step++;
                    }
                    else await Awaitable.NextFrameAsync();
                }
                if (!InState(rig.anim, 1, target)) { faults.Add("not reached"); continue; }
                // The window: from the first frame a roll is accepted until the state starts to leave.
                await Until(() => !rig.anim.IsInTransition(1) && (rig.roll.canCancelAttack || (!rig.roll.isAttacking && rig.move.enabled)), 4f);
                var at = rig.anim.GetCurrentAnimatorStateInfo(1);
                if (!at.IsName(target)) { faults.Add("window missed"); continue; }
                var speed = at.speed * at.speedMultiplier;
                var left = Mathf.Max(0f, (0.82f - at.normalizedTime) * at.length);
                var delay = n == 0 ? 0f : (float)random.NextDouble() * left;
                await Seconds(delay);
                var moment = rig.anim.GetCurrentAnimatorStateInfo(1).normalizedTime;
                moments.Add(moment);
                if (moment < 0.2f) early++;
                ran++;
                var id = rig.RollId;
                rig.LeftButton(true); // a second attack click left in the buffer, then the roll
                if (heavy) rig.Hold(Key.LeftShift, true);
                await Frames(1);
                rig.LeftButton(false); rig.Hold(Key.LeftShift, false);
                await rig.Tap(Key.LeftAlt);
                if (!await Until(() => rig.RollId != id, 0.5f)) { faults.Add($"no roll at {moment:F2}"); continue; }
                var bad = new HashSet<string>();
                var start = Time.time;
                while (Time.time - start < 3f)
                {
                    if (rig.HitboxLive) bad.Add("hitbox on");
                    if (rig.anim.applyRootMotion) bad.Add("root motion on");
                    if (!rig.move.enabled) bad.Add("movement off");
                    if (Time.time - start > 0.45f && Attacking(rig.anim)) bad.Add("extra attack");
                    await Awaitable.NextFrameAsync();
                }
                if (rig.RollId != id + 1) bad.Add("rolls=" + (rig.RollId - id));
                if (bad.Count == 0) good++; else faults.Add($"{string.Join(",", bad)} at {moment:F2}");
            }
            sb.AppendLine($"{Verdict(good == tries)} {target}: clean={good}/{tries} rolled={ran} at normalizedTime {(moments.Count > 0 ? $"{moments.Min():F2}..{moments.Max():F2}" : "-")} beforeOwnCancelEvent={early} {string.Join("; ", faults)}");
        }
        sb.AppendLine($"{Verdict(rig.complaints.Count == 0)} warnings={rig.complaints.Count} {string.Join(";", rig.complaints.Take(5))}");
        return sb.ToString();
    }

    static void Picture(Transform player, string path)
    {
        var holder = new GameObject("CheckCamera");
        var camera = holder.AddComponent<Camera>();
        camera.fieldOfView = 40f;
        holder.transform.position = player.position + player.forward * 4f + player.right * 2f + Vector3.up * 2.2f;
        holder.transform.LookAt(player.position + Vector3.up * 1.6f);
        var target = new RenderTexture(1280, 720, 24);
        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image); Object.Destroy(target); Object.Destroy(holder);
    }

    // Any level with that enemy. A real swing against a player who stands, holds block, then rolls in place.
    public static async Task<string> Swing(string type, int attack)
    {
        var enemy = Object.FindObjectsByType<EnemyAI>().First(e => e.name.StartsWith(type));
        using var rig = new Rig(30);
        await rig.Start();
        rig.Home();
        enemy.gameObject.SetActive(true);
        enemy.enabled = false;
        enemy.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
        var enemyAnim = enemy.GetComponent<Animator>();
        enemyAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var weapon = enemy.GetComponentInChildren<EnemyWeaponDamage>(true).GetComponent<Collider>();
        var spot = rig.home + rig.facing * Vector3.forward * (enemy.attackRange - 0.1f);
        enemy.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(rig.home - spot));
        await Seconds(0.5f);

        var sb = new StringBuilder();
        var contact = 0f;
        foreach (var mode in new[] { "standing", "blocking", "rolling" })
        {
            rig.Home();
            rig.Refill();
            rig.Block(mode == "blocking");
            await Seconds(1f);
            var before = rig.stats.currentHealth;
            var id = rig.RollId;
            var opened = false;
            var pressed = false;
            var iframes = false;
            var touched = -1f;
            enemyAnim.SetTrigger("Attack" + attack);
            var start = Time.time;
            while (Time.time - start < 6f && !(opened && !weapon.enabled))
            {
                // The i-frames start about 0.2 s after the press.
                if (mode == "rolling" && !pressed && Time.time - start >= contact - 0.35f) { pressed = true; rig.Hold(Key.LeftAlt, true); }
                await Awaitable.FixedUpdateAsync();
                if (mode == "rolling") rig.Home();
                opened |= weapon.enabled;
                iframes |= rig.roll.IFramesActive;
                if (touched < 0f && rig.stats.currentHealth < before) touched = Time.time - start;
            }
            rig.Hold(Key.LeftAlt, false);
            rig.Block(false);
            var lost = before - rig.stats.currentHealth;
            if (mode == "standing") contact = touched;
            var ok = opened && (mode == "standing" ? lost > 0f : lost == 0f && (mode != "rolling" || rig.RollId != id && iframes));
            sb.AppendLine($"{Verdict(ok)} {enemy.name} attack{attack} {mode}: lost={lost}" + (mode == "standing" ? $" contactAt={touched:F2}s" : ""));
            await Seconds(2f);
        }
        return sb.ToString();
    }

    // Task 5. Block Layer is layer 2.
    public static async Task<string> Block()
    {
        using var rig = new Rig(30);
        await rig.Start();
        rig.Home();
        var sb = new StringBuilder();
        var shield = rig.stats.GetComponentsInChildren<BoxCollider>(true).First(c => c.name == "shield").transform;
        Quaternion Shield() => Quaternion.Inverse(rig.stats.transform.rotation) * shield.rotation;
        HitResult Hit() => rig.stats.ReceiveHit(10f, rig.stats.transform.position + rig.stats.transform.forward, null);

        rig.Block(true);
        await Seconds(1f);
        // The largest turn of the shield in half a second: without a hit (control) it only breathes.
        async Task<float> Turn(Action during)
        {
            var rest = Shield(); var most = 0f; var from = Time.time;
            while (Time.time - from < 0.5f)
            {
                await Awaitable.NextFrameAsync();
                most = Mathf.Max(most, Quaternion.Angle(rest, Shield()));
                during?.Invoke();
            }
            return most;
        }
        var idle = 0f;
        for (var n = 0; n < 3; n++) { idle = Mathf.Max(idle, await Turn(null)); await Seconds(0.6f); }
        sb.AppendLine($"{Verdict(idle < 8f)} no hit: shieldTurn={idle:F1}deg");
        for (var n = 1; n <= 3; n++)
        {
            var result = Hit();
            var played = await Until(() => InState(rig.anim, 2, "Block_Hit"), 0.15f);
            var shot = false;
            var from = Time.time;
            var turned = await Turn(() =>
            {
                if (n == 1 && !shot && Time.time - from > 0.2f) { Picture(rig.stats.transform, "Screenshots/phase1/1d-block-hit.png"); shot = true; }
            });
            await Seconds(0.6f);
            var back = InState(rig.anim, 2, "Block") && !InState(rig.anim, 2, "Block_Hit") && rig.anim.GetBool("Blocking");
            sb.AppendLine($"{Verdict(result == HitResult.Blocked && played && back && turned > 10f)} block {n}: {result} played={played} shieldTurn={turned:F1}deg heldAfter={back}");
        }

        // A second hit while the reaction is still playing restarts it.
        Hit(); await Seconds(0.4f);
        var before = rig.anim.GetCurrentAnimatorStateInfo(2).normalizedTime;
        Hit(); await Seconds(0.2f);
        var after = rig.anim.GetCurrentAnimatorStateInfo(2);
        sb.AppendLine($"{Verdict(after.IsName("Block_Hit") && after.normalizedTime < before)} second hit during the reaction: normalizedTime {before:F2} then {after.normalizedTime:F2}");
        await Seconds(1f);

        Hit(); await Seconds(0.15f);
        rig.Block(false);
        await Seconds(0.25f);
        sb.AppendLine($"{Verdict(InState(rig.anim, 2, "Block_Idle"))} release during the reaction: Block_Idle within 0.25 s");

        rig.Block(true); await Seconds(0.5f);
        Hit(); await Seconds(0.15f);
        var id = rig.RollId;
        await rig.Tap(Key.LeftAlt);
        var rolled = rig.RollId == id + 1 && !rig.anim.GetBool("Blocking");
        await Seconds(0.3f);
        sb.AppendLine($"{Verdict(rolled && InState(rig.anim, 2, "Block_Idle"))} roll during the reaction: rolled={rolled} layerIdle={InState(rig.anim, 2, "Block_Idle")}");
        rig.Block(false);
        await Seconds(1.5f);

        rig.Block(true); await Seconds(0.5f);
        Hit(); await Seconds(0.15f);
        rig.Block(false);
        await rig.Click();
        var attacked = await Until(() => Attacking(rig.anim), 0.4f);
        sb.AppendLine($"{Verdict(attacked)} release then attack during the reaction: attacked={attacked}");
        await Seconds(2.5f);

        // A release right after a hit must not leave the trigger set for the next block.
        rig.Block(true); await Seconds(0.5f);
        Hit();
        rig.Block(false); await Seconds(0.5f);
        rig.Block(true);
        var stale = await Until(() => InState(rig.anim, 2, "Block_Hit"), 0.6f);
        sb.AppendLine($"{Verdict(!stale)} raising the block again plays no old reaction");
        sb.AppendLine($"{Verdict(rig.complaints.Count == 0)} warnings={rig.complaints.Count} {string.Join(";", rig.complaints.Take(5))}");
        return sb.ToString();
    }

    // Tasks 3, 6 and 7 together.
    public static async Task<string> Mash(float seconds, int seed)
    {
        using var rig = new Rig(30);
        await rig.Start();
        var random = new System.Random(seed);
        var height = rig.body.height; var centre = rig.body.center;
        var moves = new[] { Key.W, Key.A, Key.S, Key.D };
        var id = rig.RollId;
        int clicks = 0, blocks = 0, blocked = 0, attackFrames = 0;
        var until = Time.time + seconds;
        while (Time.time < until)
        {
            rig.Refill();
            var pick = random.Next(8);
            if (pick == 0) await rig.Tap(Key.LeftAlt);
            else if (pick == 1) { clicks++; await rig.Click(random.Next(3) == 0); }
            else if (pick == 2) { var on = random.Next(2) == 0; if (on) blocks++; rig.Block(on); }
            else if (pick == 3) rig.Hold(moves[random.Next(4)], random.Next(2) == 0);
            else if (pick == 4 && rig.stats.ReceiveHit(1f, rig.stats.transform.position + rig.stats.transform.forward, null) == HitResult.Blocked) blocked++;
            if (Attacking(rig.anim)) attackFrames++;
            if (Vector3.Distance(rig.stats.transform.position, rig.home) > 4f) rig.Home();
            await Frames(random.Next(1, 8));
        }
        foreach (var key in moves) rig.Hold(key, false);
        rig.Block(false);
        await Seconds(4f);
        var ok = rig.complaints.Count == 0 && rig.body.height == height && rig.body.center == centre && rig.move.enabled
            && !rig.anim.applyRootMotion && !rig.HitboxLive && !rig.roll.IsRolling && !rig.roll.isAttacking;
        return $"{Verdict(ok)} {seconds}s seed={seed}: rolls={rig.RollId - id} clicks={clicks} blocksRaised={blocks} hitsBlocked={blocked} attackSamples={attackFrames} capsule={rig.body.height}/{rig.body.center.y} movement={rig.move.enabled} rootMotion={rig.anim.applyRootMotion} hitbox={rig.HitboxLive} warnings={rig.complaints.Count} {string.Join(";", rig.complaints.Take(5))}";
    }

    // Tasks 4, 6 and 7: the roll key while paused, the emergency unlock, the debug flag.
    public static async Task<string> Extras()
    {
        using var rig = new Rig(30);
        await rig.Start();
        var sb = new StringBuilder();
        var id = rig.RollId;
        var stamina = rig.stats.currentStamina;
        Time.timeScale = 0f;
        await rig.Tap(Key.LeftAlt);
        await Frames(5);
        Time.timeScale = 1f;
        await Seconds(0.5f);
        sb.AppendLine($"{Verdict(rig.RollId == id && rig.stats.currentStamina == stamina)} roll key at timeScale 0: rolls={rig.RollId - id}");

        var height = rig.body.height; var centre = rig.body.center;
        await rig.Tap(Key.LeftAlt);
        await Until(() => rig.roll.IsRolling, 0.5f);
        Set(rig.roll, "_lastRollStartTime", Time.time - 10f);
        await Frames(2);
        sb.AppendLine($"{Verdict(!rig.roll.IsRolling && !rig.roll.IFramesActive && rig.body.height == height && rig.body.center == centre && !rig.anim.GetBool("IsRolling"))} emergency unlock: capsule={rig.body.height}/{rig.body.center.y} warnings={string.Join(";", rig.complaints)}");
        sb.AppendLine($"{Verdict(!rig.roll.debugLogs)} debugLogs={rig.roll.debugLogs}");
        return sb.ToString();
    }
}
