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

    // Future. Back to the boss, so nothing is blocked. A "window" is a stretch with at least one wing enabled.
    public static async Task<string> Wing(float distance)
    {
        var player = Player();
        var boss = Object.FindAnyObjectByType<BossAmberDragonkinAI>();
        var timer = typeof(BossAmberDragonkinAI).GetField("attackTimer", Private);
        player.maxHealth = player.currentHealth = 100000f;
        Time.captureDeltaTime = 1f / 60f;
        int swings = 0, hit = 0, hits = 0, worst = 0;
        try
        {
            timer.SetValue(boss, 1000f);
            boss.FinishAttack();
            await Frames(90);
            for (var n = 0; swings < 20 && n < 30; n++)
            {
                timer.SetValue(boss, 1000f);
                var forward = boss.transform.forward; forward.y = 0; forward.Normalize();
                Place(player, boss.transform.position + forward * distance + Vector3.up * 0.1f, forward);
                await Frames(10);
                bool left = false, right = false;
                int opened = 0, landed = 0;
                var last = player.currentHealth;
                void Close()
                {
                    if (opened == 0) return;
                    swings += opened; hits += landed; hit += Mathf.Min(landed, opened); worst = Mathf.Max(worst, landed - opened);
                    opened = landed = 0;
                }
                Call(boss, "TriggerAttack", n % 3);
                for (var f = 0; f < 270; f++)
                {
                    await Awaitable.NextFrameAsync();
                    timer.SetValue(boss, 1000f);
                    var l = boss.leftWingColliders[0].enabled;
                    var r = boss.rightWingColliders[0].enabled;
                    if (l && !left) opened++;
                    if (r && !right) opened++;
                    left = l; right = r;
                    landed += Mathf.RoundToInt((last - player.currentHealth) / Taken(player, 20f));
                    last = player.currentHealth;
                    if (!l && !r && f % 10 == 0) Close(); // the grace lets a hit from the last physics step arrive
                }
                Close();
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return $"{Verdict(swings >= 20 && worst <= 0 && hits > 0)} wing d={distance}: swings={swings} swingsThatHit={hit} totalHits={hits} mostExtraHitsInAWindow={worst}";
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
}
