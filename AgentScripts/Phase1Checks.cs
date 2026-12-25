// Phase 1a damage checks. Each entry returns lines starting with PASS or FAIL. Enter Play mode in the level named
// above the entry, close the story panel (CaptureViews.DismissStory), then:
//   unity command script run --file AgentScripts/Phase1Checks.cs --entry Phase1Checks.<Name> --timeout 300
// Run each entry in a fresh Play session: they move things around and leave the player changed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Phase1Checks
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    static PlayerStats Player()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
        return Object.FindAnyObjectByType<PlayerStats>();
    }

    static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static void Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    static float Taken(PlayerStats p, float damage) => damage * (1f - Field<float>(p, "damageReductionPercent"));
    static string Verdict(bool ok) => ok ? "PASS" : "FAIL";
    static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

    static void Place(Component player, Vector3 pos, Vector3? forward = null)
    {
        var c = player.GetComponent<CharacterController>();
        c.enabled = false;
        player.transform.position = pos;
        if (forward.HasValue) player.transform.rotation = Quaternion.LookRotation(new Vector3(forward.Value.x, 0f, forward.Value.z));
        c.enabled = true;
        Physics.SyncTransforms();
    }

    // Open ground in the Well Court: nothing for a large projectile to hit within a few metres.
    static Vector3 Court()
    {
        NavMesh.SamplePosition(new Vector3(-46f, 0f, -20f), out var spot, 4f, NavMesh.AllAreas);
        return spot.position + Vector3.up * 0.05f;
    }

    static async Task Frames(int n) { for (var i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }
    static async Task Seconds(float s) { var until = Time.time + s; while (Time.time < until) await Awaitable.NextFrameAsync(); }

    // Present (skeleton) or Future (dragonkin). Triggers the slam attack through the boss's own AI and animation.
    public static async Task<string> Slam()
    {
        var player = Player();
        var sb = new StringBuilder();
        var skeleton = Object.FindAnyObjectByType<BossSkeletonAI>();
        var dragon = Object.FindAnyObjectByType<BossAmberDragonkinAI>();
        MonoBehaviour boss = skeleton ? (MonoBehaviour)skeleton : dragon;
        var point = skeleton ? skeleton.slamImpactPoint : dragon.slamImpactPoint;
        var radius = skeleton ? skeleton.slamRadius : dragon.slamRadius;
        var mask = skeleton ? skeleton.playerLayer : dragon.playerLayer;
        var expected = Taken(player, skeleton ? 45f : 60f);
        var anim = boss.GetComponent<Animator>();
        var timer = boss.GetType().GetField("attackTimer", Private);
        var home = boss.transform.position;
        var ground = home.y + 0.05f;
        Time.captureDeltaTime = 1f / 60f;
        sb.AppendLine($"{boss.name}: radius={radius} slamDamage={(skeleton ? skeleton.slamDamage : dragon.slamDamage)} playerLayer={mask.value}");
        try
        {
            foreach (var mode in new[] { "inside", "outside", "standing" })
            {
                timer.SetValue(boss, 1000f);
                boss.GetType().GetMethod("FinishAttack").Invoke(boss, null);
                await Seconds(2f);
                var forward = boss.transform.forward; forward.y = 0; forward.Normalize();
                // "outside" is behind the boss: within its charge distance, away from the impact point.
                var spot = boss.transform.position + forward * (mode == "outside" ? -3.5f : 3.5f);
                spot.y = ground;
                Place(player, spot, -forward);
                await Seconds(0.5f);
                player.RestoreFull(); // real health, so the bar in the screenshot shows the hit
                var before = player.currentHealth;
                var last = before;
                var steps = new List<float>();
                var offset = -1f;
                var fired = false;
                var shot = false;
                Call(boss, "TriggerAttack", 3);
                var until = Time.time + 8f;
                var busy = true;
                while (Time.time < until && busy)
                {
                    timer.SetValue(boss, 1000f);
                    if (mode == "inside") Place(player, new Vector3(point.position.x, ground, point.position.z));
                    if (mode == "outside") Place(player, spot);
                    await Awaitable.NextFrameAsync();
                    var info = anim.GetCurrentAnimatorClipInfo(0);
                    var clip = info.Length > 0 ? info[0].clip : null;
                    var ev = clip ? clip.events.FirstOrDefault(e => e.functionName.Contains("Slam")) : null;
                    if (!fired && ev != null && anim.GetCurrentAnimatorStateInfo(0).normalizedTime * clip.length >= ev.time)
                    {
                        fired = true;
                        offset = Flat(boss.transform.position, point.position);
                    }
                    if (player.currentHealth < last)
                    {
                        steps.Add(last - player.currentHealth);
                        if (mode != "outside" && !shot) { Directory.CreateDirectory("Screenshots/phase1"); ScreenCapture.CaptureScreenshot("Screenshots/phase1/1a-slam.png"); shot = true; }
                    }
                    last = player.currentHealth;
                    busy = Field<bool>(boss, "isAttacking");
                }
                var lost = before - player.currentHealth;
                var ok = fired && (mode == "inside" ? steps.Count == 1 && Mathf.Approximately(steps[0], expected) : lost == 0f);
                var line = $"slam {mode}: eventPassed={fired} lost={lost} steps=[{string.Join(",", steps)}] impactPointFromBossRoot={offset:F2} playerFromBossRoot={Flat(boss.transform.position, player.transform.position):F2} playerFromImpact={Flat(point.position, player.transform.position):F2}";
                sb.AppendLine(mode == "standing" ? "INFO " + line : $"{Verdict(ok)} {line} expected={(mode == "inside" ? expected : 0f)}");
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }

    // Prologue. The player stands at the centre with both player colliders inside the area.
    public static async Task<string> AoE()
    {
        var player = Player();
        var boss = Object.FindAnyObjectByType<BossInfinianAI>(FindObjectsInactive.Include);
        boss.enabled = false;
        var sb = new StringBuilder();
        player.maxHealth = player.currentHealth = 5000f;
        await Seconds(1f);
        foreach (var prefab in new[] { boss.selfAoEPrefab, boss.delayedGroundAoEPrefab })
        {
            var instant = prefab.GetComponent<InstantAoE>();
            var delayed = prefab.GetComponent<DelayedAoE>();
            var damage = instant ? instant.damage : delayed.damage;
            var centre = player.transform.position;
            var colliders = instant
                ? Physics.OverlapSphere(centre, instant.radius, instant.playerLayer).Length
                : Physics.OverlapCapsule(centre, centre + Vector3.up * delayed.columnHeight, delayed.radius, delayed.playerLayer).Length;
            var before = player.currentHealth;
            Object.Instantiate(prefab, centre, Quaternion.identity);
            await Seconds(instant ? 0.5f : delayed.delayBeforeExplosion + 0.5f);
            var lost = before - player.currentHealth;
            sb.AppendLine($"{Verdict(colliders > 1 && Mathf.Approximately(lost, Taken(player, damage)))} {prefab.name}: playerColliders={colliders} damage={damage} lost={lost}");
        }
        return sb.ToString();
    }

    // Future. Back to the boss, so nothing is blocked. Each hit is attributed to its wing collider, and a swing
    // lasts until the same wing is enabled again, so two hits in one swing cannot hide behind a missed one.
    public static async Task<string> Wing(float distance)
    {
        var player = Player();
        var boss = Object.FindAnyObjectByType<BossAmberDragonkinAI>();
        var timer = typeof(BossAmberDragonkinAI).GetField("attackTimer", Private);
        player.maxHealth = player.currentHealth = 100000f;
        Time.captureDeltaTime = 1f / 60f;
        var swings = new int[2];
        var hits = new int[2];
        var inSwing = new int[2];
        int worst = 0, unattributed = 0;
        try
        {
            timer.SetValue(boss, 1000f);
            boss.FinishAttack();
            await Frames(90);
            for (var n = 0; swings.Sum() < 20 && n < 30; n++)
            {
                timer.SetValue(boss, 1000f);
                var forward = boss.transform.forward; forward.y = 0; forward.Normalize();
                Place(player, boss.transform.position + forward * distance + Vector3.up * 0.1f, forward);
                await Frames(10);
                var was = new bool[2];
                var last = player.currentHealth;
                Call(boss, "TriggerAttack", n % 3);
                for (var f = 0; f < 270; f++)
                {
                    await Awaitable.NextFrameAsync();
                    timer.SetValue(boss, 1000f);
                    var wings = new[] { boss.leftWingColliders, boss.rightWingColliders };
                    for (var w = 0; w < 2; w++)
                    {
                        var on = wings[w][0].enabled;
                        if (on && !was[w]) { swings[w]++; inSwing[w] = 0; }
                        was[w] = on;
                    }
                    var landed = Mathf.RoundToInt((last - player.currentHealth) / Taken(player, 20f));
                    last = player.currentHealth;
                    if (landed <= 0) continue;
                    var source = Field<GameObject>(player, "lastDamageSource");
                    var side = Array.FindIndex(wings, wing => wing.Any(c => c && c.gameObject == source));
                    if (side < 0) { unattributed += landed; continue; }
                    inSwing[side] += landed;
                    hits[side] += landed;
                    worst = Mathf.Max(worst, inSwing[side] - 1);
                }
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return $"{Verdict(swings.Sum() >= 20 && worst == 0 && unattributed == 0 && hits.Sum() > 0)} wing d={distance}: left swings={swings[0]} hits={hits[0]}; right swings={swings[1]} hits={hits[1]}; mostExtraHitsInOneSwing={worst} unattributed={unattributed}";
    }

    // Present or Future. Every source against i-frames, the late part of a roll, and a block from both sides.
    public static async Task<string> Matrix()
    {
        var player = Player();
        var roll = player.GetComponent<PlayerRoll>();
        var anim = player.GetComponent<Animator>();
        var attack = player.GetComponent<PlayerAttack>();
        var skeleton = Object.FindAnyObjectByType<BossSkeletonAI>();
        var dragon = Object.FindAnyObjectByType<BossAmberDragonkinAI>();
        MonoBehaviour boss = skeleton ? (MonoBehaviour)skeleton : dragon;
        boss.enabled = false;
        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.gameObject.SetActive(false);
        var slamPoint = skeleton ? skeleton.slamImpactPoint : dragon.slamImpactPoint;
        var projectile = skeleton ? skeleton.spitPrefab : dragon.projectilePrefab;
        var sb = new StringBuilder();
        player.maxHealth = player.currentHealth = 100000f;
        Time.captureDeltaTime = 1f / 60f;
        await Seconds(1f);
        var home = Court();
        Place(player, home);
        var facing = player.transform.forward;

        var weapon = new GameObject("CheckWeapon") { layer = LayerMask.NameToLayer("Enemy") };
        var box = weapon.AddComponent<BoxCollider>();
        box.isTrigger = true; box.size = new Vector3(2f, 2f, 2f); box.enabled = false;
        weapon.AddComponent<Rigidbody>().isKinematic = true;
        var weaponDamage = weapon.AddComponent<EnemyWeaponDamage>();

        var body = player.GetComponent<CharacterController>();
        var guard = typeof(EnemyWeaponDamage).GetField("hasHitThisAttack", Private);
        var exploded = false;
        Application.LogCallback onLog = (m, t, k) => { if (m.Contains("esploso")) exploded = true; };
        bool Overlaps(Vector3 centre, float radius) => Physics.OverlapSphere(centre, radius, 1 << player.gameObject.layer).Contains(body);

        // side is +1 in front of the player and -1 behind. Each source returns its damage and a proof that it
        // reached the body, so that "no damage" cannot mean "missed".
        var sources = new (string name, Func<float, (float damage, Func<bool> contact)> deliver)[]
        {
            ("weapon", side =>
            {
                box.enabled = false;
                weapon.transform.position = player.transform.position + Vector3.up + facing * (side * 0.8f);
                weaponDamage.ClearHit(); box.enabled = true;
                return (weaponDamage.damageAmount, () => (bool)guard.GetValue(weaponDamage));
            }),
            ("projectile", side =>
            {
                // Steeply down at the body, so a shot reaches even the lowered capsule before the floor. A rolling
                // body moves, so the shot drops straight onto where it will be.
                var from = body.bounds.center + facing * (side * 1.5f) + Vector3.up * 2f;
                var aim = body.bounds.center;
                if (roll.IsRolling)
                {
                    aim += facing * (roll.rollForceSpeed * 1.5f / projectile.GetComponent<ProjectileHit>().speed);
                    from = aim + Vector3.up * 1.5f;
                }
                var go = Object.Instantiate(projectile, from, Quaternion.LookRotation(aim - from));
                return (go.GetComponent<ProjectileHit>().damage, () => !go && !exploded);
            }),
            ("instantAoE", side =>
            {
                var reached = Overlaps(player.transform.position + facing * side, 4f);
                return (Area<InstantAoE>(player, facing * side).damage, () => reached);
            }),
            ("delayedAoE", side =>
            {
                var reached = Overlaps(player.transform.position + facing * side, 4f);
                return (Area<DelayedAoE>(player, facing * side).damage, () => reached);
            }),
            ("slam", side =>
            {
                slamPoint.position = player.transform.position + Vector3.up * 0.3f + facing * (side * 0.8f);
                var reached = Overlaps(slamPoint.position, skeleton ? skeleton.slamRadius : dragon.slamRadius);
                if (skeleton) skeleton.ExecuteSlamImpact(); else dragon.ExecuteAoESlam();
                return (skeleton ? skeleton.slamDamage : dragon.slamDamage, () => reached);
            }),
        };

        Application.logMessageReceived += onLog;
        try
        {
            foreach (var (name, deliver) in sources)
                foreach (var scenario in new[] { "iframes", "rollEarly", "rollLate", "blockFront", "blockBehind" })
                {
                    box.enabled = false;
                    anim.SetBool("Blocking", false);
                    attack.enabled = false; // it rewrites "Blocking" from the mouse every frame
                    await Seconds(1.5f);
                    Place(player, home, facing);
                    player.currentStamina = player.maxStamina;
                    var side = scenario == "blockBehind" ? -1f : 1f;
                    var rolling = scenario == "iframes" || scenario.StartsWith("roll");
                    if (rolling)
                    {
                        Call(roll, "RequestRoll");
                        var start = Time.time;
                        bool Ready() => scenario == "iframes" ? roll.IFramesActive
                            : roll.IsRolling && !roll.IFramesActive && (scenario == "rollEarly" || Time.time - start > 0.65f);
                        while (Time.time - start < 1f && !Ready()) await Awaitable.NextFrameAsync();
                    }
                    else
                    {
                        anim.SetBool("Blocking", true);
                        await Frames(5);
                    }
                    var state = $"rolling={roll.IsRolling} iframes={roll.IFramesActive} blocking={anim.GetBool("Blocking")} capsule={body.height}";
                    exploded = false;
                    var before = player.currentHealth;
                    var (damage, contact) = deliver(side);
                    await Seconds(scenario == "rollEarly" ? 0.1f : 0.2f);
                    var reached = contact();
                    var lost = before - player.currentHealth;
                    var expected = scenario.StartsWith("roll") || scenario == "blockBehind" ? Taken(player, damage) : 0f;
                    var stateOk = scenario == "iframes" ? state.Contains("iframes=True")
                        : rolling ? state.StartsWith("rolling=True iframes=False")
                        : state.Contains("blocking=True");
                    sb.AppendLine($"{Verdict(stateOk && reached && Mathf.Approximately(lost, expected))} {name} {scenario}: {state} reachedBody={reached} lost={lost} expected={expected}");
                    foreach (var p in Object.FindObjectsByType<ProjectileHit>()) Object.Destroy(p.gameObject);
                }

            // The bosses aim 1.5 m above the player's feet: does a flat shot at that height pass over a fresh roll?
            box.enabled = false;
            await Seconds(1.5f);
            Place(player, home, facing);
            player.currentStamina = player.maxStamina;
            Call(roll, "RequestRoll");
            while (!roll.IsRolling) await Awaitable.NextFrameAsync();
            var shotFrom = player.transform.position + Vector3.up * 1.5f + facing * 2.5f;
            var healthBefore = player.currentHealth;
            var height = body.height;
            exploded = false;
            Object.Instantiate(projectile, shotFrom, Quaternion.LookRotation(-facing));
            await Seconds(0.18f);
            sb.AppendLine($"INFO flat shot 1.5 m up during the first 0.2 s of a roll: capsule={height} lost={healthBefore - player.currentHealth} explodedElsewhere={exploded}");
        }
        finally
        {
            Application.logMessageReceived -= onLog;
            Time.captureDeltaTime = 0f;
            attack.enabled = true;
            Object.Destroy(weapon);
        }
        return sb.ToString();
    }

    // Present. The skeleton boss's three melee attacks against a player standing still at melee range.
    public static async Task<string> BossMelee()
    {
        var player = Player();
        var boss = Object.FindAnyObjectByType<BossSkeletonAI>();
        var timer = typeof(BossSkeletonAI).GetField("attackTimer", Private);
        var startsOff = !boss.weaponCollider.enabled;
        var damage = boss.weaponCollider.GetComponent<EnemyWeaponDamage>().damageAmount;
        var sb = new StringBuilder();
        var total = 0;
        var clean = true;
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            foreach (var distance in new[] { 2.5f, 3.5f })
                foreach (var type in new[] { 0, 1, 2 })
                {
                    // Let whatever the boss is doing end by itself: cutting a charge short leaves its animator looping.
                    var wait = Time.time + 15f;
                    do
                    {
                        timer.SetValue(boss, 1000f);
                        Place(player, boss.transform.position + boss.transform.forward * distance + Vector3.up * 0.1f);
                        player.RestoreFull();
                        await Awaitable.NextFrameAsync();
                    } while (Field<bool>(boss, "isAttacking") && Time.time < wait);
                    await Seconds(1f);
                    var forward = boss.transform.forward; forward.y = 0; forward.Normalize();
                    Place(player, boss.transform.position + forward * distance + Vector3.up * 0.1f, -forward);
                    await Seconds(0.3f);
                    player.RestoreFull();
                    var last = player.currentHealth;
                    var steps = new List<float>();
                    var opens = 0;
                    var was = false;
                    Call(boss, "TriggerAttack", type);
                    var until = Time.time + 3f;
                    while (Time.time < until)
                    {
                        timer.SetValue(boss, 1000f);
                        await Awaitable.NextFrameAsync();
                        if (boss.weaponCollider.enabled && !was) opens++;
                        was = boss.weaponCollider.enabled;
                        if (player.currentHealth < last) steps.Add(last - player.currentHealth);
                        last = player.currentHealth;
                    }
                    total += steps.Count;
                    clean &= opens == 1 && steps.Count <= 1 && steps.All(x => Mathf.Approximately(x, Taken(player, damage)));
                    sb.AppendLine($"attack {type} distance={distance}: swings={opens} steps=[{string.Join(",", steps)}]");
                }
        }
        finally { Time.captureDeltaTime = 0f; }
        sb.AppendLine($"{Verdict(startsOff && clean && total > 0)} skeleton boss melee: weaponStartsOff={startsOff} hits={total} ({damage} per hit)");
        return sb.ToString();
    }

    // A bare area component with the Player mask, 1 m from the player.
    static T Area<T>(PlayerStats player, Vector3 direction) where T : MonoBehaviour
    {
        var go = new GameObject("CheckArea");
        go.transform.position = player.transform.position + direction;
        var area = go.AddComponent<T>();
        var mask = 1 << LayerMask.NameToLayer("Player");
        if (area is InstantAoE i) { i.playerLayer = mask; i.radius = 4f; i.visualLifeTime = 0.1f; }
        if (area is DelayedAoE d) { d.playerLayer = mask; d.delayBeforeExplosion = 0f; }
        return area;
    }

    // Present or Future. Projectiles against the shield and the sword.
    public static async Task<string> Shield()
    {
        var player = Player();
        var attack = player.GetComponent<PlayerAttack>();
        var skeleton = Object.FindAnyObjectByType<BossSkeletonAI>();
        var dragon = Object.FindAnyObjectByType<BossAmberDragonkinAI>();
        ((MonoBehaviour)skeleton ?? dragon).enabled = false;
        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.gameObject.SetActive(false);
        var prefab = skeleton ? skeleton.spitPrefab : dragon.projectilePrefab;
        var shield = player.GetComponentsInChildren<BoxCollider>(true).First(c => c.name == "shield");
        var sword = (BoxCollider)attack.swordCollider;
        var sb = new StringBuilder();
        player.maxHealth = player.currentHealth = 100000f;
        Place(player, Court());
        await Seconds(1f);
        foreach (var part in new[] { shield, sword })
        {
            var wasEnabled = part.enabled;
            var centre = part.center;
            part.enabled = true;
            foreach (var away in new[] { false, true })
            {
                Physics.SyncTransforms();
                var body = player.GetComponent<CharacterController>().bounds.center;
                // "away": the part is moved 3 m ahead of the body and the shot crosses only the part.
                if (away) part.center = part.transform.InverseTransformPoint(body + player.transform.forward * 3f);
                Physics.SyncTransforms();
                var target = part.bounds.center;
                var toBody = body - target; toBody.y = 0f;
                var direction = away ? player.transform.right : toBody.normalized;
                var from = target - direction * 3f;
                var before = player.currentHealth;
                var go = Object.Instantiate(prefab, from, Quaternion.LookRotation(direction));
                var damage = go.GetComponent<ProjectileHit>().damage;
                var touched = false;
                var passed = false;
                var until = Time.time + 0.6f;
                while (Time.time < until && go)
                {
                    await Awaitable.FixedUpdateAsync();
                    if (!go) break;
                    touched |= go.GetComponentInChildren<Collider>().bounds.Intersects(part.bounds);
                    passed |= Vector3.Dot(go.transform.position - target, direction) > 1f;
                }
                var lost = before - player.currentHealth;
                var ok = away ? touched && passed && go && lost == 0f : !go && Mathf.Approximately(lost, Taken(player, damage));
                sb.AppendLine($"{Verdict(ok)} {part.name} {(away ? "only" : "then body")}: touchedPart={touched} flewOn={passed} projectileAlive={(bool)go} lost={lost}");
                if (go) Object.Destroy(go);
                part.center = centre;
                await Seconds(0.3f);
            }
            part.enabled = wasEnabled;
        }
        return sb.ToString();
    }

    // Prologue, one Play session per spell: 0 hand projectile, 1 massive projectile, 2 self AoE, 3 ground AoE.
    public static async Task<string> Prologue(int spell)
    {
        var player = Player();
        var boss = Object.FindAnyObjectByType<BossInfinianAI>(FindObjectsInactive.Include);
        boss.gameObject.SetActive(true);
        await Seconds(1f);
        boss.enabled = false;
        boss.player = player.transform;
        var forward = boss.transform.forward; forward.y = 0; forward.Normalize();
        Place(player, boss.transform.position + forward * (spell == 2 ? 2f : 6f) + Vector3.up * 0.1f, -forward);
        await Seconds(0.5f);
        player.currentHealth = 1f;
        var name = new[] { "CastSpellFromHand", "CastMassiveSpell", "CastSelfAoE", "CastDelayedGroundAoE" }[spell];
        if (spell == 0) boss.CastSpellFromHand(0);
        else if (spell == 1) boss.CastMassiveSpell();
        else if (spell == 2) boss.CastSelfAoE();
        else boss.CastDelayedGroundAoE();
        // Death opens the story panel, which sets timeScale to 0: waiting on game time would never end.
        var giveUp = Time.unscaledTime + 8f;
        while (Time.timeScale > 0f && Time.unscaledTime < giveUp) await Awaitable.NextFrameAsync();
        await Frames(5);
        var died = Field<bool>(player, "isDead");
        var story = Object.FindAnyObjectByType<StorySequenceUI>();
        var presses = 0;
        for (var i = 0; i < 600 && SceneManager.GetActiveScene().name != "Present"; i++)
        {
            if (story && Time.timeScale == 0f && presses < 30) { Call(story, "HandleNext"); presses++; }
            await Awaitable.NextFrameAsync();
        }
        var scene = SceneManager.GetActiveScene().name;
        return $"{Verdict(died && presses > 0 && scene == "Present")} {name}: died={died} storyPresses={presses} scene={scene}";
    }

    // Present, Future or Past. The nearest regular enemy of a type attacks a player who stands 2.2 m away.
    public static async Task<string> Enemy(string type)
    {
        var player = Player();
        var enemy = Object.FindObjectsByType<EnemyAI>().Where(e => e.name.StartsWith(type) && Mathf.Abs(e.transform.position.y) < 1f)
            .OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).First();
        foreach (var other in Object.FindObjectsByType<EnemyAI>()) if (other != enemy) other.gameObject.SetActive(false);
        var damage = enemy.GetComponentInChildren<EnemyWeaponDamage>(true);
        var weapon = damage.GetComponent<Collider>();
        var startsOff = !weapon.enabled;
        // Past has a second object tagged "Player" (the static parent), which an enemy can pick up in Start.
        var found = enemy.player ? enemy.player.name : "null";
        enemy.player = player.transform;
        player.maxHealth = player.currentHealth = 5000f;
        NavMesh.SamplePosition(enemy.transform.position + enemy.transform.forward * 2.2f, out var spot, 3f, NavMesh.AllAreas);
        Place(player, spot.position + Vector3.up * 0.05f, enemy.transform.position - spot.position);
        Time.captureDeltaTime = 1f / 30f;
        int opens = 0, hits = 0, extra = 0;
        var was = weapon.enabled;
        var landed = 0;
        var last = player.currentHealth;
        try
        {
            var until = Time.time + 20f;
            while (Time.time < until)
            {
                await Awaitable.FixedUpdateAsync();
                if (weapon.enabled && !was) { opens++; landed = 0; }
                was = weapon.enabled;
                if (player.currentHealth < last) { hits++; if (++landed > 1) extra++; }
                last = player.currentHealth;
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return $"{Verdict(startsOff && hits > 0 && extra == 0)} {enemy.name}: targetFoundByEnemy={found} weaponStartsOff={startsOff} swings={opens} hits={hits} extraHits={extra} lost={5000f - player.currentHealth} ({damage.damageAmount} per hit)";
    }

    // ---- Phase 1c. Real boss AI in Present, Future or Prologue; a fixed 1/30 s step at timeScale 1. ----

    sealed class Arena
    {
        public PlayerStats player;
        public BossAI boss;
        public Animator anim;
        public NavMeshAgent agent;
        public Vector3 home;

        public bool Attacking => Get<bool>("isAttacking");
        public int Type => anim.GetInteger("AttackType");
        public T Get<T>(string name) => (T)typeof(BossAI).GetField(name, Private).GetValue(boss);
        public void Set(string name, object value) => typeof(BossAI).GetField(name, Private).SetValue(boss, value);

        // The boss back at its spawn point, the player on the ground `distance` in front of it.
        public void Reset(float distance)
        {
            agent.Warp(home);
            for (var angle = 0; angle < 360; angle += 30)
            {
                var wanted = home + Quaternion.Euler(0, angle, 0) * Vector3.forward * distance;
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(wanted, out var spot, 1f, NavMesh.AllAreas)) continue;
                if (NavMesh.Raycast(home, spot.position, out _, NavMesh.AllAreas)) continue;
                boss.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0, angle, 0) * Vector3.forward);
                Place(player, spot.position + Vector3.up * 0.05f, home - spot.position);
                return;
            }
            throw new InvalidOperationException($"No clear ground {distance} m from the boss.");
        }

        // Keeps the third-person camera behind the player, looking at the boss.
        public void Look()
        {
            var controller = player.GetComponent<ThirdPersonController>();
            var to = boss.transform.position - player.transform.position;
            typeof(ThirdPersonController).GetField("_cinemachineTargetYaw", Private).SetValue(controller, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        }

        public async Task<bool> Until(Func<bool> done, float seconds)
        {
            var until = Time.time + seconds;
            while (Time.time < until && !done()) await Awaitable.NextFrameAsync();
            return done();
        }
    }

    static async Task<Arena> Enter()
    {
        var player = Player();
        foreach (var story in Object.FindObjectsByType<StorySequenceUI>())
            for (var i = 0; i < 30 && Time.timeScale == 0f; i++) Call(story, "HandleNext");
        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.gameObject.SetActive(false);
        var boss = Object.FindAnyObjectByType<BossAI>(FindObjectsInactive.Include);
        boss.gameObject.SetActive(true);
        Time.captureDeltaTime = 1f / 30f;
        await Frames(10);
        boss.player = player.transform;
        player.maxHealth = player.currentHealth = 100000f;
        var arena = new Arena { player = player, boss = boss, anim = boss.GetComponent<Animator>(), agent = boss.GetComponent<NavMeshAgent>(), home = boss.transform.position };
        // The boss attacks as soon as it spawns: let that one end, so that every check starts from a clean state.
        arena.Set("attackTimer", 1000f);
        await arena.Until(() => !arena.Attacking, 12f);
        await Seconds(1f);
        arena.Set("attackTimer", 0f);
        return arena;
    }

    // ScreenCapture does nothing in batch mode, where the camera is rendered directly (no HUD in the picture).
    static void Snapshot(string path)
    {
        if (!Application.isBatchMode) { ScreenCapture.CaptureScreenshot(path); return; }
        var target = new RenderTexture(1280, 720, 24);
        RenderPipeline.SubmitRenderRequest(Camera.main, new RenderPipeline.StandardRequest { destination = target });
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image);
        Object.Destroy(target);
    }

    // The player stands still; between attacks both go back to their starting places.
    public static async Task<string> Fight(float distance, float minutes)
    {
        var a = await Enter();
        var slam = a.boss is BossSkeletonAI || a.boss is BossAmberDragonkinAI ? 3 : -1;
        var shot = $"Screenshots/phase1/1c-{(a.boss is BossSkeletonAI ? "skeleton" : "dragonkin")}-slam.png";
        var rows = new SortedDictionary<int, (int chosen, int hit, float longest, int recovered, int timedOut)>();
        var type = -1;
        bool was = false, landed = false, shoot = slam >= 0;
        var last = a.player.currentHealth;
        var from = 0f;
        try
        {
            a.Reset(distance);
            var until = Time.time + minutes * 60f;
            while (Time.time < until || was)
            {
                await Awaitable.NextFrameAsync();
                a.Look();
                var now = a.Attacking;
                if (now && !was)
                {
                    type = a.Type; landed = false; from = Flat(a.boss.transform.position, a.player.transform.position);
                    rows.TryGetValue(type, out var r); r.chosen++; rows[type] = r;
                }
                if (a.player.currentHealth < last && type >= 0 && !landed)
                {
                    landed = true;
                    var r = rows[type]; r.hit++; rows[type] = r;
                    if (type == slam && shoot) { Directory.CreateDirectory("Screenshots/phase1"); Snapshot(shot); shoot = false; }
                }
                last = a.player.currentHealth;
                if (!now && was)
                {
                    var r = rows[type];
                    var length = a.Get<float>("attackTime");
                    r.longest = Mathf.Max(r.longest, length);
                    if (a.Get<float>("idleTime") > 0.5f) r.recovered++;
                    else if (length > a.Get<float>("maxAttackDuration")) r.timedOut++;
                    rows[type] = r;
                    a.player.currentHealth = last = 100000f;
                    a.Reset(distance);
                }
                was = now;
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return $"{a.boss.name} d={distance} minutes={minutes} " + string.Join(" | ", rows.Select(p => $"type {p.Key}: chosen={p.Value.chosen} hit={p.Value.hit} longest={p.Value.longest:F2}s recovered={p.Value.recovered} timedOut={p.Value.timedOut}"));
    }

    // Present. Charge slams by the boss's own AI against a player standing still beyond spitRange.
    public static async Task<string> Charges(float distance, int tries)
    {
        var a = await Enter();
        int charged = 0, hit = 0;
        var gaps = new List<string>();
        try
        {
            for (var i = 0; i < tries; i++)
            {
                a.player.currentHealth = 100000f;
                a.Set("attackTimer", 0f);
                a.Reset(distance);
                if (!await a.Until(() => a.Attacking && a.Type == 3, 5f)) continue;
                charged++;
                await a.Until(() => !a.Attacking, 15f);
                if (a.player.currentHealth < 100000f) hit++;
                gaps.Add(Flat(a.boss.transform.position, a.player.transform.position).ToString("F1"));
                a.Set("attackTimer", 1000f);
                await Seconds(1f);
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return $"{Verdict(charged == tries)} charge slam from {distance} m: charges={charged} hit={hit} gapAtEnd=[{string.Join(",", gaps)}]";
    }

    // Present. The player walks (CharacterController.Move) straight away from the charging skeleton.
    public static async Task<string> Retreat(float speed)
    {
        var a = await Enter();
        var boss = (BossSkeletonAI)a.boss;
        var body = a.player.GetComponent<CharacterController>();
        var charging = typeof(BossSkeletonAI).GetField("isCharging", Private);
        try
        {
            a.Set("attackTimer", 0f);
            a.Reset(22f);
            var charged = await a.Until(() => a.Attacking && a.Type == 3, 5f);
            var start = a.player.transform.position;
            var began = Time.time;
            var slamAt = -1f;
            var gap = 0f;
            while (a.Attacking && Time.time - began < 15f)
            {
                var away = a.player.transform.position - boss.transform.position; away.y = 0f;
                body.Move(away.normalized * speed * Time.deltaTime);
                await Awaitable.NextFrameAsync();
                if (slamAt < 0f && !(bool)charging.GetValue(boss)) { slamAt = Time.time - began; gap = Flat(boss.transform.position, a.player.transform.position); }
            }
            return $"{Verdict(charged && !a.Attacking && slamAt >= 0f && slamAt <= boss.maxChargeTime + 0.2f)} retreat speed={speed}: playerWalked={Flat(start, a.player.transform.position):F1} m slamTriggeredAfter={slamAt:F2}s gapThen={gap:F2} attackEnded={!a.Attacking} attackLasted={a.Get<float>("attackTime"):F2}s";
        }
        finally { Time.captureDeltaTime = 0f; }
    }

    // Animation events off for one attack; then, on the skeleton, a forced cut in the middle of a charge.
    public static async Task<string> Stuck()
    {
        var a = await Enter();
        var sb = new StringBuilder();
        try
        {
            a.Reset(3f);
            await a.Until(() => a.Attacking, 8f);
            var type = a.Type;
            a.anim.fireEvents = false;
            await a.Until(() => !a.Attacking, 20f);
            var length = a.Get<float>("attackTime");
            var recovered = !a.Attacking && a.Get<float>("idleTime") > 0.5f;
            a.anim.fireEvents = true;
            var began = Time.time;
            a.Reset(3f);
            var again = await a.Until(() => a.Attacking, 8f);
            var wait = Time.time - began;
            var moved = await a.Until(() => !a.anim.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"), 2f);
            sb.AppendLine($"{Verdict(recovered && again && moved)} {a.boss.name} lost FinishAttack on type {type}: recoveredAfter={length:F2}s from the start of the attack; next attack {wait:F2}s later, animatorLeftLocomotion={moved}");

            if (a.boss is BossSkeletonAI skeleton)
            {
                await a.Until(() => !a.Attacking, 20f);
                var range = skeleton.slamRange;
                skeleton.slamRange = -1f;
                a.Set("maxAttackDuration", 2f);
                a.Set("attackTimer", 0f);
                a.Reset(22f);
                var charged = await a.Until(() => a.Attacking && a.Type == 3, 5f);
                await a.Until(() => !a.Attacking, 5f);
                var cut = a.Get<float>("attackTime");
                a.Set("maxAttackDuration", 10f);
                skeleton.slamRange = range;
                a.Set("attackTimer", 1000f);
                await Seconds(1f);
                var home = a.anim.GetCurrentAnimatorStateInfo(0).IsName("Locomotion");
                a.Set("attackTimer", 0f);
                a.Reset(3f);
                var next = await a.Until(() => a.anim.GetCurrentAnimatorStateInfo(0).IsName("Attack_1") || a.anim.GetCurrentAnimatorStateInfo(0).IsName("Attack_2") || a.anim.GetCurrentAnimatorStateInfo(0).IsName("Attack_3"), 5f);
                sb.AppendLine($"{Verdict(charged && home && next)} charge cut by maxAttackDuration=2: endedAfter={cut:F2}s backInLocomotion={home} nextAttackPlayed={next}");
            }
        }
        finally { a.anim.fireEvents = true; Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }

    // Dragonkin or Infinian: Space pressed over and over during one attack.
    public static async Task<string> SpaceKey()
    {
        var a = await Enter();
        var background = InputSystem.settings.backgroundBehavior;
        var view = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.EnableDevice(Keyboard.current);
        var frame = 0;
        void Feed()
        {
            if (InputState.currentUpdateType == InputUpdateType.Dynamic)
                InputSystem.QueueStateEvent(Keyboard.current, frame++ % 6 < 3 ? new KeyboardState(Key.Space) : new KeyboardState());
        }
        try
        {
            a.Reset(3f);
            await a.Until(() => a.Attacking, 8f);
            var type = a.Type;
            InputSystem.onBeforeUpdate += Feed;
            var presses = 0;
            while (a.Attacking)
            {
                await Awaitable.NextFrameAsync();
                if (Keyboard.current.spaceKey.wasPressedThisFrame) presses++;
            }
            var length = a.Get<float>("attackTime");
            var info = a.anim.GetCurrentAnimatorStateInfo(0);
            return $"{Verdict(presses > 3 && length > 1f)} {a.boss.name} type {type}: spacePressesDuringAttack={presses} attackLasted={length:F2}s endState={(info.IsName("Locomotion") ? "Locomotion" : "attack clip")} at {info.normalizedTime:F2}";
        }
        finally
        {
            InputSystem.onBeforeUpdate -= Feed;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = view;
            Time.captureDeltaTime = 0f;
        }
    }

    // Kills the boss in the middle of an attack.
    public static async Task<string> Death()
    {
        var a = await Enter();
        try
        {
            var hud = Object.FindAnyObjectByType<BossHealthHUD>(FindObjectsInactive.Include);
            var health = a.boss.GetComponent<EnemyHealth>();
            GameObject bar = null;
            if (hud)
            {
                hud.SetBoss(health, "check");
                bar = Field<GameObject>(hud, "root");
                bar.SetActive(true);
            }
            var drop = a.boss.GetComponent<BossShardDrop>();
            var shard = drop ? Field<GameObject>(drop, "shardPrefab") : null;
            int Shards() => shard ? Object.FindObjectsByType<Transform>().Count(t => t.name == shard.name + "(Clone)") : 0;
            var before = Shards();
            a.Reset(3f);
            await a.Until(() => a.Attacking, 8f);
            await Seconds(0.5f);
            var boss = a.boss.gameObject;
            var name = boss.name;
            var began = Time.time;
            health.TakeDamage(1000000);
            await Seconds(0.5f);
            var info = a.anim.GetCurrentAnimatorStateInfo(0);
            var dying = info.IsName("Death") || info.IsName("TillagemonBoss01_Damage_Die");
            var solid = boss.GetComponentsInChildren<Collider>().Count(c => c.enabled);
            var dropped = Shards() - before;
            var barGone = !bar || !bar.activeInHierarchy;
            await a.Until(() => !boss, 8f);
            var gone = Time.time - began;
            return $"{Verdict(dying && solid == 0 && dropped == (shard ? 1 : 0) && barGone && !boss)} {name} death: deathAnimation={dying} enabledColliders={solid} shardConfigured={(bool)shard} shardsDropped={dropped} hud={(bool)hud} barGone={barGone} destroyedAfter={gone:F2}s";
        }
        finally { Time.captureDeltaTime = 0f; }
    }

    // Prologue. The boss's own AI kills the player, and the story then loads Present.
    public static async Task<string> KilledByBoss()
    {
        var a = await Enter();
        try
        {
            a.Reset(6f);
            a.player.currentHealth = 1f;
            var giveUp = Time.unscaledTime + 60f;
            while (Time.timeScale > 0f && Time.unscaledTime < giveUp) await Awaitable.NextFrameAsync();
            await Frames(5);
            var died = Field<bool>(a.player, "isDead");
            var type = a.Type;
            var story = Object.FindAnyObjectByType<StorySequenceUI>();
            var presses = 0;
            for (var i = 0; i < 600 && SceneManager.GetActiveScene().name != "Present"; i++)
            {
                if (story && Time.timeScale == 0f && presses < 30) { Call(story, "HandleNext"); presses++; }
                await Awaitable.NextFrameAsync();
            }
            var scene = SceneManager.GetActiveScene().name;
            return $"{Verdict(died && scene == "Present")} killed by attack type {type}: died={died} storyPresses={presses} scene={scene}";
        }
        finally { Time.captureDeltaTime = 0f; }
    }

    // Present, Future or Past. An enemy that runs up to a still player must stop in range and hit with both attacks.
    public static async Task<string> Approach(string type)
    {
        var player = Player();
        var enemy = Object.FindObjectsByType<EnemyAI>().Where(e => e.name.StartsWith(type) && Mathf.Abs(e.transform.position.y) < 1f)
            .OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).First();
        foreach (var other in Object.FindObjectsByType<EnemyAI>()) if (other != enemy) other.gameObject.SetActive(false);
        var weapon = enemy.GetComponentInChildren<EnemyWeaponDamage>(true).GetComponent<Collider>();
        var anim = enemy.GetComponent<Animator>();
        enemy.player = player.transform;
        player.maxHealth = player.currentHealth = 5000f;
        var spot = default(NavMeshHit);
        var clear = Enumerable.Range(0, 24).Any(i => NavMesh.SamplePosition(enemy.transform.position + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * 8f, out spot, 0.5f, NavMesh.AllAreas)
            && !NavMesh.Raycast(enemy.transform.position, spot.position, out _, NavMesh.AllAreas));
        if (!clear) throw new InvalidOperationException($"No clear ground 8 m from {enemy.name}.");
        Place(player, spot.position + Vector3.up * 0.05f, enemy.transform.position - spot.position);
        Time.captureDeltaTime = 1f / 30f;
        int swings = 0, hits = 0, attack = 0;
        var used = new int[2];
        var landed = new int[2];
        var was = false;
        var hit = false;
        var last = player.currentHealth;
        try
        {
            // At least 10 completed swings with both attacks among them.
            var until = Time.time + 180f;
            while (Time.time < until && (swings < 10 || used[0] == 0 || used[1] == 0))
            {
                await Awaitable.FixedUpdateAsync();
                if (weapon.enabled && !was)
                {
                    hit = false;
                    attack = anim.GetCurrentAnimatorClipInfo(0)[0].clip.name.Contains("attack_2") ? 1 : 0;
                }
                if (player.currentHealth < last) hit = true;
                if (!weapon.enabled && was)
                {
                    swings++; used[attack]++;
                    if (hit) { hits++; landed[attack]++; }
                }
                was = weapon.enabled;
                last = player.currentHealth;
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        var ok = swings >= 10 && used[0] > 0 && used[1] > 0 && hits >= 0.9f * swings;
        return $"{Verdict(ok)} {enemy.name} from 8 m: swings={swings} hits={hits} attack1={landed[0]}/{used[0]} attack2={landed[1]}/{used[1]} distance={Flat(enemy.transform.position, player.transform.position):F2} attackRange={enemy.attackRange}";
    }

    // Batch mode draws no game view: render the main camera to a file.
    static void Shoot(string path)
    {
        var camera = Camera.main;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        RenderTexture.active = null;
        camera.targetTexture = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(target);
        Object.Destroy(image);
    }

    // Present, Future or Past. Three enemies of a type around a still player for 60 s: all swing, none flickers
    // between Chase and Attack, the player is hit, nothing is logged as an error.
    public static async Task<string> Group(string type)
    {
        var player = Player();
        var enemy = Object.FindObjectsByType<EnemyAI>().Where(e => e.name.StartsWith(type) && Mathf.Abs(e.transform.position.y) < 1f)
            .OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).First();
        foreach (var other in Object.FindObjectsByType<EnemyAI>()) if (other != enemy) other.gameObject.SetActive(false);
        player.maxHealth = player.currentHealth = 100000f;
        var centre = enemy.transform.position;
        Place(player, centre + Vector3.up * 0.05f);
        var group = new[] { enemy, Object.Instantiate(enemy), Object.Instantiate(enemy) };
        // Clear straight ground to the player, so nobody starts behind a wall.
        var spots = new List<Vector3>();
        for (var i = 0; i < 24 && spots.Count < 3; i++)
            if (NavMesh.SamplePosition(centre + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * 5f, out var spot, 0.5f, NavMesh.AllAreas)
                && !NavMesh.Raycast(centre, spot.position, out _, NavMesh.AllAreas) && spots.All(o => Flat(o, spot.position) > 2.5f)) spots.Add(spot.position);
        if (spots.Count < 3) throw new InvalidOperationException("No open ground around the player.");
        for (var i = 0; i < 3; i++)
        {
            group[i].player = player.transform;
            group[i].GetComponent<NavMeshAgent>().Warp(spots[i]);
        }
        var errors = 0;
        Application.LogCallback log = (message, trace, kind) => { if (kind != LogType.Log && kind != LogType.Warning) errors++; };
        Application.logMessageReceived += log;
        var states = group.Select(e => e.currentState).ToArray();
        var changes = new int[3];
        var swings = new int[3];
        var open = new bool[3];
        var shot = false;
        Time.captureDeltaTime = 1f / 30f;
        try
        {
            var until = Time.time + 60f;
            while (Time.time < until)
            {
                await Awaitable.FixedUpdateAsync();
                if (!shot && swings.Sum() >= 4) { Shoot($"Screenshots/phase1/mob-attacks/group-{type}.png"); shot = true; }
                for (var i = 0; i < 3; i++)
                {
                    if (group[i].currentState != states[i]) changes[i]++;
                    states[i] = group[i].currentState;
                    var now = group[i].GetComponentInChildren<EnemyWeaponDamage>(true).GetComponent<Collider>().enabled;
                    if (now && !open[i]) swings[i]++;
                    open[i] = now;
                }
            }
        }
        finally { Time.captureDeltaTime = 0f; Application.logMessageReceived -= log; }
        var ok = errors == 0 && swings.All(n => n >= 5) && changes.All(n => n <= 6) && player.currentHealth < 100000f;
        return $"{Verdict(ok)} 3x {type}: swings=[{string.Join(",", swings)}] stateChanges=[{string.Join(",", changes)}] errors={errors} playerLost={100000f - player.currentHealth} distances=[{string.Join(",", group.Select(e => Flat(e.transform.position, player.transform.position).ToString("F1")))}]";
    }

    // Any level. Copies of the boss and of one enemy per type die just before and just after each attack's first
    // event, with the player standing on them until the body is destroyed.
    public static async Task<string> DeadAttacks()
    {
        var player = Player();
        foreach (var story in Object.FindObjectsByType<StorySequenceUI>())
            for (var i = 0; i < 30 && Time.timeScale == 0f; i++) Call(story, "HandleNext");
        var subjects = Object.FindObjectsByType<EnemyAI>().GroupBy(e => e.name.Split(' ', '(')[0]).Select(g => (Component)g.First()).ToList();
        subjects.AddRange(Object.FindObjectsByType<BossAI>(FindObjectsInactive.Include).Take(1));
        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.gameObject.SetActive(false);
        foreach (var b in Object.FindObjectsByType<BossAI>()) b.gameObject.SetActive(false);
        var sb = new StringBuilder();
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            foreach (var subject in subjects)
            {
                var isBoss = subject is BossAI;
                var types = isBoss ? new[] { 0, 1, 2, 3, 4 } : new[] { 1, 2 };
                foreach (var type in types)
                    foreach (var moment in new[] { -0.1f, 0.05f })
                    {
                        var copy = Object.Instantiate(subject.gameObject, subject.transform.position, subject.transform.rotation);
                        copy.SetActive(true);
                        // The Prologue boss cannot die: make the copy an ordinary one.
                        if (copy.GetComponent<PrologueLastStand>()) { var h = copy.GetComponent<EnemyHealth>(); h.OnHealthChanged.RemoveAllListeners(); h.MinHealth = 0; }
                        var anim = copy.GetComponent<Animator>();
                        var boss = copy.GetComponent<BossAI>();
                        var ai = copy.GetComponent<EnemyAI>();
                        var weapons = copy.GetComponentsInChildren<EnemyWeaponDamage>(true).Select(w => w.GetComponent<Collider>()).ToArray();
                        var front = copy.transform.position + copy.transform.forward * (isBoss ? 3.5f : 1.8f) + Vector3.up * 0.1f;
                        if (boss) { boss.player = player.transform; typeof(BossAI).GetField("attackTimer", Private).SetValue(boss, 1000f); }
                        else { ai.player = player.transform; ai.enabled = false; }
                        Place(player, front, copy.transform.position - front);
                        player.maxHealth = player.currentHealth = 100000f;
                        await Seconds(0.5f);
                        if (boss) { typeof(BossAI).GetField("attackTimer", Private).SetValue(boss, 1000f); boss.GetType().GetMethod("TriggerAttack", Private).Invoke(boss, new object[] { type }); }
                        else anim.SetTrigger("Attack" + type);
                        AnimationClip clip = null;
                        var first = 0f;
                        var until = Time.time + 8f;
                        while (Time.time < until)
                        {
                            await Awaitable.NextFrameAsync();
                            var next = anim.GetNextAnimatorClipInfo(0);
                            var infos = next.Length > 0 ? next : anim.GetCurrentAnimatorClipInfo(0);
                            var state = next.Length > 0 ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
                            clip = infos.Length > 0 ? infos[0].clip : null;
                            var ev = clip ? clip.events.FirstOrDefault(e => e.functionName != "FinishAttack") : null;
                            if (ev == null) continue;
                            first = ev.time;
                            if (state.normalizedTime * clip.length >= ev.time + moment) break;
                        }
                        var open = weapons.Any(w => w.enabled);
                        var flying = Object.FindObjectsByType<ProjectileHit>().Length + Object.FindObjectsByType<DelayedAoE>().Length;
                        var before = player.currentHealth;
                        copy.GetComponent<EnemyHealth>().TakeDamage(1000000);
                        int frames = 0, live = 0;
                        var deadline = Time.time + 8f;
                        while (copy && Time.time < deadline)
                        {
                            var w = weapons.Length > 0 && weapons[0] ? weapons[0] : null;
                            Place(player, w ? w.transform.position - Vector3.up : copy.transform.position + copy.transform.forward);
                            await Awaitable.NextFrameAsync();
                            if (!copy) break;
                            frames++;
                            if (weapons.Any(c => c && c.enabled)) live++;
                        }
                        var lost = before - player.currentHealth;
                        var what = $"{subject.name.Split('(')[0]} attack {type} ({(clip ? clip.name : "none")}) killed {(moment < 0f ? "before" : "after")} the event at {first:F2}s: weaponOpenAtKill={open} framesWithOpenWeapon={live}/{frames} damageAfterDeath={lost} inFlightAtKill={flying} destroyed={!copy}";
                        sb.AppendLine($"{Verdict(!copy && live == 0 && lost == 0f && first > 0f)} {what}");
                        foreach (var p in Object.FindObjectsByType<ProjectileHit>()) Object.Destroy(p.gameObject);
                        foreach (var p in Object.FindObjectsByType<DelayedAoE>()) Object.Destroy(p.gameObject);
                        foreach (var p in Object.FindObjectsByType<InstantAoE>()) Object.Destroy(p.gameObject);
                    }
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }
}
