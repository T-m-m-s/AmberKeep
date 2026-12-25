// Regular enemy pause, wall, swing and respawn checks. No editor APIs, so the file also runs in a player.
// Enter Play mode in the type's level (Present: Skeleton_*, Future: Amber_*, Past: Axe_knight, Paladin), then:
//   unity command script run --file AgentScripts/Phase1Checks7.cs --entry Phase1Checks7.<Name> --args '["Paladin"]' --timeout 600
// Entries: Walls, Pause, StepOut, Respawn (one type each), LastStand (no argument, loads its own scenes).
// Run each entry in a fresh Play session.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Phase1Checks7
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const float Frame = 1f / 30f;

    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Private).GetValue(o);
    static string Verdict(bool ok) => ok ? "PASS" : "FAIL";
    static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    static async Task Next() => await Awaitable.FixedUpdateAsync();
    static async Task Seconds(float s) { var until = Time.time + s; while (Time.time < until) await Next(); }

    static void Place(Component player, Vector3 pos, Vector3 facing)
    {
        var c = player.GetComponent<CharacterController>();
        c.enabled = false;
        facing.y = 0f;
        player.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing));
        c.enabled = true;
        Physics.SyncTransforms();
    }

    static void CloseStory()
    {
        foreach (var ui in Object.FindObjectsByType<StorySequenceUI>())
            for (var i = 0; i < 30 && Time.timeScale == 0f; i++) typeof(StorySequenceUI).GetMethod("HandleNext", Private).Invoke(ui, null);
    }

    static EnemyAI Nearest(string type, Vector3 from, ICollection<EnemyAI> except = null) =>
        Object.FindObjectsByType<EnemyAI>().Where(e => e.name.StartsWith(type) && Mathf.Abs(e.transform.position.y) < 1f && (except == null || !except.Contains(e)))
            .OrderBy(e => Vector3.Distance(e.transform.position, from)).First();

    static (PlayerStats, EnemyAI) Setup(string type)
    {
        CloseStory();
        var player = Object.FindAnyObjectByType<PlayerStats>();
        var enemy = Nearest(type, player.transform.position);
        foreach (var other in Object.FindObjectsByType<EnemyAI>()) if (other != enemy) other.gameObject.SetActive(false);
        player.maxHealth = player.currentHealth = 1e6f;
        enemy.player = player.transform;
        return (player, enemy);
    }

    // A point on clear NavMesh `distance` from `centre`, as near the direction `towards` as the ground allows.
    static Vector3 Around(Vector3 centre, Vector3 towards, float distance) =>
        TryAround(centre, towards, distance, out var spot) ? spot : throw new InvalidOperationException($"No clear ground {distance} m from {centre}.");

    static bool Clear(Vector3 centre, Vector3 towards, float distance) => TryAround(centre, towards, distance, out _);

    static bool TryAround(Vector3 centre, Vector3 towards, float distance, out Vector3 found)
    {
        towards.y = 0f;
        NavMesh.SamplePosition(centre, out var from, 2f, NavMesh.AllAreas);
        for (var i = 0; i < 24; i++)
        {
            var angle = (i + 1) / 2 * 15f * (i % 2 == 0 ? 1f : -1f);
            var p = from.position + Quaternion.Euler(0f, angle, 0f) * towards.normalized * distance;
            if (NavMesh.SamplePosition(p, out var spot, 0.4f, NavMesh.AllAreas) && !NavMesh.Raycast(from.position, spot.position, out _, NavMesh.AllAreas))
                { found = spot.position + Vector3.up * 0.05f; return true; }
        }
        found = default;
        return false;
    }

    static bool Swinging(Animator a, int locomotion) => a.IsInTransition(0) || a.GetCurrentAnimatorStateInfo(0).shortNameHash != locomotion;

    // ---- Wall and corner. ----

    static bool Wall(Vector3 from, Vector3 dir, out Vector3 normal)
    {
        normal = default;
        if (!Physics.Raycast(from, dir, out var hit, 1.2f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (Mathf.Abs(hit.normal.y) > 0.2f || hit.collider.GetComponentInParent<EnemyHealth>() || hit.collider.GetComponentInParent<PlayerStats>()) return false;
        normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
        return true;
    }

    // The spot, reachable from the enemy, where a player pushed by its own controller ends up furthest off the NavMesh.
    static bool Pressed(PlayerStats player, Vector3 centre, bool corner, out (Vector3 pos, float off) found)
    {
        var body = player.GetComponent<CharacterController>();
        var best = (pos: centre, off: -1f);
        found = best;
        var path = new NavMeshPath();
        NavMesh.SamplePosition(centre, out var origin, 2f, NavMesh.AllAreas);
        for (var x = -12; x <= 12; x++)
            for (var z = -12; z <= 12; z++)
            {
                if (!NavMesh.SamplePosition(origin.position + new Vector3(x, 0f, z), out var q, 0.5f, NavMesh.AllAreas) || Mathf.Abs(q.position.y - origin.position.y) > 0.3f) continue;
                if (!NavMesh.CalculatePath(origin.position, q.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                var walls = new List<Vector3>();
                for (var a = 0; a < 360; a += 45)
                    if (Wall(q.position + Vector3.up, Quaternion.Euler(0f, a, 0f) * Vector3.forward, out var n) && walls.All(o => Vector3.Dot(o, n) < 0.9f)) walls.Add(n);
                foreach (var n1 in walls)
                {
                    var second = walls.Where(n => Mathf.Abs(Vector3.Dot(n, n1)) < 0.3f).ToList();
                    if (corner && second.Count == 0) continue;
                    var n2 = corner ? second[0] : n1;
                    Place(player, q.position + Vector3.up * 0.05f, -n1);
                    for (var i = 0; i < 60; i++) body.Move((i % 2 == 0 ? -n1 : -n2) * 0.06f + Vector3.down * 0.02f);
                    var p = player.transform.position;
                    if (Mathf.Abs(p.y - q.position.y) > 0.4f || !NavMesh.SamplePosition(p, out var near, 1.5f, NavMesh.AllAreas)) continue;
                    var off = Flat(p, near.position);
                    if (off > 1f || off <= best.off + 0.005f) continue;
                    if (!NavMesh.CalculatePath(origin.position, near.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    // Room to start the enemy straight out from the wall.
                    if (!Clear(near.position, near.position - p, 5f)) continue;
                    best = (p, off);
                }
            }
        found = best;
        return best.off >= 0f;
    }

    public static async Task<string> Walls(string type)
    {
        var (player, enemy) = Setup(type);
        var agent = enemy.GetComponent<NavMeshAgent>();
        var weapon = enemy.GetComponentInChildren<EnemyWeaponDamage>(true).GetComponent<Collider>();
        // The type's spawn points in a fixed order, so every run presses the player into the same places.
        var spawns = Object.FindObjectsByType<EnemySpawnPoint>(FindObjectsInactive.Include)
            .Where(p => Field<GameObject>(p, "enemyPrefab") && Field<GameObject>(p, "enemyPrefab").name.StartsWith(type))
            .Select(p => (Field<Transform>(p, "spawnPoint") ? Field<Transform>(p, "spawnPoint") : p.transform).position)
            .Where(p => Mathf.Abs(p.y) < 1f).OrderBy(p => p.x).ThenBy(p => p.z).ToList();
        var sb = new StringBuilder();
        // Straight out from the wall: from 5 m, from just outside range, and already standing 2 m from the nearest
        // point the NavMesh gives for the player.
        foreach (var (corner, from) in new[] { (false, 5f), (false, enemy.attackRange + 0.6f), (false, 1.98f), (true, 5f), (true, enemy.attackRange + 0.6f), (true, 1.98f) })
        {
            enemy.gameObject.SetActive(false);
            (Vector3 pos, float off) found = default;
            var home = spawns.FirstOrDefault(h => Pressed(player, h, corner, out found));
            if (home == default) { sb.AppendLine($"FAIL {type}: no {(corner ? "corner" : "wall")} found"); continue; }
            var (pos, off) = found;
            Place(player, pos, home - pos);
            NavMesh.SamplePosition(pos, out var near, 1.5f, NavMesh.AllAreas);
            var start = Around(near.position, near.position - pos, from);
            enemy.gameObject.SetActive(true);
            agent.Warp(start);
            await Seconds(0.2f);
            Time.captureDeltaTime = Frame;
            player.currentHealth = 1e6f;
            var swings = 0;
            var was = false;
            try
            {
                var until = Time.time + 12f;
                while (Time.time < until)
                {
                    await Next();
                    if (weapon.enabled && !was) swings++;
                    was = weapon.enabled;
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            var lost = 1e6f - player.currentHealth;
            sb.AppendLine($"{Verdict(swings > 0 && lost > 0f)} {type} {(corner ? "corner" : "wall")}: from={from:F1} at={pos:F2} playerOffNavMesh={off:F2} swings={swings} damage={lost} state={enemy.currentState} distance={Flat(enemy.transform.position, player.transform.position):F2} attackRange={enemy.attackRange} stoppingDistance={agent.stoppingDistance} speed={agent.velocity.magnitude:F2}");
        }
        return sb.ToString();
    }

    // ---- Pause between swings. ----

    enum Out { None, Short, Long }

    // From the end of each swing to the start of the next, by the Animator, as the AI times it.
    static async Task<string> Gaps(PlayerStats player, EnemyAI enemy, string label)
    {
        var anim = enemy.GetComponent<Animator>();
        await Seconds(0.2f);
        var locomotion = anim.GetCurrentAnimatorStateInfo(0).shortNameHash;
        var range = enemy.attackRange;
        var forward = enemy.transform.forward;
        Vector3 Close() => Around(enemy.transform.position, forward, range - 0.3f);
        var spot = Close();
        Place(player, spot, enemy.transform.position - spot);
        var sb = new StringBuilder();
        Time.captureDeltaTime = Frame;
        try
        {
            var began = Time.time;
            var engaged = -1f;
            while (!Swinging(anim, locomotion) && Time.time - began < 10f)
            {
                await Next();
                if (engaged < 0f && enemy.currentState == EnemyAI.EnemyState.Attack) engaged = Time.time;
            }
            var first = Time.time - engaged;
            sb.AppendLine($"{Verdict(engaged >= 0f && first < 0.2f)} {label} first swing after entering Attack: {first:F2}s");
            foreach (var how in new[] { Out.None, Out.Short, Out.Long })
            {
                var gaps = new List<float>();
                var falls = new List<string>();
                for (var round = 0; round < 4; round++)
                {
                    var until = Time.time + 12f;
                    while (Swinging(anim, locomotion) && Time.time < until) await Next();
                    var ended = Time.time;
                    var back = ended;
                    if (how != Out.None)
                    {
                        var away = Around(enemy.transform.position, forward, range + 1.5f);
                        Place(player, away, enemy.transform.position - away);
                        back = ended + (how == Out.Short ? 0.3f : 1.15f);
                    }
                    var moved = how == Out.None;
                    float chaseFrom = -1f, chaseTo = -1f;
                    until = ended + 12f;
                    do
                    {
                        await Next();
                        if (enemy.currentState == EnemyAI.EnemyState.Chase)
                        {
                            var t = Field<float>(enemy, "attackTimer");
                            if (chaseFrom < 0f) chaseFrom = t;
                            chaseTo = t;
                        }
                        if (!moved && Time.time >= back)
                        {
                            var close = Close();
                            Place(player, close, enemy.transform.position - close);
                            moved = true;
                        }
                    } while (!Swinging(anim, locomotion) && Time.time < until);
                    gaps.Add(Time.time - ended);
                    if (chaseFrom >= 0f) falls.Add($"{chaseFrom:F2}>{chaseTo:F2}");
                }
                var ok = gaps.All(g => g >= enemy.minTimeBetweenAttacks - Frame - 0.001f && g < 11f);
                sb.AppendLine($"{Verdict(ok)} {label} {(how == Out.None ? "standing" : how == Out.Short ? "out 0.3s" : "out 1.15s")}: min={gaps.Min():F2} gaps=[{string.Join(",", gaps.Select(g => g.ToString("F2")))}] minTimeBetweenAttacks={enemy.minTimeBetweenAttacks}{(falls.Count > 0 ? $" attackTimerInChase=[{string.Join(" ", falls)}]" : "")}");
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        sb.AppendLine($"{Verdict(player.currentHealth < 1e6f)} {label} damage={1e6f - player.currentHealth}");
        return sb.ToString();
    }

    public static async Task<string> Pause(string type)
    {
        var (player, enemy) = Setup(type);
        return await Gaps(player, enemy, type);
    }

    public static async Task<string> Respawn(string type)
    {
        var (player, old) = Setup(type);
        if (EnemyRespawnManager.Instance == null) return $"FAIL {type}: no EnemyRespawnManager";
        var before = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include);
        var home = old.transform.position;
        EnemyRespawnManager.Instance.RespawnAllEnemies();
        await Seconds(0.3f);
        var enemy = Nearest(type, home, before);
        foreach (var other in Object.FindObjectsByType<EnemyAI>()) if (other != enemy) other.gameObject.SetActive(false);
        enemy.player = player.transform;
        return $"respawned {enemy.name}: new instance={!before.Contains(enemy)} oldDestroyed={!old}\n" + await Gaps(player, enemy, type + " respawned");
    }

    // ---- The player steps out of range in the middle of a swing. ----

    public static async Task<string> StepOut(string type)
    {
        var (player, enemy) = Setup(type);
        var anim = enemy.GetComponent<Animator>();
        await Seconds(0.2f);
        var locomotion = anim.GetCurrentAnimatorStateInfo(0).shortNameHash;
        var forward = enemy.transform.forward;
        var slides = new List<float>();
        var lengths = new List<float>();
        var chases = new List<float>();
        Time.captureDeltaTime = Frame;
        try
        {
            for (var round = 0; round < 4; round++)
            {
                var close = Around(enemy.transform.position, forward, enemy.attackRange - 0.3f);
                Place(player, close, enemy.transform.position - close);
                var until = Time.time + 12f;
                while (!Swinging(anim, locomotion) && Time.time < until) await Next();
                var from = enemy.transform.position;
                var away = Around(from, forward, 7f);
                Place(player, away, from - away);
                var began = Time.time;
                var slide = 0f;
                until = Time.time + 12f;
                while (Swinging(anim, locomotion) && Time.time < until)
                {
                    slide = Mathf.Max(slide, Flat(from, enemy.transform.position));
                    await Next();
                }
                slides.Add(slide);
                lengths.Add(Time.time - began);
                var gap = Flat(enemy.transform.position, away);
                await Seconds(1.5f);
                chases.Add(gap - Flat(enemy.transform.position, away));
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        var ok = slides.All(s => s < 0.05f) && chases.All(c => c > 0.5f);
        return $"{Verdict(ok)} {type}: slideDuringSwing=[{string.Join(",", slides.Select(s => s.ToString("F2")))}] swingLeft=[{string.Join(",", lengths.Select(s => s.ToString("F2")))}] closedIn1.5sAfter=[{string.Join(",", chases.Select(s => s.ToString("F2")))}]";
    }

    // ---- Prologue last stand, the player killed by something else during the telegraph. ----

    public static async Task<string> LastStand()
    {
        var sb = new StringBuilder();
        foreach (var respawnAt in new[] { 1f, 8f })
        {
            foreach (var scene in new[] { "Main Menu", "Prologue" })
            {
                Time.timeScale = 1f;
                if (scene == "Main Menu") SaveSystem.ClearSave();
                SceneManager.LoadScene(scene);
                for (var i = 0; i < 20; i++) await Awaitable.NextFrameAsync();
                if (scene == "Main Menu") CollectiblesInventory.Instance.ClearAll();
                CloseStory();
            }
            foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.gameObject.SetActive(false);
            var player = Object.FindAnyObjectByType<PlayerStats>();
            var boss = Object.FindAnyObjectByType<BossInfinianAI>(FindObjectsInactive.Include);
            boss.gameObject.SetActive(true);
            await Seconds(0.5f);
            boss.player = player.transform;
            var front = Around(boss.transform.position, boss.transform.forward, 6f);
            Place(player, front, boss.transform.position - front);
            var health = boss.GetComponent<EnemyHealth>();
            health.TakeDamage(1000000);
            await Seconds(0.5f);
            player.TakeDamage(1e9f, null);
            var killed = Time.unscaledTime;
            sb.AppendLine($"respawn pressed {respawnAt}s after the other death: dead={player.IsDead} bossHealth={health.currentHealth} timeScale={Time.timeScale}");
            var respawned = false;
            var deaths = 0;
            var wasDead = true;
            var until = Time.unscaledTime + 30f;
            while (Time.unscaledTime < until && SceneManager.GetActiveScene().name == "Prologue")
            {
                await Awaitable.NextFrameAsync();
                if (!player) break;
                if (!respawned && Time.unscaledTime - killed >= respawnAt)
                {
                    Field<UnityEngine.UI.Button>(Object.FindAnyObjectByType<DeathScreenUI>(FindObjectsInactive.Include), "respawnButton").onClick.Invoke();
                    respawned = true;
                    for (var i = 0; i < 5; i++) await Awaitable.NextFrameAsync();
                    sb.AppendLine($"  respawned: dead={player.IsDead} health={player.currentHealth} distanceToBoss={Flat(player.transform.position, boss.transform.position):F1}");
                    wasDead = player.IsDead;
                }
                if (respawned && player.IsDead && !wasDead) { deaths++; sb.AppendLine($"  killed again {Time.unscaledTime - killed:F2}s after the first death"); }
                wasDead = player.IsDead;
                if (deaths > 0) CloseStory();
                foreach (var ui in Object.FindObjectsByType<StorySequenceUI>())
                    if (deaths > 0 && Field<bool>(ui, "isOpen")) typeof(StorySequenceUI).GetMethod("HandleNext", Private).Invoke(ui, null);
            }
            var end = SceneManager.GetActiveScene().name;
            if (end == "Prologue")
                sb.AppendLine($"  30 s later: boss={(boss ? (boss.gameObject.activeInHierarchy ? "active" : "inactive") : "destroyed")} bossHealth={(health ? health.currentHealth : -1)} ai={(boss && boss.enabled ? "on" : "off")} playerDead={player.IsDead} playerHealth={player.currentHealth} timeScale={Time.timeScale} distanceToBoss={(boss ? Flat(player.transform.position, boss.transform.position) : -1f):F1}");
            sb.AppendLine($"{Verdict(end == "Present")} scene at the end={end} respawned={respawned} killedAgain={deaths}");
        }
        return sb.ToString();
    }
}
