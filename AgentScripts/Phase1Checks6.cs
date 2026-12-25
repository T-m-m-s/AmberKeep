// Dead casters and the Prologue boss's last stand. Each entry loads the scenes it needs, Main Menu first so that
// the collectible inventory exists. Enter Play mode anywhere, then:
//   unity command script run --file AgentScripts/Phase1Checks6.cs --entry Phase1Checks6.<Name> --timeout 600
// Entries: Spells, Reach, Blast, Save, Early.
// They write the real PlayerPrefs: run the editor with a private copy of the prefs folder.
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
using Object = UnityEngine.Object;

public static class Phase1Checks6
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const string Shots = "Screenshots/phase1/prologue-boss";
    const string Reward = "13";

    static PlayerStats Player => Object.FindAnyObjectByType<PlayerStats>();
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    static T Get<T>(object o, string name, Type type = null) => (T)(type ?? o.GetType()).GetField(name, Private).GetValue(o);
    static void Set(object o, string name, object value, Type type = null) => (type ?? o.GetType()).GetField(name, Private).SetValue(o, value);
    static void Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Private).Invoke(o, args);
    static string Verdict(bool ok) => ok ? "PASS" : "FAIL";
    static string Scene => SceneManager.GetActiveScene().name;
    static async Task Frames(int n) { for (var i = 0; i < n; i++) await Awaitable.NextFrameAsync(); }
    static async Task Seconds(float s) { var until = Time.time + s; while (Time.time < until) await Awaitable.NextFrameAsync(); }

    static void Place(Vector3 pos, Vector3 facing)
    {
        var c = Player.GetComponent<CharacterController>();
        c.enabled = false;
        facing.y = 0f;
        Player.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing));
        c.enabled = true;
        Physics.SyncTransforms();
    }

    // Presses Next until the story has closed. Returns the number of presses.
    static async Task<int> CloseStory()
    {
        var presses = 0;
        foreach (var story in Object.FindObjectsByType<StorySequenceUI>())
            while (presses < 30 && Get<bool>(story, "isOpen")) { Call(story, "HandleNext"); presses++; }
        await Frames(3);
        return presses;
    }

    static async Task Load(string scene)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
        await Frames(20);
        await CloseStory();
    }

    // A clean game in a level: no save, no collectibles, regular enemies off.
    static async Task Fresh(string scene)
    {
        await Load("Main Menu");
        SaveSystem.ClearSave();
        CollectiblesInventory.Instance.ClearAll();
        await Load(scene);
        foreach (var e in Object.FindObjectsByType<EnemyAI>()) e.gameObject.SetActive(false);
        Player.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    static int Rewards => CollectiblesInventory.Instance.GetCollectedIds().Count(x => x == Reward);
    static float BaseHealth => Get<float>(Player, "baseMaxHealth");
    static bool Popup => Get<GameObject>(TopRightPopupUI.Instance, "root").activeInHierarchy;

    // ---- A: spells of a dead caster. ----

    public static async Task<string> Spells()
    {
        var sb = new StringBuilder();
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            foreach (var (level, prefab, casts) in new[]
            {
                ("Past", "Boss_infinian/Boss_infinian", new[] { "CastSpellFromHand", "CastMassiveSpell", "CastSelfAoE", "CastDelayedGroundAoE" }),
                ("Prologue", null, new[] { "CastSpellFromHand", "CastMassiveSpell", "CastSelfAoE", "CastDelayedGroundAoE" }),
                ("Future", "Boss_amber_dragonkin/Boss_amber_dragonkin", new[] { "FireProjectile", "ExecuteAoESlam" }),
                ("Present", "Boss_skeleton/Boss_sekeleton", new[] { "FireSpitProjectile", "ExecuteSlamImpact" }),
            })
            {
                await Fresh(level);
                // The Prologue boss is the one in the scene; the others are copies of their prefabs.
                var source = prefab == null ? Find<BossInfinianAI>().gameObject
                    : AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{prefab}.prefab");
                if (prefab == null) source.SetActive(false);
                // Copies stand where the level's own boss does, on NavMesh that fits its agent.
                var own = Find<BossAI>().transform;
                var spot = own.position;
                var front = own.forward; front.y = 0f; front.Normalize();
                foreach (var b in Object.FindObjectsByType<BossAI>()) b.gameObject.SetActive(false);
                foreach (var cast in casts)
                    foreach (var dies in new[] { false, true })
                    {
                        var copy = Object.Instantiate(source, spot, Quaternion.LookRotation(front));
                        copy.SetActive(true);
                        var boss = copy.GetComponent<BossAI>();
                        Set(boss, "isDead", true, typeof(BossAI)); // no AI tick on the frames that run Start
                        boss.player = Player.transform;
                        var health = copy.GetComponent<EnemyHealth>();
                        if (copy.GetComponent<PrologueLastStand>()) { health.OnHealthChanged.RemoveAllListeners(); health.MinHealth = 0; }
                        await Frames(5);
                        boss.enabled = false;
                        Set(boss, "isDead", false, typeof(BossAI));
                        var slam = cast.EndsWith("Slam") || cast.EndsWith("SlamImpact");
                        var near = cast == "CastSelfAoE" ? 2f : 6f;
                        Player.maxHealth = Player.currentHealth = 100000f;
                        NavMesh.SamplePosition(spot + front * near, out var ground, 4f, NavMesh.AllAreas);
                        Place(ground.position + Vector3.up * 0.05f, -front);
                        if (slam)
                        {
                            var point = (Transform)boss.GetType().GetField("slamImpactPoint").GetValue(boss);
                            point.position = Player.transform.position + Vector3.up * 0.3f;
                        }
                        await Seconds(0.5f);
                        var before = Player.currentHealth;
                        // A slam has no spell: it is the event itself, here arriving after the death.
                        if (slam && dies) health.TakeDamage(1000000);
                        boss.GetType().GetMethod(cast).Invoke(boss, cast == "CastSpellFromHand" ? new object[] { 0 } : null);
                        var flying = Object.FindObjectsByType<ProjectileHit>().Length + Object.FindObjectsByType<DelayedAoE>().Length;
                        if (!slam && dies) health.TakeDamage(1000000);
                        await Seconds(4.5f);
                        var lost = before - Player.currentHealth;
                        sb.AppendLine($"{Verdict(health.IsDead == dies && (dies ? lost == 0f : lost > 0f))} {level} {cast} caster={(dies ? "dead" : "alive")}: inFlightAtKill={flying} lost={lost}");
                        foreach (var p in Object.FindObjectsByType<ProjectileHit>()) Object.Destroy(p.gameObject);
                        if (copy) Object.Destroy(copy);
                        await Frames(2);
                    }
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }

    // ---- B: the Prologue boss. ----

    sealed class Fight
    {
        public BossInfinianAI boss;
        public EnemyHealth health;
        public Vector3 front, forward;

        // The fight as the game starts it, the player `distance` in front of the boss.
        public static async Task<Fight> Start(float distance = 3f, bool fresh = true)
        {
            if (fresh) await Fresh("Prologue");
            var f = new Fight { boss = Find<BossInfinianAI>() };
            f.boss.gameObject.SetActive(true);
            f.health = f.boss.GetComponent<EnemyHealth>();
            await Frames(10);
            f.boss.player = Player.transform;
            Set(f.boss, "attackTimer", 1000f, typeof(BossAI));
            f.forward = f.boss.transform.forward; f.forward.y = 0f; f.forward.Normalize();
            f.front = f.boss.transform.position + f.forward * distance;
            NavMesh.SamplePosition(f.front, out var spot, 4f, NavMesh.AllAreas);
            f.front = spot.position + Vector3.up * 0.05f;
            Place(f.front, -f.forward);
            await Seconds(0.5f);
            return f;
        }
    }

    // Waits for the player to die (the story stops game time), then presses through the story.
    static async Task<(bool died, float after, bool iframes, bool blocking, int stories, int presses, float health)> Ending(Action each = null)
    {
        var began = Time.time;
        var giveUp = Time.unscaledTime + 20f;
        var roll = Player.GetComponent<PlayerRoll>();
        var anim = Player.GetComponent<Animator>();
        bool iframes = false, blocking = false;
        while (!Player.IsDead && Time.unscaledTime < giveUp)
        {
            each?.Invoke();
            iframes = roll.IFramesActive;
            blocking = anim.GetBool("Blocking");
            await Awaitable.NextFrameAsync();
        }
        var died = Player.IsDead;
        var after = Time.time - began;
        iframes |= roll.IFramesActive;
        await Frames(10);
        var stories = Object.FindObjectsByType<StorySequenceUI>().Count(s => Get<bool>(s, "isOpen"));
        var presses = 0;
        for (var i = 0; i < 600 && Scene != "Present"; i++)
        {
            foreach (var s in Object.FindObjectsByType<StorySequenceUI>())
                if (Get<bool>(s, "isOpen") && presses < 30) { Call(s, "HandleNext"); presses++; }
            await Awaitable.NextFrameAsync();
        }
        await Seconds(1f);
        return (died, after, iframes, blocking, stories, presses, Player.maxHealth);
    }

    static void Picture(string name)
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
        Directory.CreateDirectory(Shots);
        File.WriteAllBytes($"{Shots}/{name}.png", image.EncodeToPNG());
        Object.Destroy(image);
        Object.Destroy(target);
    }

    static async Task Click()
    {
        InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left, true));
        await Frames(3);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState());
    }

    // Each way of reaching 1 HP: a sword swing from a mouse click, one hit far larger than the health left, and a
    // hit in the middle of each of the five attacks.
    public static async Task<string> Reach()
    {
        var sb = new StringBuilder();
        var background = InputSystem.settings.backgroundBehavior;
        var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.EnableDevice(Mouse.current);
        Time.captureDeltaTime = 1f / 30f;
        try
        {
            foreach (var how in new[] { "sword", "overkill", "attack0", "attack1", "attack2", "attack3", "attack4" })
            {
                var f = await Fight.Start(how == "sword" ? 1.5f : 6f);
                var anim = f.boss.GetComponent<Animator>();
                Player.maxHealth = Player.currentHealth = 100000f; // nothing but the blast may end this
                var full = f.health.currentHealth;
                var midAttack = "";
                if (how == "sword")
                {
                    f.health.currentHealth = 2;
                    for (var i = 0; i < 6 && f.health.currentHealth > 1; i++) { await Click(); await Seconds(1f); }
                }
                else
                {
                    if (how.StartsWith("attack"))
                    {
                        Call(f.boss, "TriggerAttack", how[6] - '0');
                        await Seconds(0.8f);
                        midAttack = $" wasAttacking={Get<bool>(f.boss, "isAttacking", typeof(BossAI))}";
                    }
                    f.health.TakeDamage(how == "overkill" ? 1000000 : full - 1);
                }
                var at = Time.time;
                var rewards = Rewards;
                var popup = Popup;
                var max = Player.maxHealth; // the reward recalculates it from the base
                if (how == "sword") Picture("1-reward-popup");
                Player.maxHealth = Player.currentHealth = 100000f;
                f.health.TakeDamage(1);
                f.health.TakeDamage(1000000);
                var immortal = f.health.currentHealth == 1 && !f.health.IsDead;
                // Spells already out may still fly; nothing new may appear once the attack has had time to blend out.
                await Seconds(0.3f);
                var old = new HashSet<Object>(Object.FindObjectsByType<ProjectileHit>());
                foreach (var a in Object.FindObjectsByType<DelayedAoE>()) old.Add(a);
                var fresh = 0;
                var shot = false;
                var blast = false;
                var end = await Ending(() =>
                {
                    Set(f.boss, "attackTimer", 0f, typeof(BossAI));
                    fresh += Object.FindObjectsByType<ProjectileHit>().Count(p => old.Add(p));
                    fresh += Object.FindObjectsByType<DelayedAoE>().Count(a => a.enabled && old.Add(a));
                    if (how == "overkill" && !shot && Time.time - at > 1.5f) { Picture("2-telegraph"); shot = true; }
                    if (how == "overkill" && !blast && Time.time - at > 3.3f) { Picture("3-blast"); blast = true; }
                });
                var total = at > 0f ? end.after + 0.3f : 0f;
                sb.AppendLine($"{Verdict(rewards == 1 && popup && immortal && fresh == 0 && end.died && total > 3f && total < 4.5f && end.stories == 1 && Scene == "Present" && Mathf.Approximately(end.health, BaseHealth * 1.25f) && Rewards == 1)} {how}{midAttack}: rewards={rewards} popup={popup} maxAtReward={max} immortal={immortal} newSpells={fresh} died={end.died} {total:F2}s after 1 HP, storyOpen={end.stories} presses={end.presses} scene={Scene} maxHealth={end.health} (base {BaseHealth})");
            }
        }
        finally
        {
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            Time.captureDeltaTime = 0f;
        }
        return sb.ToString();
    }

    // Nothing avoids the blast.
    public static async Task<string> Blast()
    {
        var sb = new StringBuilder();
        Time.captureDeltaTime = 1f / 30f;
        try
        {
            foreach (var how in new[] { "standing", "blocking", "rolling", "farEnd", "behindPillar", "allCollectibles" })
            {
                var f = await Fight.Start();
                var roll = Player.GetComponent<PlayerRoll>();
                var anim = Player.GetComponent<Animator>();
                GameObject pillar = null;
                if (how == "farEnd") Place(f.boss.transform.position + f.forward * 30f, -f.forward);
                if (how == "behindPillar")
                {
                    pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pillar.transform.position = f.boss.transform.position + f.forward * 1.8f + Vector3.up * 2f;
                    pillar.transform.rotation = Quaternion.LookRotation(f.forward);
                    pillar.transform.localScale = new Vector3(3f, 8f, 0.8f);
                    Physics.SyncTransforms();
                }
                if (how == "allCollectibles")
                {
                    foreach (var g in AssetDatabase.FindAssets("t:CollectibleData"))
                    {
                        var item = AssetDatabase.LoadAssetAtPath<CollectibleData>(AssetDatabase.GUIDToAssetPath(g));
                        if (item.id != Reward && !item.id.StartsWith("shard")) CollectiblesInventory.Instance.AddCollectible(item);
                    }
                    Set(Player, "damageReductionPercent", 0.9f); // the cap: no collectible grants any today
                }
                Player.RestoreFull();
                if (how == "blocking") { Player.GetComponent<PlayerAttack>().enabled = false; anim.SetBool("Blocking", true); }
                f.health.TakeDamage(1000000);
                var had = Player.currentHealth;
                var hp = Player.maxHealth;
                var at = Time.time;
                var rolled = false;
                var end = await Ending(() =>
                {
                    if (how == "rolling" && !rolled && Time.time - at > 3.25f) { Call(roll, "RequestRoll"); rolled = true; }
                });
                if (pillar) Object.Destroy(pillar);
                var state = how == "rolling" ? end.iframes : how != "blocking" || end.blocking;
                sb.AppendLine($"{Verdict(end.died && state && had > 0f && end.after > 3f && end.after < 4.5f && end.stories == 1 && Scene == "Present")} {how}: health={had}/{hp} died={end.died} after={end.after:F2}s iframesAtHit={end.iframes} blockingAtHit={end.blocking} storyOpen={end.stories} scene={Scene}");
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }

    // Death by a spell during the telegraph, Save And Exit during the telegraph, the reward across Load Game and
    // New Game.
    public static async Task<string> Save()
    {
        var sb = new StringBuilder();
        Time.captureDeltaTime = 1f / 30f;
        try
        {
            var f = await Fight.Start(6f);
            f.boss.CastMassiveSpell();
            f.health.TakeDamage(1000000);
            Player.currentHealth = 1f;
            var end = await Ending();
            sb.AppendLine($"{Verdict(end.died && end.after < 2.5f && end.stories == 1 && Scene == "Present" && Rewards == 1 && Mathf.Approximately(end.health, BaseHealth * 1.25f))} spell during telegraph: died after={end.after:F2}s storyOpen={end.stories} presses={end.presses} scene={Scene} rewards={Rewards} maxHealth={end.health}");
            await Seconds(5f);
            sb.AppendLine($"{Verdict(Scene == "Present" && !Player.IsDead && Time.timeScale == 1f)} 5 s later: scene={Scene} dead={Player.IsDead} timeScale={Time.timeScale}");

            f = await Fight.Start();
            f.health.TakeDamage(1000000);
            await Seconds(1f);
            var pause = Find<PauseMenuUI>();
            pause.OpenPauseMenu();
            await Frames(10);
            pause.SaveAndExit();
            await Frames(30);
            var saved = SaveSystem.GetSavedCollectibleIds().Count(x => x == Reward);
            sb.AppendLine($"{Verdict(Scene == "Main Menu" && saved == 1)} Save And Exit during telegraph: scene={Scene} rewardInSave={saved}");

            CollectiblesInventory.Instance.ClearAll(); // as after a restart of the game
            Find<MainMenuManager>().OpenLoadGame();
            await Frames(30);
            var max = Player.maxHealth;
            f = await Fight.Start(3f, false);
            sb.AppendLine($"{Verdict(Scene == "Prologue" && Rewards == 1 && Mathf.Approximately(max, BaseHealth * 1.25f) && f.health.currentHealth == f.health.maxHealth)} Load Game: scene={Scene} rewards={Rewards} maxHealth={max} bossHealth={f.health.currentHealth}");
            TopRightPopupUI.Instance.Hide();
            f.health.TakeDamage(1000000);
            var again = Popup;
            end = await Ending();
            sb.AppendLine($"{Verdict(!again && Rewards == 1 && end.died && Scene == "Present" && Mathf.Approximately(end.health, BaseHealth * 1.25f))} second fight: popupAgain={again} rewards={Rewards} died={end.died} storyOpen={end.stories} scene={Scene} maxHealth={end.health}");

            var menu = Find<CollectibleMenuUI>();
            menu.OpenMenu();
            await Frames(10);
            var data = CollectiblesInventory.Instance.CollectedItems.First(x => x.id == Reward);
            menu.ShowDetails(data);
            await Frames(5);
            Picture("4-inventory");
            menu.CloseMenu();

            Find<PauseMenuUI>().OpenPauseMenu();
            Find<PauseMenuUI>().SaveAndExit();
            await Frames(30);
            CollectiblesInventory.Instance.ClearAll();
            Find<MainMenuManager>().OpenLoadGame();
            await Frames(40);
            sb.AppendLine($"{Verdict(Scene == "Present" && Rewards == 1 && Mathf.Approximately(Player.maxHealth, BaseHealth * 1.25f))} Present, Save And Exit, Load Game: scene={Scene} rewards={Rewards} maxHealth={Player.maxHealth}");

            await Load("Main Menu");
            Find<MainMenuManager>().NewGame();
            await Frames(5);
            await CloseStory();
            await Frames(30);
            sb.AppendLine($"{Verdict(Rewards == 0 && SaveSystem.GetSavedCollectibleIds().Count == 0 && Mathf.Approximately(Player.maxHealth, BaseHealth))} New Game: scene={Scene} rewards={Rewards} saved={SaveSystem.GetSavedCollectibleIds().Count} maxHealth={Player.maxHealth}");
        }
        finally { Time.captureDeltaTime = 0f; }
        return sb.ToString();
    }

    // Death before the boss is at 1 HP: as before, and no reward.
    public static async Task<string> Early()
    {
        Time.captureDeltaTime = 1f / 30f;
        try
        {
            var f = await Fight.Start(6f);
            f.health.TakeDamage(f.health.maxHealth - 2);
            Player.currentHealth = 1f;
            f.boss.CastMassiveSpell();
            var end = await Ending();
            return $"{Verdict(end.died && end.stories == 1 && Scene == "Present" && Rewards == 0 && Mathf.Approximately(end.health, BaseHealth))} death with the boss at 2 HP: died={end.died} storyOpen={end.stories} presses={end.presses} scene={Scene} rewards={Rewards} maxHealth={end.health}";
        }
        finally { Time.captureDeltaTime = 0f; }
    }
}
