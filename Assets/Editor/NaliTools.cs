using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Herramientas de configuración del proyecto Nali (menú Nali/...).
public static class NaliTools
{
    const string CLIPS = "Assets/Animations/Clips/";
    static readonly string[] PlayerSheets =
        { "Attack_sprite_nila_v1", "breath_animated_maya", "dead_sprite_nila", "jump_sprite_nila_v1", "walk_animated_maya" };

    // Pone el pivote de cada frame en los pies del personaje (centro del torso/piernas, borde inferior).
    // Así el collider no "salta" al voltear ni al cambiar de animación.
    [MenuItem("Nali/1 Corregir pivotes del jugador")]
    public static void FixPlayerPivots()
    {
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        foreach (var sheet in PlayerSheets)
        {
            string path = "Assets/Sprites/" + sheet + ".png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            bool wasReadable = ti.isReadable;
            if (!wasReadable) { ti.isReadable = true; ti.SaveAndReimport(); }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            ti.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
            float scale = (float)tex.width / srcW;

            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            foreach (var r in rects)
            {
                int x0 = Mathf.FloorToInt(r.rect.x * scale), y0 = Mathf.FloorToInt(r.rect.y * scale);
                int w = Mathf.Max(1, Mathf.FloorToInt(r.rect.width * scale)), h = Mathf.Max(1, Mathf.FloorToInt(r.rect.height * scale));
                w = Mathf.Min(w, tex.width - x0); h = Mathf.Min(h, tex.height - y0);
                Color[] px = tex.GetPixels(x0, y0, w, h);

                int minY = h, maxY = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 0.1f) { if (y < minY) minY = y; if (y > maxY) maxY = y; }
                if (maxY < 0) { continue; }

                int bandLo = minY + (int)((maxY - minY) * 0.15f), bandHi = minY + (int)((maxY - minY) * 0.5f);
                long sum = 0; int cnt = 0;
                for (int y = bandLo; y <= bandHi; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 0.1f) { sum += x; cnt++; }
                float cx = cnt > 0 ? (float)sum / cnt : w * 0.5f;

                r.alignment = SpriteAlignment.Custom;
                r.pivot = new Vector2(cx / w, (float)minY / h);
            }
            dp.SetSpriteRects(rects);
            dp.Apply();
            ti.isReadable = wasReadable;
            ti.SaveAndReimport();
        }
        Debug.Log("[Nali] Pivotes del jugador corregidos.");
    }

    [MenuItem("Nali/2 Reconstruir animators")]
    public static void BuildAnimators()
    {
        BuildPlayerAnimator();
        BuildEnemyAnimator("Assets/Animations/Enemy_animation_mushroom.controller", "Mushroom", "Mushroom");
        BuildEnemyAnimator("Assets/Animations/Enemy_animation_esqueleton.controller", "Skeleton", "Skeleton");
        AssetDatabase.SaveAssets();
        Debug.Log("[Nali] Animators reconstruidos.");
    }

    static void BuildPlayerAnimator()
    {
        var jump = Sheet("Assets/Sprites/jump_sprite_nila_v1.png");      // 0 impulso, 1 subida, 2 caída, 3 aterrizaje
        var attack = Sheet("Assets/Sprites/Attack_sprite_nila_v1.png");

        var rise = MakeClip(CLIPS + "Nali_Rise.anim", new[] { jump[0], jump[1] }, new[] { 0.07f, 0.1f }, false);
        var fall = MakeClip(CLIPS + "Nali_Fall.anim", new[] { jump[2] }, new[] { 0.1f }, true);
        var land = MakeClip(CLIPS + "Nali_Land.anim", new[] { jump[3] }, new[] { 0.1f }, false);
        var atk = MakeClip(CLIPS + "attack_prota.anim", attack, new[] { 0.05f, 0.06f, 0.12f, 0.12f }, false);
        var hurt = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIPS + "get_damage.anim");
        SetLoop(hurt, false);
        var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIPS + "Idle.anim");
        var runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIPS + "Run.anim");
        var deadClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIPS + "dead_prota.anim");

        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player_animation.controller");
        Param(ac, "Running", AnimatorControllerParameterType.Bool);
        Param(ac, "Jumping", AnimatorControllerParameterType.Bool);
        Param(ac, "VelY", AnimatorControllerParameterType.Float);
        Param(ac, "Attack", AnimatorControllerParameterType.Trigger);
        Param(ac, "Hurt", AnimatorControllerParameterType.Trigger);
        Param(ac, "Dying", AnimatorControllerParameterType.Trigger);

        var sm = Clear(ac);
        var idle = State(sm, "Idle", idleClip, new Vector2(300, 0));
        var run = State(sm, "Run", runClip, new Vector2(300, 120));
        run.speed = 1.4f;
        var sRise = State(sm, "Rise", rise, new Vector2(600, -60));
        var sFall = State(sm, "Fall", fall, new Vector2(600, 60));
        var sLand = State(sm, "Land", land, new Vector2(600, 180));
        var sAtk = State(sm, "Attack", atk, new Vector2(0, 260));
        var sHurt = State(sm, "Hurt", hurt, new Vector2(300, 260));
        var sDead = State(sm, "Dead", deadClip, new Vector2(600, 300));
        sm.defaultState = idle;

        Tr(idle, run).AddCondition(AnimatorConditionMode.If, 0, "Running");
        Tr(run, idle).AddCondition(AnimatorConditionMode.IfNot, 0, "Running");
        foreach (var ground in new[] { idle, run, sLand })
        {
            var up = Tr(ground, sRise); up.AddCondition(AnimatorConditionMode.If, 0, "Jumping"); up.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelY");
            var down = Tr(ground, sFall); down.AddCondition(AnimatorConditionMode.If, 0, "Jumping"); down.AddCondition(AnimatorConditionMode.Less, 0.1f, "VelY");
        }
        Tr(sRise, sFall).AddCondition(AnimatorConditionMode.Less, 0f, "VelY");
        Tr(sFall, sRise).AddCondition(AnimatorConditionMode.Greater, 1f, "VelY");
        Tr(sRise, sLand).AddCondition(AnimatorConditionMode.IfNot, 0, "Jumping");
        Tr(sFall, sLand).AddCondition(AnimatorConditionMode.IfNot, 0, "Jumping");
        Tr(sLand, run).AddCondition(AnimatorConditionMode.If, 0, "Running");
        Tr(sLand, idle, 1f);
        Tr(sAtk, idle, 1f);
        Tr(sHurt, idle, 1f);

        Any(sm, sAtk, "Attack");
        Any(sm, sHurt, "Hurt");
        Any(sm, sDead, "Dying");
        EditorUtility.SetDirty(ac);
    }

    static void BuildEnemyAnimator(string controllerPath, string folder, string prefix)
    {
        string dir = "Assets/Sprites/Monsters Creatures Fantasy/Sprites/" + folder + "/";
        var hitFrames = Sheet(dir + "Take Hit.png");
        var deathFrames = Sheet(dir + "Death.png");
        var hit = MakeClip(CLIPS + prefix + "_Hurt.anim", hitFrames, Enumerable.Repeat(0.07f, hitFrames.Length).ToArray(), false);
        var death = MakeClip(CLIPS + prefix + "_Death.anim", deathFrames, Enumerable.Repeat(0.12f, deathFrames.Length).ToArray(), false);

        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        Param(ac, "Hurt", AnimatorControllerParameterType.Trigger);
        Param(ac, "Die", AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        var walk = sm.defaultState;
        foreach (var cs in sm.states.ToArray()) { if (cs.state != walk) sm.RemoveState(cs.state); }
        foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);

        var sHurt = State(sm, "Hurt", hit, new Vector2(300, 120));
        var sDeath = State(sm, "Death", death, new Vector2(300, 240));
        Tr(sHurt, walk, 1f);
        Any(sm, sHurt, "Hurt");
        Any(sm, sDeath, "Die");
        EditorUtility.SetDirty(ac);
    }

    // Colliders del jugador en la escena abierta: cápsula centrada (pivote en los pies) sin fricción.
    [MenuItem("Nali/3 Configurar colliders del jugador")]
    public static void SetupPlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) { Debug.LogError("[Nali] No hay Player en la escena."); return; }
        Undo.RegisterFullObjectHierarchyUndo(player, "Nali setup player");

        // Sin collider de pies previo se asume que el transform ya está en los pies.
        float feetY = player.transform.position.y;
        var oldFeet = player.GetComponent<BoxCollider2D>();
        if (oldFeet != null) { feetY = oldFeet.bounds.min.y; Object.DestroyImmediate(oldFeet); }
        var poly = player.GetComponent<PolygonCollider2D>();
        if (poly != null) Object.DestroyImmediate(poly);

        var cap = player.GetComponent<CapsuleCollider2D>();
        if (cap == null) cap = player.AddComponent<CapsuleCollider2D>();
        cap.size = new Vector2(0.9f, 2.5f);
        cap.offset = new Vector2(0f, 1.25f);
        cap.sharedMaterial = NoFriction();

        var rb = player.GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var p = player.transform.position;
        player.transform.position = new Vector3(p.x, feetY + 0.02f, p.z);
        var ap = player.transform.Find("AttackPoint");
        if (ap != null) ap.localPosition = new Vector3(1.1f, 1.3f, 0f);

        var so = new SerializedObject(player.GetComponent<PlayerMovement>());
        so.FindProperty("attackHitDelay").floatValue = 0.12f;
        so.FindProperty("attackDuration").floatValue = 0.35f;
        so.FindProperty("attackRadius").floatValue = 0.9f;
        so.FindProperty("knockback").vector2Value = new Vector2(10f, 14f);
        so.ApplyModifiedProperties();

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("[Nali] Colliders del jugador configurados.");
    }

    // ---------- helpers ----------
    static PhysicsMaterial2D NoFriction()
    {
        const string path = "Assets/Physics/NoFriction.physicsMaterial2D";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (m == null) { m = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f }; AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static Sprite[] Sheet(string path)
    {
        var list = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToList();
        list.Sort((a, b) => Mathf.Abs(a.rect.y - b.rect.y) > 1f ? b.rect.y.CompareTo(a.rect.y) : a.rect.x.CompareTo(b.rect.x));
        return list.ToArray();
    }

    static AnimationClip MakeClip(string path, Sprite[] frames, float[] durations, bool loop)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip();
        clip.frameRate = 60;
        var keys = new List<ObjectReferenceKeyframe>();
        float t = 0f;
        for (int i = 0; i < frames.Length; i++)
        {
            keys.Add(new ObjectReferenceKeyframe { time = t, value = frames[i] });
            t += durations[Mathf.Min(i, durations.Length - 1)];
        }
        keys.Add(new ObjectReferenceKeyframe { time = t, value = frames[frames.Length - 1] });
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        SetLoop(clip, loop);
        if (isNew) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
        return clip;
    }

    static void SetLoop(AnimationClip clip, bool loop)
    {
        if (clip == null) return;
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        EditorUtility.SetDirty(clip);
    }

    static void Param(AnimatorController ac, string name, AnimatorControllerParameterType type)
    {
        if (!ac.parameters.Any(p => p.name == name)) ac.AddParameter(name, type);
    }

    static AnimatorStateMachine Clear(AnimatorController ac)
    {
        var sm = ac.layers[0].stateMachine;
        foreach (var cs in sm.states.ToArray()) sm.RemoveState(cs.state);
        foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);
        return sm;
    }

    static AnimatorState State(AnimatorStateMachine sm, string name, Motion clip, Vector2 pos)
    {
        var s = sm.AddState(name, pos);
        s.motion = clip;
        s.writeDefaultValues = false;
        return s;
    }

    static AnimatorStateTransition Tr(AnimatorState from, AnimatorState to, float exitTime = -1f)
    {
        var t = from.AddTransition(to);
        t.hasFixedDuration = true;
        t.duration = 0f;
        t.hasExitTime = exitTime >= 0f;
        if (t.hasExitTime) t.exitTime = exitTime;
        return t;
    }

    static void Any(AnimatorStateMachine sm, AnimatorState to, string trigger)
    {
        var t = sm.AddAnyStateTransition(to);
        t.hasFixedDuration = true;
        t.duration = 0f;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, trigger);
    }
}
