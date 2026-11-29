// Builds the "Beco" (alley) level and the "Sonho" (dream) cutscene scene out of
// pieces that already exist in the project (Bigode, the dog AI, narrator, level end,
// scene starter, camera rig). Menu: BIGODE > Montar Beco e Sonho.
// WARNING: running it again REBUILDS both scenes from scratch (manual edits in them are lost).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class BecoBuilder
{
    const string Template = "Assets/Scenes/Lab_Corredor_Perseg.unity";
    const string BecoScene = "Assets/Scenes/Beco.unity";
    const string SonhoScene = "Assets/Scenes/Sonho.unity";
    const string BecoArt = "Assets/Art/Cenarios/Beco/";
    const string SonhoArt = "Assets/Art/Cenarios/Sonho/";
    const int GroundLayer = 6;
    const int EnemyLayer = 8;
    const float BgHeight = 18f;

    // ------------------------------------------------------------------ entry points
    [MenuItem("BIGODE/Montar Beco e Sonho")]
    public static void BuildFromMenu()
    {
        if (!EditorUtility.DisplayDialog("Montar Beco e Sonho",
                "Isso RECRIA as cenas Beco e Sonho do zero. Mudancas feitas a mao nelas serao perdidas. Continuar?",
                "Montar", "Cancelar"))
            return;
        BuildAll();
    }

    public static void BatchBuild()
    {
        try
        {
            BuildAll();
            string shots = Environment.GetEnvironmentVariable("SHOT_DIR");
            if (!string.IsNullOrEmpty(shots)) TakeShots(shots);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    public static void BatchShotsOnly()
    {
        try { TakeShots(Environment.GetEnvironmentVariable("SHOT_DIR")); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void BuildAll()
    {
        ImportArt();
        BuildBeco();
        BuildSonho();
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[BecoBuilder] Beco e Sonho montados.");
    }

    // ------------------------------------------------------------------ art import
    static void ImportArt()
    {
        AssetDatabase.Refresh();
        Imp(BecoArt + "Beco_Fundo_A.png", 1168f / BgHeight, SpriteAlignment.BottomLeft);
        Imp(BecoArt + "Beco_Fundo_B.png", 1168f / BgHeight, SpriteAlignment.BottomLeft);
        Imp(BecoArt + "Beco_Fundo_C.png", 976f / BgHeight, SpriteAlignment.BottomLeft);
        Imp(BecoArt + "Beco_Fundo_D.png", 976f / BgHeight, SpriteAlignment.BottomLeft);
        Imp(BecoArt + "Beco_LabParede.png", 16f, SpriteAlignment.BottomLeft);
        Imp(BecoArt + "Beco_Muro.png", 32f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Beco_CaixaEmpurrar.png", 32f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Beco_CercaFresta.png", 32f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Beco_Cacamba.png", 1024f / 4.5f, SpriteAlignment.BottomCenter, false);
        Imp(BecoArt + "Beco_SacoLixo.png", 1024f / 1.5f, SpriteAlignment.BottomCenter, false);
        Imp(BecoArt + "Beco_Hidrante.png", 64f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Chuva_Gota.png", 32f, SpriteAlignment.Center);
        Imp(SonhoArt + "Sonho_Ceu.png", 10f, SpriteAlignment.BottomLeft);
        Imp(SonhoArt + "Sonho_Nuvem.png", 16f, SpriteAlignment.Center);
        Imp(SonhoArt + "Sonho_Deusa.png", 16f, SpriteAlignment.BottomCenter);
        Imp(SonhoArt + "Sonho_Brilho.png", 16f, SpriteAlignment.Center);
    }

    static void Imp(string path, float ppu, SpriteAlignment pivot, bool point = true)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) throw new Exception("Arte nao encontrada: " + path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 4096;
        ti.spritePixelsPerUnit = ppu;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteAlignment = (int)pivot;
        s.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
    }

    static Sprite Spr(string path)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sp == null) throw new Exception("Sprite nao carregou: " + path);
        return sp;
    }

    // ------------------------------------------------------------------ shared scene helpers
    class Ctx
    {
        public Scene scene;
        public GameObject bigode, dog, starter, end, cam, confinerGo, globalLight, luzes, narr;
        public Light2D lightTemplate;
        public NarratorTrigger narrTemplate;
        public Dictionary<string, AudioSource> voices = new Dictionary<string, AudioSource>();
        public Transform level;
    }

    static Ctx OpenFromTemplate(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null) AssetDatabase.DeleteAsset(path);
        if (!AssetDatabase.CopyAsset(Template, path)) throw new Exception("Nao consegui copiar " + Template);
        var c = new Ctx { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single) };
        var roots = c.scene.GetRootGameObjects();

        foreach (var go in roots)
        {
            string n = go.name;
            if (n == "Bigode") c.bigode = go;
            else if (n.StartsWith("Trovao")) c.dog = go;
            else if (n.StartsWith("SceneStarter")) { if (c.starter == null && IsEntrance(go)) c.starter = go; }
            else if (n.StartsWith("FimDoNivel")) { if (c.end == null) c.end = go; }
            else if (n == "CinemachineCamera") c.cam = go;
            else if (n == "LimiteCamera") c.confinerGo = go;
            else if (n == "Global Light 2D") c.globalLight = go;
            else if (n == "Luzes") c.luzes = go;
            else if (n.Contains("Narra")) c.narr = go;
        }
        if (c.starter == null) c.starter = roots.First(g => g.name.StartsWith("SceneStarter"));

        // keep one point light as a template before clearing the lab lights
        c.lightTemplate = c.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light2D>(true))
            .FirstOrDefault(l => l.lightType != Light2D.LightType.Global);
        if (c.lightTemplate != null)
        {
            var keep = UnityEngine.Object.Instantiate(c.lightTemplate.gameObject);
            keep.name = "_LightTemplate";
            keep.SetActive(false);
            c.lightTemplate = keep.GetComponent<Light2D>();
        }

        // delete everything that belongs to the lab level
        var keepSet = new HashSet<GameObject> { c.bigode, c.dog, c.starter, c.end, c.cam, c.confinerGo, c.globalLight, c.luzes, c.narr, c.lightTemplate ? c.lightTemplate.gameObject : null };
        string[] keepNames = { "Main Camera", "Global Volume", "EventSystem", "Canvas", "Limites cena" };
        foreach (var go in c.scene.GetRootGameObjects())
            if (!keepSet.Contains(go) && !keepNames.Contains(go.name))
                UnityEngine.Object.DestroyImmediate(go);
        if (c.luzes != null)
            for (int i = c.luzes.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(c.luzes.transform.GetChild(i).gameObject);

        // narrator: unpack the prefab, keep the voices, use the first trigger as template
        if (c.narr != null)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(c.narr))
                PrefabUtility.UnpackPrefabInstance(c.narr, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var a in c.narr.GetComponentsInChildren<AudioSource>(true)) c.voices[a.name] = a;
            var triggers = c.narr.GetComponentsInChildren<NarratorTrigger>(true);
            if (triggers.Length > 0)
            {
                var t = UnityEngine.Object.Instantiate(triggers[0].gameObject, c.narr.transform);
                t.name = "_NarradorTemplate";
                t.SetActive(false);
                c.narrTemplate = t.GetComponent<NarratorTrigger>();
            }
            foreach (var t in triggers) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        c.level = new GameObject("Fase").transform;
        return c;
    }

    static bool IsEntrance(GameObject go)
    {
        var s = go.GetComponent<SceneStarter>();
        return s != null && new SerializedObject(s).FindProperty("playEntrance").boolValue;
    }

    static void Finish(Ctx c)
    {
        if (c.lightTemplate != null) UnityEngine.Object.DestroyImmediate(c.lightTemplate.gameObject);
        if (c.narrTemplate != null) UnityEngine.Object.DestroyImmediate(c.narrTemplate.gameObject);
        EditorSceneManager.MarkSceneDirty(c.scene);
        EditorSceneManager.SaveScene(c.scene);
    }

    static GameObject Sprite(Ctx c, string name, Sprite s, float x, float y, int order, Transform parent = null, float scale = 1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent != null ? parent : c.level, false);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        sr.sharedMaterial = SpriteLitMaterial();
        return go;
    }

    static Material spriteLit;
    static Material SpriteLitMaterial()
    {
        if (spriteLit == null)
        {
            // same material the rest of the project uses (Philipe switched every sprite to Sprite-Lit-Default)
            var any = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/Caixa 1.prefab");
            spriteLit = any != null ? any.GetComponentInChildren<SpriteRenderer>().sharedMaterial : null;
        }
        return spriteLit;
    }

    static BoxCollider2D Solid(Ctx c, string name, float xMin, float yMin, float xMax, float yMax, int layer = GroundLayer, Transform parent = null)
    {
        var go = new GameObject(name) { layer = layer };
        go.transform.SetParent(parent != null ? parent : c.level, false);
        go.transform.position = new Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, 0f);
        var b = go.AddComponent<BoxCollider2D>();
        b.size = new Vector2(xMax - xMin, yMax - yMin);
        return b;
    }

    static void ColliderOnSprite(GameObject go, float widthFactor, float heightFactor, int layer = GroundLayer)
    {
        go.layer = layer;
        var sr = go.GetComponent<SpriteRenderer>();
        var size = sr.sprite.bounds.size;
        var b = go.AddComponent<BoxCollider2D>();
        b.size = new Vector2(size.x * widthFactor, size.y * heightFactor);
        b.offset = new Vector2(0f, b.size.y / 2f);
    }

    static void Narration(Ctx c, string name, string text, float xMin, float yMin, float xMax, float yMax, string voice = "Normal")
    {
        if (c.narrTemplate == null) { Debug.LogWarning("Sem narrador modelo"); return; }
        var go = UnityEngine.Object.Instantiate(c.narrTemplate.gameObject, c.narr.transform);
        go.name = name;
        go.SetActive(true);
        go.transform.position = new Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, 0f);
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        float hx = (xMax - xMin) / 2f, hy = (yMax - yMin) / 2f;
        var poly = go.GetComponent<PolygonCollider2D>();
        if (poly != null)
        {
            poly.offset = Vector2.zero;
            poly.pathCount = 1;
            poly.SetPath(0, new[] { new Vector2(-hx, -hy), new Vector2(hx, -hy), new Vector2(hx, hy), new Vector2(-hx, hy) });
        }
        var so = new SerializedObject(go.GetComponent<NarratorTrigger>());
        so.FindProperty("narration").stringValue = text;
        so.FindProperty("showOnlyOnce").boolValue = true;
        if (c.voices.TryGetValue(voice, out var src)) so.FindProperty("voiceSource").objectReferenceValue = src;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Lamp(Ctx c, float x, float y, Color color, float radius, float intensity)
    {
        if (c.lightTemplate == null || c.luzes == null) return;
        var go = UnityEngine.Object.Instantiate(c.lightTemplate.gameObject, c.luzes.transform);
        go.name = "Luz";
        go.SetActive(true);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.rotation = Quaternion.identity;
        var l = go.GetComponent<Light2D>();
        l.color = color;
        l.intensity = intensity;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = radius * 0.15f;
        l.pointLightOuterAngle = 360f;
        l.pointLightInnerAngle = 360f;
    }

    static void SetupCommon(Ctx c, Vector2 bigodePos, Vector2 entranceOffset, float levelWidth, float camBottom, float camTop,
                            Color globalColor, float globalIntensity, string endPrompt, string endMessage, string nextScene, Vector2 endPos)
    {
        // Bigode
        c.bigode.transform.position = new Vector3(bigodePos.x, bigodePos.y, 0f);
        c.bigode.transform.rotation = Quaternion.identity;

        // entrance animation
        var st = new SerializedObject(c.starter.GetComponent<SceneStarter>());
        st.FindProperty("playEntrance").boolValue = true;
        st.FindProperty("player").objectReferenceValue = c.bigode.GetComponent<PlayerController2D>();
        st.FindProperty("useCurrentPlayerPositionAsTarget").boolValue = true;
        st.FindProperty("startOffset").vector2Value = entranceOffset;
        st.FindProperty("disableDuringEntrance").arraySize = 0;
        st.ApplyModifiedPropertiesWithoutUndo();
        c.starter.transform.position = new Vector3(bigodePos.x, bigodePos.y, 0f);

        // level end
        c.end.transform.position = new Vector3(endPos.x, endPos.y, 0f);
        var le = new SerializedObject(c.end.GetComponentInChildren<LevelEndTrigger>());
        le.FindProperty("promptMessage").stringValue = endPrompt;
        le.FindProperty("endMessage").stringValue = endMessage;
        le.FindProperty("nextSceneName").stringValue = nextScene;
        le.ApplyModifiedPropertiesWithoutUndo();

        // camera confiner (root LimiteCamera box)
        var conf = c.confinerGo.GetComponent<BoxCollider2D>();
        c.confinerGo.transform.position = new Vector3(levelWidth / 2f, (camBottom + camTop) / 2f, 0f);
        conf.offset = Vector2.zero;
        conf.size = new Vector2(levelWidth, camTop - camBottom);
        if (c.cam != null) c.cam.transform.position = new Vector3(bigodePos.x, bigodePos.y + 3f, c.cam.transform.position.z);

        // side walls / old floor of the template
        var lim = c.scene.GetRootGameObjects().First(g => g.name == "Limites cena").transform;
        foreach (Transform t in lim)
        {
            var b = t.GetComponent<BoxCollider2D>();
            if (b == null) continue;
            if (t.name == "Limites") { t.position = new Vector3(-0.5f - b.size.x / 2f, 5f, 0f); b.offset = Vector2.zero; b.size = new Vector2(b.size.x, 40f); }
            else if (t.name == "Limites (1)") { t.position = new Vector3(levelWidth + 0.5f + b.size.x / 2f, 5f, 0f); b.offset = Vector2.zero; b.size = new Vector2(b.size.x, 40f); }
            else if (t.name == "Limites (2)") { t.position = new Vector3(levelWidth / 2f, -6f, 0f); b.offset = Vector2.zero; b.size = new Vector2(levelWidth + 4f, 1f); }
        }

        // ground for Bigode and the dog
        Solid(c, "Chao", -2f, -2f, levelWidth + 2f, 0f);

        // night lighting
        if (c.globalLight != null)
        {
            var gl = c.globalLight.GetComponent<Light2D>();
            gl.color = globalColor;
            gl.intensity = globalIntensity;
        }
    }

    static Material ParticleMat(string name, Sprite sprite)
    {
        string path = "Assets/Art/Cenarios/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.mainTexture = sprite.texture;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ BECO
    // world position of a pixel of a background placed with bottom-left pivot at (ox, oy)
    static Vector2 Px(float ox, float oy, float ppu, float imgH, float px, float pyFromTop) =>
        new Vector2(ox + px / ppu, oy + (imgH - pyFromTop) / ppu);

    static void BuildBeco()
    {
        var c = OpenFromTemplate(BecoScene);
        const float L = 130f;
        var bg = new GameObject("Fundo").transform; bg.SetParent(c.level, false);
        var props = new GameObject("Objetos").transform; props.SetParent(c.level, false);

        // ---------- backgrounds: lab wall + 4 different alley pieces (no repeats)
        float ppuA = 1168f / BgHeight, ppuC = 976f / BgHeight;
        float ax = 11f, ay = -0.178f * BgHeight;
        float bx = ax + 1016f / ppuA, by = -0.144f * BgHeight;
        float cx = bx + 1016f / ppuA, cy = -0.139f * BgHeight;
        float dx = cx + 2400f / ppuC, dy = -0.15f * BgHeight;
        Sprite(c, "Fundo_A", Spr(BecoArt + "Beco_Fundo_A.png"), ax, ay, -20, bg);
        Sprite(c, "Fundo_B", Spr(BecoArt + "Beco_Fundo_B.png"), bx, by, -20, bg);
        Sprite(c, "Fundo_C", Spr(BecoArt + "Beco_Fundo_C.png"), cx, cy, -20, bg);
        Sprite(c, "Fundo_D", Spr(BecoArt + "Beco_Fundo_D.png"), dx, dy, -20, bg);
        Sprite(c, "Laboratorio_Parede", Spr(BecoArt + "Beco_LabParede.png"), 0f, -0.05f, -8, bg);

        // ---------- the lab window Bigode jumps out of (sill top at y = 81px/16)
        float sill = 81f / 16f - 0.05f;
        Solid(c, "Parapeito", 106f / 16f, sill - 0.3f, 174f / 16f, sill);

        // ---------- PUZZLE: push the box to the wall to climb it
        float wallX = cx; // the wall also hides the seam between pieces B and C
        var wall = Sprite(c, "Muro", Spr(BecoArt + "Beco_Muro.png"), wallX, 0f, -4, props);
        var wb = Solid(c, "Muro_Colisor", wallX - 1.2f, 0f, wallX + 1.2f, 4.1f);
        wb.transform.SetParent(wall.transform, true);

        var box = Sprite(c, "Caixa_Empurravel", Spr(BecoArt + "Beco_CaixaEmpurrar.png"), 24f, 0.02f, 4, props);
        ColliderOnSprite(box, 0.98f, 0.98f);
        var rb = box.AddComponent<Rigidbody2D>();
        rb.mass = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // ---------- seam covers and street props
        var saco = Spr(BecoArt + "Beco_SacoLixo.png");
        var cacamba = Spr(BecoArt + "Beco_Cacamba.png");
        Sprite(c, "SacoLixo", saco, bx - 0.4f, -0.05f, -3, props);
        Sprite(c, "SacoLixo", saco, bx + 0.6f, -0.05f, -3, props, 0.8f);
        Sprite(c, "SacoLixo", saco, 18f, -0.05f, -3, props, 0.7f);

        foreach (float x in new[] { 70f, dx, 117f })
        {
            var cb = Sprite(c, "Cacamba", cacamba, x, -0.33f, 2, props);
            var col = Solid(c, "Cacamba_Colisor", x - 1.85f, 0f, x + 1.85f, 1.95f);
            col.transform.SetParent(cb.transform, true);
            Sprite(c, "SacoLixo", saco, x + 2.6f, -0.05f, 3, props, 0.75f);
        }
        var hid = Sprite(c, "Hidrante", Spr(BecoArt + "Beco_Hidrante.png"), 98f, -0.05f, 2, props);
        ColliderOnSprite(hid, 0.6f, 0.95f);
        // stack of (fixed) boxes to jump over during the chase
        var caixa = Spr(BecoArt + "Beco_CaixaEmpurrar.png");
        foreach (var p in new[] { new Vector2(107f, 0f), new Vector2(108.5f, 0f), new Vector2(107.8f, 1.375f) })
        {
            var b = Sprite(c, "Caixa_Fixa", caixa, p.x, p.y, 3, props);
            ColliderOnSprite(b, 0.98f, 1f);
        }

        // ---------- the narrow passage: the dog can't fit, Bigode can
        float fenceX = 124.5f;
        Sprite(c, "Cerca_Fresta", Spr(BecoArt + "Beco_CercaFresta.png"), fenceX, -0.05f, 6, props, 1.3f);
        Lamp(c, fenceX + 1.5f, 0.6f, new Color(1f, 0.85f, 0.55f), 2.2f, 1.2f); // light behind the gap so it reads as a way out
        var block = Solid(c, "Bloqueio_Cachorro (so o cao bate)", fenceX - 0.3f, 0f, fenceX + 0.3f, 8f, EnemyLayer, props);
        if (!Physics2D.GetIgnoreLayerCollision(7, EnemyLayer)) Debug.LogWarning("[BecoBuilder] Player colide com Enemy: o Bigode nao vai passar pela fresta!");
        if (Physics2D.GetIgnoreLayerCollision(EnemyLayer, EnemyLayer)) Debug.LogWarning("[BecoBuilder] Enemy nao colide com Enemy: o cachorro vai atravessar a cerca!");

        // ---------- the stray dog (Trovao's AI and sprites, tinted until it gets its own art)
        c.dog.name = "CaoVadio";
        c.dog.transform.position = new Vector3(62f, 0.05f, 0f);
        foreach (var sr in c.dog.GetComponentsInChildren<SpriteRenderer>(true)) sr.color = new Color(0.78f, 0.6f, 0.45f);
        var ai = new SerializedObject(c.dog.GetComponent<EnemyChaseAI2D>());
        ai.FindProperty("patrolPoints").arraySize = 0;
        ai.FindProperty("player").objectReferenceValue = c.bigode.transform;
        ai.FindProperty("detectionRadius").floatValue = 7f;
        ai.FindProperty("loseRadius").floatValue = 60f;
        ai.FindProperty("chaseSpeed").floatValue = 6.3f;
        ai.FindProperty("maxSlowdown").floatValue = 0.15f;
        ai.FindProperty("jumpForce").floatValue = 8f;
        ai.ApplyModifiedPropertiesWithoutUndo();

        // ---------- narration
        Narration(c, "Narrador_Janela", "Ar fresco... e chuva! Nunca pensei que ia gostar de me molhar. Mas que lugar é esse? Nada aqui tem cheiro de casa.", 6f, 3f, 14f, 10f);
        Narration(c, "Narrador_Muro", "Um muro alto demais pra pular... Mas aquela caixa lá atrás parece leve. E se eu empurrar ela até aqui?", 33f, 0f, wallX - 1.3f, 6f);
        Narration(c, "Narrador_Cachorro", "Shhh... tem um cachorro dormindo lá embaixo. E ele não parece nada amigável.", wallX - 1.2f, 4f, wallX + 3f, 10f);
        Narration(c, "Narrador_Corre", "Ele acordou! Corre, Bigode! Segura o Shift, mas cuidado com o fôlego!", 63f, 0f, 69f, 8f);
        Narration(c, "Narrador_Fresta", "Ali! Uma fresta na cerca... pequena demais pra ele!", 112f, 0f, 118f, 8f);
        Narration(c, "Narrador_Ufa", "Ufa... ele não cabe aqui. Mas também não vai embora. Melhor descansar um pouco...", fenceX + 1.6f, 0f, L, 8f);

        // ---------- lights (lamps painted on the backgrounds + the lab window)
        Color warm = new Color(1f, 0.78f, 0.45f);
        var lampA = Px(ax, ay, ppuA, 1168f, 381f, 305f);
        var lampB = Px(bx, by, ppuA, 1168f, 112f, 488f);
        Lamp(c, lampA.x, lampA.y, warm, 7f, 1.1f);
        Lamp(c, lampB.x, lampB.y, warm, 7f, 1.1f);
        var doorC = Px(cx, cy, ppuC, 976f, 1164f, 558f); Lamp(c, doorC.x, doorC.y, warm, 5f, 1f);
        var neonC = Px(cx, cy, ppuC, 976f, 240f, 360f); Lamp(c, neonC.x, neonC.y, new Color(1f, 0.35f, 0.85f), 6f, 1.2f);
        foreach (var p in new[] { new Vector2(168f, 474f), new Vector2(892f, 476f), new Vector2(1836f, 404f) })
        { var w = Px(dx, dy, ppuC, 976f, p.x, p.y); Lamp(c, w.x, w.y, warm, 5f, 0.9f); }
        var neonD = Px(dx, dy, ppuC, 976f, 1380f, 420f); Lamp(c, neonD.x, neonD.y, new Color(0.85f, 0.35f, 1f), 6f, 1.1f);
        Lamp(c, 140f / 16f, sill + 1.6f, new Color(0.6f, 0.95f, 1f), 6f, 1.3f); // cold lab light out of the window

        SetupCommon(c, new Vector2(10.2f, sill + 0.02f), new Vector2(-2.7f, 0f), L, -2.45f, 14.6f,
                    new Color(0.6f, 0.68f, 0.95f), 0.78f,
                    "Pressione E para descansar", "", "Sonho", new Vector2(L - 2.5f, 1f));

        // ---------- rain (follows the camera, simulated in world space)
        var mainCam = c.scene.GetRootGameObjects().First(g => g.name == "Main Camera");
        var rain = new GameObject("Chuva");
        rain.transform.SetParent(mainCam.transform, false);
        rain.transform.localPosition = new Vector3(2f, 10f, 10f);
        rain.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var ps = rain.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 1.3f;
        main.startSpeed = 22f;
        main.startSize3D = true;
        main.startSizeX = 0.07f; main.startSizeY = 0.6f; main.startSizeZ = 1f;
        main.maxParticles = 3000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(0.8f, 0.85f, 1f, 0.55f);
        main.prewarm = true;
        var em = ps.emission; em.rateOverTime = 700f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 4f, 0.1f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-2.5f); vel.y = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(0f);
        var pr = rain.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.sharedMaterial = ParticleMat("Chuva", Spr(BecoArt + "Chuva_Gota.png"));
        pr.sortingOrder = 60;

        Finish(c);
    }

    // ------------------------------------------------------------------ SONHO
    static void BuildSonho()
    {
        var c = OpenFromTemplate(SonhoScene);
        const float L = 64f;
        var bg = new GameObject("Fundo").transform; bg.SetParent(c.level, false);
        var props = new GameObject("Nuvens").transform; props.SetParent(c.level, false);

        Sprite(c, "Ceu", Spr(SonhoArt + "Sonho_Ceu.png"), 0f, -3.5f, -20, bg);

        var nuvem = Spr(SonhoArt + "Sonho_Nuvem.png");
        for (float x = -1f; x < L + 2f; x += 3.4f)
            Sprite(c, "Nuvem_Chao", nuvem, x, -0.45f, -5, props, 1.1f);

        // steps up to the goddess' cloud
        var steps = new[] { new Vector2(27f, 1.6f), new Vector2(32.5f, 3.1f), new Vector2(38f, 4.6f) };
        foreach (var p in steps) OneWayCloud(c, props, nuvem, p.x, p.y, 1f);
        for (float x = 43f; x <= 61f; x += 3.4f) Sprite(c, "Nuvem_Altar", nuvem, x, 3.35f, -4, props, 1.1f);
        var altar = Solid(c, "Altar_Colisor", 41f, 3.0f, 63f, 3.6f, GroundLayer, props);
        var eff = altar.gameObject.AddComponent<PlatformEffector2D>(); eff.useOneWay = true; eff.surfaceArc = 160f;
        altar.usedByEffector = true;

        Sprite(c, "Deusa_Gata", Spr(SonhoArt + "Sonho_Deusa.png"), 57f, 3.45f, -2, c.level);
        Lamp(c, 57f, 8.5f, new Color(1f, 0.85f, 0.5f), 9f, 1.4f);
        Lamp(c, 20f, 6f, new Color(0.7f, 0.5f, 1f), 10f, 0.8f);

        // the dog stays out of the dream
        if (c.dog != null) UnityEngine.Object.DestroyImmediate(c.dog);

        Narration(c, "Narrador_Acorda", "Hm? A chuva parou... o cheiro de lixo sumiu... Eu estou sonhando?", 1f, 0f, 9f, 6f);
        Narration(c, "Narrador_Chamado", "Que estranho. Parece que alguém está me chamando lá em cima...", 15f, 0f, 24f, 6f);
        Narration(c, "Deusa_1", "Pequeno Bigode... Eu vi você escapar das gaiolas e correr na chuva.", 41f, 3.6f, 47f, 9f, "Fina");
        Narration(c, "Deusa_2", "Eu sou a Deusa Gata, guardiã das sete vidas de todos os gatos. Lá fora, as ruas têm seus próprios predadores.", 47f, 3.6f, 51f, 9f, "Fina");
        Narration(c, "Deusa_3", "Quando a fome e o medo apertarem, siga o cheiro de casa. Ele vai te dar forças para saltar mais alto do que nunca. Agora... acorde.", 51f, 3.6f, 55f, 9f, "Fina");

        // floating sparkles
        var mainCam = c.scene.GetRootGameObjects().First(g => g.name == "Main Camera");
        var sp = new GameObject("Brilhos");
        sp.transform.SetParent(mainCam.transform, false);
        sp.transform.localPosition = new Vector3(0f, -2f, 10f);
        var ps = sp.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 5f; main.startSpeed = 0.6f; main.startSize = 0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true; main.maxParticles = 300;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.6f, 0.9f), new Color(0.7f, 0.6f, 1f, 0.9f));
        var em = ps.emission; em.rateOverTime = 25f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(32f, 14f, 0.1f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var pr = sp.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = ParticleMat("Brilho", Spr(SonhoArt + "Sonho_Brilho.png"));
        pr.sortingOrder = 40;

        SetupCommon(c, new Vector2(4f, 0.02f), new Vector2(-3f, 0f), L, -3.4f, 14.4f,
                    new Color(0.85f, 0.75f, 1f), 0.95f,
                    "Pressione E para acordar", "", "Menu", new Vector2(54.5f, 3.7f));
        Finish(c);
    }

    static void OneWayCloud(Ctx c, Transform parent, Sprite s, float x, float y, float scale)
    {
        var go = Sprite(c, "Nuvem_Degrau", s, x, y, -3, parent, scale);
        go.layer = GroundLayer;
        var b = go.AddComponent<BoxCollider2D>();
        b.size = new Vector2(3.6f, 0.35f);
        b.offset = new Vector2(0f, 0.3f);
        b.usedByEffector = true;
        var e = go.AddComponent<PlatformEffector2D>();
        e.useOneWay = true; e.surfaceArc = 160f;
    }

    // ------------------------------------------------------------------ build settings
    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        list.RemoveAll(s => s.path == BecoScene || s.path == SonhoScene);
        int i = list.FindIndex(s => s.path == Template);
        i = i < 0 ? list.Count : i + 1;
        list.Insert(i, new EditorBuildSettingsScene(BecoScene, true));
        list.Insert(i + 1, new EditorBuildSettingsScene(SonhoScene, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ------------------------------------------------------------------ screenshots for checking the layout
    static void TakeShots(string dir)
    {
        Directory.CreateDirectory(dir);
        var s = EditorSceneManager.OpenScene(BecoScene, OpenSceneMode.Single);
        SimulateParticles(s);
        Shot(dir, "_aquecimento.png", new Vector3(14f, 6f, -10f), 8f);
        Shot(dir, "beco_1_janela.png", new Vector3(14f, 6f, -10f), 8f);
        Shot(dir, "beco_2_caixa_muro.png", new Vector3(34f, 6f, -10f), 8f);
        Shot(dir, "beco_3_cachorro.png", new Vector3(62f, 6f, -10f), 8f);
        Shot(dir, "beco_4_meio.png", new Vector3(90f, 6f, -10f), 8f);
        Shot(dir, "beco_5_fresta.png", new Vector3(116f, 6f, -10f), 8f);
        Shot(dir, "beco_geral.png", new Vector3(65f, 6f, -10f), 36f, 2400, 1350);
        s = EditorSceneManager.OpenScene(SonhoScene, OpenSceneMode.Single);
        SimulateParticles(s);
        Shot(dir, "sonho_1.png", new Vector3(12f, 5.5f, -10f), 8f);
        Shot(dir, "sonho_2_deusa.png", new Vector3(50f, 5.5f, -10f), 8f);
    }

    static void SimulateParticles(Scene s)
    {
        foreach (var ps in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ParticleSystem>(true)))
            ps.Simulate(3f, true, true);
    }

    static void Shot(string dir, string file, Vector3 pos, float ortho, int w = 1280, int h = 720)
    {
        var go = new GameObject("_ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = ortho;
        cam.transform.position = pos;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        // move the rain with the shot camera
        var rain = GameObject.Find("Chuva");
        if (rain != null) { rain.transform.position = pos + new Vector3(2f, 10f, 20f); rain.GetComponent<ParticleSystem>().Simulate(3f, true, true); }
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }
}
