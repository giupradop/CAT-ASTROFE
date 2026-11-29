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
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class BecoBuilder
{
    const string Template = "Assets/Scenes/06_Lab_Perseguicao.unity";
    const string BecoScene = "Assets/Scenes/07_Beco.unity";
    const string SonhoScene = "Assets/Scenes/10_Sonho.unity";
    const string BecoArt = "Assets/Art/Cenarios/Beco/";
    const string SonhoArt = "Assets/Art/Cenarios/Sonho/";
    const string DeitarArt = "Assets/Art/Bigode/Deitar/";
    const string EscArt = "Assets/Art/Cenarios/Esconderijo/";
    const string Beco2Scene = "Assets/Scenes/08_Beco2.unity";
    const string EscScene = "Assets/Scenes/09_Esconderijo.unity";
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

    // Adds only the sidewalk under the lab window to the Beco scene that is open now (no rebuild).
    [MenuItem("BIGODE/Adicionar chao embaixo da janela (Beco)")]
    public static void AddLabFloorToOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "07_Beco")
        {
            EditorUtility.DisplayDialog("Chao da janela", "Abra a cena Beco primeiro.", "OK");
            return;
        }
        Imp(BecoArt + "Beco_ChaoLab.png", 1168f / BgHeight, SpriteAlignment.BottomLeft);
        var old = GameObject.Find("Calcada_Laboratorio");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var fundo = GameObject.Find("Fase/Fundo");
        AddLabFloor(fundo != null ? fundo.transform : null);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BecoBuilder] Chao embaixo da janela adicionado e cena salva.");
    }

    // sidewalk strip cut from Fundo_A, same pixel size and floor line, so it continues the alley ground
    static GameObject AddLabFloor(Transform parent)
    {
        var go = new GameObject("Calcada_Laboratorio");
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(-1.5f, 0.03f - 210f / (1168f / BgHeight), 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr(BecoArt + "Beco_ChaoLab.png");
        sr.sortingOrder = -7;
        sr.sharedMaterial = SpriteLitMaterial();
        return go;
    }

    public static void BatchAddLabFloor()
    {
        try
        {
            EditorSceneManager.OpenScene(BecoScene, OpenSceneMode.Single);
            AddLabFloorToOpenScene();
            string shots = Environment.GetEnvironmentVariable("SHOT_DIR");
            if (!string.IsNullOrEmpty(shots))
            {
                Directory.CreateDirectory(shots);
                Shot(shots, "_aquecimento.png", new Vector3(8f, 4f, -10f), 6f);
                Shot(shots, "chao_janela.png", new Vector3(8f, 4f, -10f), 6f);
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    // The Beco scene is hand-tuned by Giuliana now: it is only PATCHED (never rebuilt).
    // Beco2 and Esconderijo are rebuilt from scratch. Sonho is left as it is.
    public static void BatchBuildLar()
    {
        try
        {
            ImportLarArt();
            BuildLar();
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            string shots = Environment.GetEnvironmentVariable("SHOT_DIR");
            if (!string.IsNullOrEmpty(shots))
            {
                Directory.CreateDirectory(shots);
                EditorSceneManager.OpenScene(LarScene, OpenSceneMode.Single);
                Shot(shots, "_aquecimento.png", new Vector3(14f, 5f, -10f), 8f);
                Shot(shots, "lar_inicio.png", new Vector3(14f, 5f, -10f), 8f);
                Shot(shots, "lar_casa.png", new Vector3(46f, 5f, -10f), 8f);
                Shot(shots, "lar_geral.png", new Vector3(31f, 5f, -10f), 18f, 2400, 1350);
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    const string LarArt = "Assets/Art/Cenarios/Lar/";
    const string LarScene = "Assets/Scenes/13_Lar.unity";
    const float LarPpu = 40f;
    const float CasaPpu = 65f;      // day house (922x814 px) -> about 12.5 units tall

    static void ImportLarArt()
    {
        AssetDatabase.Refresh();
        Imp(LarArt + "Lar_FundoSemLua.png", 951f / 23f, SpriteAlignment.BottomLeft);
        Imp(LarArt + "Lar_Casa.png", CasaPpu, SpriteAlignment.BottomLeft);
        Imp(LarArt + "Lar_Calcada.png", LarPpu, SpriteAlignment.TopLeft);
        Imp(LarArt + "Lar_Rua.png", LarPpu, SpriteAlignment.TopLeft);
        Imp(LarArt + "Lar_Quintal_Chao.png", LarPpu, SpriteAlignment.TopLeft);
        Imp(LarArt + "Lar_Arvore.png", 969f / 12f, SpriteAlignment.BottomCenter);
        Imp(LarArt + "Lar_Poste.png", 517f / 5.5f, SpriteAlignment.BottomCenter);
        Imp(LarArt + "Lar_Cerca2.png", 420f / 2.4f, SpriteAlignment.BottomCenter);
        Imp(LarArt + "Lar_Caixa.png", 815f / 1.6f, SpriteAlignment.BottomCenter);
        Imp(LarArt + "Ceu_Dia.png", 10f, SpriteAlignment.BottomLeft);
        Imp(LarArt + "Lar_Sol.png", 16f, SpriteAlignment.Center);
        Imp(LarArt + "Ceu_Amanhecer.png", 10f, SpriteAlignment.BottomLeft);
    }

    // ================================================================== LAR: back home in the morning (final scene)
    static void BuildLar()
    {
        var c = OpenFromTemplate(LarScene);
        const float L = 62f;
        var bg = new GameObject("Fundo").transform; bg.SetParent(c.level, false);
        var props = new GameObject("Objetos").transform; props.SetParent(c.level, false);
        if (c.dog != null) UnityEngine.Object.DestroyImmediate(c.dog);

        // neighbourhood background (repainted as day), alternating mirrored copies
        var fundo = Spr(LarArt + "Lar_FundoSemLua.png");
        float fw = fundo.bounds.size.x;
        int n = 0;
        for (float x = -2.44f; x < L + 2f; x += fw - 0.04f, n++)
        {
            var go = Sprite(c, "Bairro_Fundo", fundo, n % 2 == 1 ? x + fw - 0.04f : x, -0.14f, -20, bg);   // height chosen by Giuliana
            go.GetComponent<SpriteRenderer>().flipX = n % 2 == 1;
        }

        Sprite(c, "Sol", Spr(LarArt + "Lar_Sol.png"), 34f, 12.5f, -19, bg);

        // ground: sidewalk on top, street below
        var calcada = Spr(LarArt + "Lar_Calcada.png");
        var rua = Spr(LarArt + "Lar_Rua.png");
        for (float x = -2f; x < L + 2f; x += calcada.bounds.size.x - 0.02f)
        {
            Sprite(c, "Calcada", calcada, x, 0.12f, -8, bg);
            Sprite(c, "Rua", rua, x, 0.12f - calcada.bounds.size.y + 0.05f, -9, bg);
        }

        // props along the way
        Sprite(c, "Arvore", Spr(LarArt + "Lar_Arvore.png"), 13f, -0.1f, -12, props);
        Sprite(c, "Poste", Spr(LarArt + "Lar_Poste.png"), 24f, 0f, -11, props);
        Sprite(c, "Poste", Spr(LarArt + "Lar_Poste.png"), 38f, 0f, -11, props);
        var cerca = Spr(LarArt + "Lar_Cerca2.png");
        Sprite(c, "Cerca", cerca, 31f, 0f, -10, props);

        // the house: bottom-left at (houseX, 0)
        float houseX = 42f;
        var casa = Spr(LarArt + "Lar_Casa.png");
        Sprite(c, "Casa_do_Bigode", casa, houseX, -0.05f, -10, props);
        Vector2 H(float px, float pyFromTop) => new Vector2(houseX + px / CasaPpu, -0.05f + (814f - pyFromTop) / CasaPpu);
        // porch roof (flat top) and window sill: one-way platforms
        var roofL = H(400f, 440f); var roofR = H(550f, 440f);
        OneWay(c, props, "Telhadinho", roofL.x, roofR.x, roofL.y);
        var sillL = H(388f, 396f); var sillR = H(560f, 396f);
        OneWay(c, props, "Janela_Parapeito", sillL.x, sillR.x, sillL.y);
        // crate next to the door to reach the porch roof
        var crate = Sprite(c, "Caixa", Spr(LarArt + "Lar_Caixa.png"), roofL.x - 1.3f, 0f, 3, props);
        ColliderOnSprite(crate, 0.95f, 0.95f);

        // ending at the window
        var win = H(475f, 330f);
        c.end.transform.position = new Vector3(win.x, win.y + 0.5f, 0f);

        Narration(c, "Narrador_Rua", "Espera... esse cheiro de grama molhada... Essa rua... eu lembro dela!", 1f, 0f, 9f, 6f);
        Narration(c, "Narrador_Familiar", "As casas, os postes... tudo parece familiar. Estamos perto, Bigode!", 19f, 0f, 27f, 6f);
        Narration(c, "Narrador_Casa", "Olha, Bigode! A porta vermelha, os vasos de flores... a sua casa!", 35f, 0f, 42f, 6f);
        Narration(c, "Narrador_Janela", "A porta está trancada... mas a janela do quarto ficou aberta! Sobe pela caixa e pelo telhadinho!", 42f, 0f, roofL.x - 0.2f, 6f);

        Lamp(c, win.x, win.y + 1f, new Color(1f, 0.85f, 0.6f), 4f, 0.6f);   // warm light from the bedroom

        SetupCommon(c, new Vector2(4f, 0.02f), new Vector2(-4f, 0f), L, -3.6f, 16f,
                    new Color(1f, 0.97f, 0.92f), 1f,
                    "Pressione E para miar", "Miau! A dona reconheceu o Bigode. Depois de tudo, ele finalmente voltou para casa.",
                    "00_Menu", new Vector2(win.x, win.y + 0.5f));
        var le = new SerializedObject(c.end.GetComponentInChildren<LevelEndTrigger>());
        le.FindProperty("delayBeforeNextScene").floatValue = 6f;
        SetBigodeJump(c, BoostedJump);
        le.ApplyModifiedPropertiesWithoutUndo();
        Finish(c);
    }

    // ================================================================== DESPERTAR + PARQUE
    const string DespArt = "Assets/Art/Cenarios/Despertar/";
    const string ParqueArt = "Assets/Art/Cenarios/Parque/";
    const string AguiaArt = "Assets/Art/Aguia/";
    const string DespScene = "Assets/Scenes/11_Despertar.unity";
    const string ParqueScene = "Assets/Scenes/12_Parque.unity";
    const float BoostedJump = 10f;

    public static void BatchBuildDespertarParque()
    {
        try
        {
            ImportArt();
            ImportLarArt();
            ImportDespParqueArt();
            BuildDespertar();
            BuildParque();
            BuildLar();
            PatchSonhoNext("11_Despertar");
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            string shots = Environment.GetEnvironmentVariable("SHOT_DIR");
            if (!string.IsNullOrEmpty(shots))
            {
                Directory.CreateDirectory(shots);
                var s = EditorSceneManager.OpenScene(DespScene, OpenSceneMode.Single);
                Shot(shots, "_aquecimento.png", new Vector3(14f, 5f, -10f), 8f);
                Shot(shots, "desp_inicio.png", new Vector3(14f, 5f, -10f), 8f);
                Shot(shots, "desp_lixeira_grade.png", new Vector3(40f, 5f, -10f), 8f);
                s = EditorSceneManager.OpenScene(ParqueScene, OpenSceneMode.Single);
                Shot(shots, "parque_inicio.png", new Vector3(14f, 5f, -10f), 8f);
                Shot(shots, "parque_lago.png", new Vector3(48f, 6f, -10f), 8f);
                Shot(shots, "parque_lago2.png", new Vector3(74f, 6f, -10f), 8f);
                Shot(shots, "parque_arvore.png", new Vector3(100f, 6f, -10f), 8f);
                Shot(shots, "parque_geral.png", new Vector3(66f, 7f, -10f), 36f, 2400, 1350);
                EditorSceneManager.OpenScene(LarScene, OpenSceneMode.Single);
                Shot(shots, "lar_casa.png", new Vector3(48f, 7f, -10f), 8f);
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void ImportDespParqueArt()
    {
        AssetDatabase.Refresh();
        Imp(DespArt + "Despertar_Fundo_A.png", 1168f / BgHeight, SpriteAlignment.BottomLeft);
        Imp(DespArt + "Despertar_Fundo_B.png", 1168f / BgHeight, SpriteAlignment.BottomLeft);
        Imp(DespArt + "Despertar_Lixeira.png", 911f / 3.4f, SpriteAlignment.BottomCenter);
        Imp(DespArt + "Despertar_Grade.png", 389f / 4.4f, SpriteAlignment.BottomCenter);
        Imp(ParqueArt + "Parque_Vitoria.png", 914f / 3.2f, SpriteAlignment.TopCenter);
        Imp(ParqueArt + "Parque_Vitoria_Afundando.png", 912f / 3.2f, SpriteAlignment.TopCenter);
        Imp(ParqueArt + "Parque_Agua.png", 64f, SpriteAlignment.TopLeft);
        Imp(ParqueArt + "Parque_Grama.png", 64f, SpriteAlignment.TopLeft);
        Imp(ParqueArt + "Parque_Arvore.png", 936f / 7.5f, SpriteAlignment.BottomCenter);
        Imp(ParqueArt + "Parque_Arbustos.png", 903f / 5f, SpriteAlignment.BottomCenter);
        Imp(ParqueArt + "Parque_Ponte.png", 911f / 8f, SpriteAlignment.BottomCenter);
        Imp(ParqueArt + "Parque_Banco.png", 883f / 2.6f, SpriteAlignment.BottomCenter);
        for (int i = 0; i < 9; i++) Imp(AguiaArt + "Aguia_Voo_" + i + ".png", 20f, SpriteAlignment.Center);
        Imp(AguiaArt + "Aguia_Mergulho.png", 20f * 64f / 88f, SpriteAlignment.Center);   // smaller source canvas
        Imp(AguiaArt + "Aguia_Mergulho_Reto.png", 20f * 64f / 88f, SpriteAlignment.Center);
        Imp(ParqueArt + "Parque_Terra.png", 32f, SpriteAlignment.TopLeft);
        Imp(ParqueArt + "Parque_Fundo_Dia.png", 1168f / 20f, SpriteAlignment.BottomLeft);
        Imp(ParqueArt + "Parque_Margem.png", 40f, SpriteAlignment.TopLeft);
        Imp(ParqueArt + "Parque_ArvoreAlta.png", 574f / 12f, SpriteAlignment.BottomCenter);
        Imp(ParqueArt + "Parque_Tronco.png", 32f, SpriteAlignment.Center);
        Imp(LarArt + "Lar_Poste.png", 517f / 5.5f, SpriteAlignment.BottomCenter);
        Imp(LarArt + "Ceu_Dia_SemSol.png", 10f, SpriteAlignment.BottomLeft);
    }

    static void PatchSonhoNext(string next)
    {
        var s = EditorSceneManager.OpenScene(SonhoScene, OpenSceneMode.Single);
        foreach (var le in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LevelEndTrigger>(true)))
        {
            var so = new SerializedObject(le);
            so.FindProperty("nextSceneName").stringValue = next;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
    }

    static ParticleSystem GoldBurst(Ctx c, Transform parent)
    {
        var go = new GameObject("Brilhos_Dourados");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.gravityModifier = -0.15f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.95f, 0.7f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.6f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = ParticleMat("Brilho", Spr(SonhoArt + "Sonho_Brilho.png"));
        pr.sortingOrder = 40;
        return ps;
    }

    static void SetBigodeJump(Ctx c, float jump)
    {
        var so = new SerializedObject(c.bigode.GetComponent<PlayerController2D>());
        so.FindProperty("jumpForce").floatValue = jump;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- DESPERTAR: morning, the trash can, the gift, the park fence
    static void BuildDespertar()
    {
        var c = OpenFromTemplate(DespScene);
        var bg = new GameObject("Fundo").transform; bg.SetParent(c.level, false);
        var props = new GameObject("Objetos").transform; props.SetParent(c.level, false);
        if (c.dog != null) UnityEngine.Object.DestroyImmediate(c.dog);

        float ppu = 1168f / BgHeight, w = 2032f / ppu;
        Sprite(c, "Amanhecer_A", Spr(DespArt + "Despertar_Fundo_A.png"), 0f, -0.19f * BgHeight, -20, bg);
        var mirror = Sprite(c, "Amanhecer_A_espelho", Spr(DespArt + "Despertar_Fundo_A.png"), 2f * w, -0.19f * BgHeight, -20, bg);
        mirror.GetComponent<SpriteRenderer>().flipX = true;
        float L = 2f * w;

        // the trash can with food (the goddess' gift)
        float canX = 24f;
        Sprite(c, "Lixeira", Spr(DespArt + "Despertar_Lixeira.png"), canX, -0.05f, 3, props);
        var food = new GameObject("Comer_Lixeira");
        food.transform.SetParent(c.level, false);
        food.transform.position = new Vector3(canX, 1.2f, 0f);
        food.AddComponent<BoxCollider2D>().size = new Vector2(3.6f, 2.6f);
        var fp = food.AddComponent<FoodPowerUp2D>();
        var burst = GoldBurst(c, food.transform);
        Narration(c, "Narrador_Comeu", "Esse gosto... me lembra de casa! E esse brilho... igual no sonho! Sinto que posso pular mais alto do que nunca!", canX - 3f, 0f, canX + 3f, 6f);
        var after = c.narr.transform.Find("Narrador_Comeu").gameObject;
        after.SetActive(false);
        var fso = new SerializedObject(fp);
        fso.FindProperty("boostedJumpForce").floatValue = BoostedJump;
        fso.FindProperty("sparkles").objectReferenceValue = burst;
        fso.FindProperty("activateAfterEating").objectReferenceValue = after;
        fso.ApplyModifiedPropertiesWithoutUndo();

        // the tall park fence: impossible with the normal jump (~3.3), easy with the gift (~5.1)
        float fenceX = 50f;
        var fence = Sprite(c, "Grade_Parque", Spr(DespArt + "Despertar_Grade.png"), fenceX, -0.05f, 4, props);
        // the park behind the fence, so it reads as the park entrance
        foreach (float tx in new[] { fenceX - 3.5f, fenceX + 1f, fenceX + 5.5f, fenceX + 10f })
            Sprite(c, "Parque_Arvore_Atras", Spr(ParqueArt + "Parque_ArvoreAlta.png"), tx, -0.05f, 2, props, 0.9f);
        Sprite(c, "Parque_Arbustos_Atras", Spr(ParqueArt + "Parque_Arbustos.png"), fenceX + 8f, -0.05f, 3, props, 0.8f);
        float fw = fence.GetComponent<SpriteRenderer>().sprite.bounds.size.x;
        Sprite(c, "Grade_Parque (1)", Spr(DespArt + "Despertar_Grade.png"), 59.55f, -0.04f, 4, props);   // second section, added by Giuliana
        Solid(c, "Grade_Colisor", fenceX - fw / 2f + 0.3f, 0f, fenceX + fw / 2f - 0.3f, 4.2f, GroundLayer, props);
        var exit = new GameObject("Saida_Para_Parque");
        exit.transform.SetParent(c.level, false);
        exit.transform.position = new Vector3(fenceX + fw / 2f - 1.5f, 6f, 0f);
        exit.AddComponent<BoxCollider2D>().size = new Vector2(2f, 4f);
        var ex = new SerializedObject(exit.AddComponent<SceneExitTrigger2D>());
        ex.FindProperty("nextSceneName").stringValue = "12_Parque";
        ex.ApplyModifiedPropertiesWithoutUndo();

        Narration(c, "Narrador_Manha", "Amanheceu... a chuva parou e o cachorro foi embora. Ufa!", 0f, 0f, 8f, 6f);
        Narration(c, "Narrador_Cheiro", "Hm... que cheiro bom! Vem daquela lixeira!", 13f, 0f, 20f, 6f);
        Narration(c, "Narrador_Grade", "A grade do parque! Alta demais... ou talvez não?", fenceX - fw / 2f - 7f, 0f, fenceX - fw / 2f - 0.5f, 6f);

        SetupCommon(c, new Vector2(4f, 0.02f), Vector2.zero, L, -2.45f, 14.6f,
                    new Color(1f, 0.9f, 0.86f), 1f, "", "", "", new Vector2(L + 5f, 0f));
        UnityEngine.Object.DestroyImmediate(c.end);
        // no walk-in: he wakes up where he is
        var st = new SerializedObject(c.starter.GetComponent<SceneStarter>());
        st.FindProperty("playEntrance").boolValue = false;
        st.ApplyModifiedPropertiesWithoutUndo();
        var wake = new GameObject("Acordar");
        wake.transform.SetParent(c.level, false);
        var wso = new SerializedObject(wake.AddComponent<WakeUpIntro2D>());
        wso.FindProperty("player").objectReferenceValue = c.bigode.GetComponent<PlayerController2D>();
        wso.FindProperty("sleepFrame").objectReferenceValue = Spr(DeitarArt + "Bigode_Dormindo_0.png");
        var up = wso.FindProperty("standUpFrames"); up.arraySize = 8;
        for (int i = 0; i < 8; i++) up.GetArrayElementAtIndex(i).objectReferenceValue = Spr(DeitarArt + "Bigode_Deitar_" + (7 - i) + ".png");
        wso.ApplyModifiedPropertiesWithoutUndo();
        Finish(c);
    }

    // ---------------------------------------------------------------- PARQUE: the eagle, the lake, the lily pads
    static void BuildParque()
    {
        var c = OpenFromTemplate(ParqueScene);
        const float L = 132f;
        var bg = new GameObject("Fundo").transform; bg.SetParent(c.level, false);
        var props = new GameObject("Objetos").transform; props.SetParent(c.level, false);
        if (c.dog != null) UnityEngine.Object.DestroyImmediate(c.dog);

        // park background, alternating mirrored copies so it does not repeat exactly
        var fundo = Spr(ParqueArt + "Parque_Fundo_Dia.png");
        float fw = fundo.bounds.size.x;
        int n = 0;
        for (float x = -3f; x < L + 3f; x += fw, n++)
        {
            var go = Sprite(c, "Parque_Fundo", fundo, n % 2 == 1 ? x + fw : x, -2.2f, -20, bg);
            go.GetComponent<SpriteRenderer>().flipX = n % 2 == 1;
        }

        // the lake: one long stretch in three parts
        float lakeL = 30f, lakeR = 88f;
        var margem = Spr(ParqueArt + "Parque_Margem.png");
        var agua = Spr(ParqueArt + "Parque_Agua.png");
        for (float x = lakeL - 1f; x < lakeR + 1f; x += agua.bounds.size.x - 0.05f) Sprite(c, "Agua", agua, x, 0.15f, -6, props);
        var water = Solid(c, "Agua_Morte", lakeL, -4f, lakeR, -0.9f, 0, props);
        water.isTrigger = true;
        water.gameObject.AddComponent<KillZone2D>();

        var vit = Spr(ParqueArt + "Parque_Vitoria.png");
        var vitAf = Spr(ParqueArt + "Parque_Vitoria_Afundando.png");
        // (x, sinks, drift range): part 1 still, part 2 sinking, part 3 drifting
        var pads = new[] {
            (33.5f, false, 0f), (38.5f, false, 0f), (43.5f, false, 0f),
            (49f, true, 0f), (54f, true, 0f), (59f, true, 0f),
            (65.5f, false, 1.6f), (71.5f, true, 1.2f), (77.5f, false, 1.8f), (83.5f, true, 0f) };
        int k = 0;
        foreach (var (x, sinks, drift) in pads)
        {
            var go = Sprite(c, "Vitoria_" + (k++), vit, x, 0.05f, -4, props);
            go.layer = GroundLayer;
            var b = go.AddComponent<BoxCollider2D>();
            b.size = new Vector2(2.9f, 0.3f); b.offset = new Vector2(0f, -0.15f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            var sp = new SerializedObject(go.AddComponent<SinkingPlatform2D>());
            sp.FindProperty("sinks").boolValue = sinks;
            sp.FindProperty("sinkAfter").floatValue = 0.9f;
            sp.FindProperty("moveRange").floatValue = drift;
            sp.FindProperty("moveSpeed").floatValue = 1.1f;
            sp.FindProperty("floatingSprite").objectReferenceValue = vit;
            sp.FindProperty("sinkingSprite").objectReferenceValue = vitAf;
            sp.ApplyModifiedPropertiesWithoutUndo();
        }

        // tall trees: the canopy blocks the dive, the low branch is a platform. Few and spaced on purpose.
        var arvore = Spr(ParqueArt + "Parque_ArvoreAlta.png");
        foreach (float x in new[] { 12f, 23f, 96f, 110f, 122f })
        {
            Sprite(c, "Arvore_Abrigo", arvore, x, -0.05f, -2, props);
            OneWay(c, props, "Copa", x - 3f, x + 3.5f, 9.2f);
            OneWay(c, props, "Galho", x - 3.3f, x - 1.2f, 4.6f);
        }
        var arbustos = Spr(ParqueArt + "Parque_Arbustos.png");
        foreach (float x in new[] { 5f, 18f, 103f, 116f }) Sprite(c, "Arbustos", arbustos, x, -0.05f, -3, props, 0.8f);
        var banco = Spr(ParqueArt + "Parque_Banco.png");
        foreach (float bx in new[] { 6f, 17f, 28f, 92f, 101f, 116f })
        {
            Sprite(c, "Banco", banco, bx, -0.05f, -3, props);
            OneWay(c, props, "Banco_Assento", bx - 1.1f, bx + 1.1f, 1.2f);
        }
        var poste = Spr(LarArt + "Lar_Poste.png");
        foreach (float px in new[] { 19.5f, 103.5f, 118.5f })
        {
            Sprite(c, "Poste", poste, px, -0.05f, -3, props);
            OneWay(c, props, "Poste_Topo", px - 0.6f, px + 0.6f, 5.4f);
        }
        // floating logs between the lily pads (more ways across)
        var tronco = Spr(ParqueArt + "Parque_Tronco.png");
        foreach (var (lx, range) in new[] { (46.2f, 0.8f), (51.5f, 1f), (56.5f, 1f), (68.5f, 1.4f), (74.5f, 1.2f), (80.5f, 1f) })
        {
            var go = Sprite(c, "Tronco", tronco, lx, 0.0f, -4, props);
            go.layer = GroundLayer;
            var b = go.AddComponent<BoxCollider2D>();
            b.size = new Vector2(2.8f, 0.3f); b.offset = new Vector2(0f, 0.18f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            var sp = new SerializedObject(go.AddComponent<SinkingPlatform2D>());
            sp.FindProperty("sinks").boolValue = false;
            sp.FindProperty("moveRange").floatValue = range;
            sp.FindProperty("moveSpeed").floatValue = 0.8f;
            sp.ApplyModifiedPropertiesWithoutUndo();
        }

        // the eagle: bigger, faster, aims ahead
        var eagle = new GameObject("Aguia");
        eagle.transform.SetParent(c.level, false);
        eagle.transform.position = new Vector3(10f, 12f, 0f);
        var esr = eagle.AddComponent<SpriteRenderer>();
        esr.sprite = Spr(AguiaArt + "Aguia_Voo_0.png"); esr.sortingOrder = 30; esr.sharedMaterial = SpriteLitMaterial();
        var eso = new SerializedObject(eagle.AddComponent<EagleDiver2D>());
        var ff = eso.FindProperty("flyFrames"); ff.arraySize = 9;
        for (int i = 0; i < 9; i++) ff.GetArrayElementAtIndex(i).objectReferenceValue = Spr(AguiaArt + "Aguia_Voo_" + i + ".png");
        eso.FindProperty("diveSprite").objectReferenceValue = Spr(AguiaArt + "Aguia_Mergulho.png");
        eso.FindProperty("player").objectReferenceValue = c.bigode.transform;
        eso.FindProperty("timeBetweenDives").vector2Value = new Vector2(2.2f, 3.6f);
        eso.FindProperty("telegraphTime").floatValue = 0.45f;
        eso.FindProperty("diveSpeed").floatValue = 20f;
        eso.FindProperty("leadTime").floatValue = 0.3f;
        eso.FindProperty("catchRadius").floatValue = 0.9f;
        eso.FindProperty("patrolHeight").floatValue = 6f;
        eso.ApplyModifiedPropertiesWithoutUndo();

        var exit = new GameObject("Saida_Para_Lar");
        exit.transform.SetParent(c.level, false);
        exit.transform.position = new Vector3(L - 1.5f, 2f, 0f);
        exit.AddComponent<BoxCollider2D>().size = new Vector2(1.5f, 6f);
        var ex = new SerializedObject(exit.AddComponent<SceneExitTrigger2D>());
        ex.FindProperty("nextSceneName").stringValue = "13_Lar";
        ex.ApplyModifiedPropertiesWithoutUndo();

        Narration(c, "Narrador_Parque", "Um parque! Que lindo... Espera, tem alguma coisa voando lá no alto!", 0f, 0f, 8f, 6f);
        Narration(c, "Narrador_Aguia", "Uma águia! Quando ela parar no ar, sai do lugar! E embaixo das árvores ela não pega a gente!", 9f, 0f, 17f, 6f);
        Narration(c, "Narrador_Lago", "O lago! Pula nas folhas gigantes e não fica parado: algumas afundam!", 26f, 0f, 31f, 6f);
        Narration(c, "Narrador_Mexe", "Essas folhas estão se mexendo! Calma, espera a hora certa...", 61f, 0f, 65f, 6f);
        Narration(c, "Narrador_Saida", "A saída do parque! Daqui eu sei o caminho de casa!", 124f, 0f, 130f, 6f);

        SetupCommon(c, new Vector2(3f, 0.02f), new Vector2(-3f, 0f), L, -2.2f, 15.8f,
                    new Color(1f, 0.98f, 0.94f), 1f, "", "", "", new Vector2(L + 5f, 0f));
        UnityEngine.Object.DestroyImmediate(c.end);
        var chao = c.level.Find("Chao");
        if (chao != null) UnityEngine.Object.DestroyImmediate(chao.gameObject);
        Solid(c, "Chao_Esquerda", -2f, -2f, lakeL, 0f);
        Solid(c, "Chao_Direita", lakeR, -2f, L + 2f, 0f);
        SetBigodeJump(c, BoostedJump);   // keeps the goddess' gift
        Finish(c);
    }

    static void OneWay(Ctx c, Transform parent, string name, float xMin, float xMax, float top)
    {
        var go = new GameObject(name) { layer = GroundLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((xMin + xMax) / 2f, top - 0.12f, 0f);
        var b = go.AddComponent<BoxCollider2D>();
        b.size = new Vector2(xMax - xMin, 0.24f);
        b.usedByEffector = true;
        var e = go.AddComponent<PlatformEffector2D>();
        e.useOneWay = true; e.surfaceArc = 160f;
    }

    public static void BatchShotLar()
    {
        try
        {
            string shots = Environment.GetEnvironmentVariable("SHOT_DIR");
            Directory.CreateDirectory(shots);
            EditorSceneManager.OpenScene(LarScene, OpenSceneMode.Single);
            Shot(shots, "_aquecimento.png", new Vector3(48f, 7f, -10f), 8f);
            Shot(shots, "lar_casa.png", new Vector3(48f, 7f, -10f), 8f);
            Shot(shots, "lar_rua.png", new Vector3(16f, 7f, -10f), 8f);
            EditorSceneManager.OpenScene(DespScene, OpenSceneMode.Single);
            Shot(shots, "desp_fim.png", new Vector3(54f, 6f, -10f), 8f);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void BuildAll()
    {
        ImportArt();
        PatchBeco1();
        BuildBeco2();
        BuildEsconderijo();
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
        Imp(BecoArt + "Beco_ChaoLab.png", 1168f / BgHeight, SpriteAlignment.BottomLeft);
        Imp(BecoArt + "Beco_Muro.png", 32f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Beco_CaixaEmpurrar.png", 32f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Beco_CercaFresta.png", 32f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Beco_Cacamba.png", 1024f / 4.5f, SpriteAlignment.BottomCenter, false);
        Imp(BecoArt + "Beco_SacoLixo.png", 1024f / 1.5f, SpriteAlignment.BottomCenter, false);
        Imp(BecoArt + "Beco_Hidrante.png", 64f, SpriteAlignment.BottomCenter);
        Imp(BecoArt + "Chuva_Gota.png", 32f, SpriteAlignment.Center);
        for (int i = 0; i < 8; i++) Imp(DeitarArt + "Bigode_Deitar_" + i + ".png", 30f, SpriteAlignment.BottomCenter);
        Imp(DeitarArt + "Bigode_Dormindo_0.png", 30f, SpriteAlignment.BottomCenter);
        Imp(DeitarArt + "Bigode_Dormindo_1.png", 30f, SpriteAlignment.BottomCenter);
        Imp(DeitarArt + "Sono_Z.png", 24f, SpriteAlignment.Center);
        Imp(BecoArt + "Beco_Andaime.png", 24f, SpriteAlignment.TopCenter);
        Imp(EscArt + "Esconderijo_Fundo.png", 16f, SpriteAlignment.BottomLeft);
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

    static VolumeProfile DayProfile()
    {
        const string path = "Assets/Settings/Dia.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (prof == null)
        {
            AssetDatabase.CopyAsset("Assets/Settings/SampleSceneProfile.asset", path);
            prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        }
        if (prof.TryGet<Bloom>(out var bloom))
        {
            bloom.threshold.Override(1.05f);   // only real highlights glow (sun, lamps)
            bloom.intensity.Override(0.35f);
            bloom.tint.Override(Color.white);  // no pink cast in daylight
        }
        EditorUtility.SetDirty(prof);
        return prof;
    }

    static void UseDayLook(Ctx c)
    {
        var vol = c.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Volume>(true)).FirstOrDefault();
        if (vol != null) vol.sharedProfile = DayProfile();
    }

    static void Finish(Ctx c)
    {
        if (c.scene.path == LarScene || c.scene.path == DespScene || c.scene.path == ParqueScene) UseDayLook(c);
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
        // dark panel: the default one is almost transparent and the text vanished over light clouds
        so.FindProperty("backgroundColor").colorValue = new Color(0.06f, 0.04f, 0.12f, 0.82f);
        // NOTE: the narrator font (JazzCreate Bubble) has no é ê ç õ à â - avoid them in the texts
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
        AddLabFloor(bg);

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
        foreach (var p in new[] { new Vector2(107f, 0f), new Vector2(108.5f, 0f) })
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
        c.dog.transform.position = new Vector3(64f, 0.05f, 0f);
        foreach (var sr in c.dog.GetComponentsInChildren<SpriteRenderer>(true)) sr.color = new Color(0.78f, 0.6f, 0.45f);
        var ai = new SerializedObject(c.dog.GetComponent<EnemyChaseAI2D>());
        ai.FindProperty("patrolPoints").arraySize = 0;
        ai.FindProperty("player").objectReferenceValue = c.bigode.transform;
        ai.FindProperty("detectionRadius").floatValue = 6f;
        ai.FindProperty("loseRadius").floatValue = 60f;
        ai.FindProperty("chaseSpeed").floatValue = 5.4f;   // Bigode walks at 6 and runs at ~9.6
        ai.FindProperty("maxSlowdown").floatValue = 0.1f;
        ai.FindProperty("jumpForce").floatValue = 6.8f;    // ~2.4 high: clears the dumpsters (1.95) without flying
        ai.FindProperty("maxMidairJumps").intValue = 0;   // no double jumps in the air
        ai.FindProperty("catchDistance").floatValue = 0.5f;
        ai.FindProperty("zoomInAmount").floatValue = 0f; // no fear zoom in the Beco (it got in the way)
        ai.ApplyModifiedPropertiesWithoutUndo();

        // ---------- narration
        Narration(c, "Narrador_Janela", "Ar fresco... e chuva! Nunca pensei que ia gostar de me molhar. Mas onde eu vim parar? Nada aqui tem cheiro de casa.", 6f, 3f, 14f, 10f);
        Narration(c, "Narrador_Muro", "Um muro alto demais pra pular... Mas aquela caixa lá atrás parece leve. E se eu empurrá-la para perto do muro?", 33f, 0f, wallX - 1.3f, 6f);
        Narration(c, "Narrador_Cachorro", "Shhh... tem um cachorro dormindo lá embaixo. E ele não parece nada amigável.", wallX - 1.2f, 4f, wallX + 3f, 10f);
        Narration(c, "Narrador_Corre", "Ele acordou! Corre, Bigode! Segura o Shift, mas cuidado com o fôlego!", 63f, 0f, 69f, 8f);
        Narration(c, "Narrador_Fresta", "Ali! Uma fresta na cerca... pequena demais pra ele!", 112f, 0f, 118f, 8f);
        Narration(c, "Narrador_Ufa", "Ufa... ele não cabe aqui. Mas continua ali fora, esperando. Melhor descansar um pouco...", fenceX + 1.6f, 0f, L, 8f);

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
                    "Pressione E para descansar", "", "10_Sonho", new Vector2(L - 2.5f, 1f));

        // ---------- after the fence gap: Bigode lies down and sleeps, then the dream starts
        UnityEngine.Object.DestroyImmediate(c.end); // replaced by the sleep cutscene
        var sleep = new GameObject("Dormir_Esconderijo");
        sleep.transform.SetParent(c.level, false);
        sleep.transform.position = new Vector3((fenceX + 1.4f + L) / 2f, 2f, 0f);
        var sleepBox = sleep.AddComponent<BoxCollider2D>();
        sleepBox.isTrigger = true;
        sleepBox.size = new Vector2(L - (fenceX + 1.4f), 4f);
        var cut = sleep.AddComponent<SleepCutscene2D>();
        var cso = new SerializedObject(cut);
        var lie = cso.FindProperty("lieDownFrames");
        lie.arraySize = 8;
        for (int i = 0; i < 8; i++) lie.GetArrayElementAtIndex(i).objectReferenceValue = Spr(DeitarArt + "Bigode_Deitar_" + i + ".png");
        var sl = cso.FindProperty("sleepFrames");
        sl.arraySize = 2;
        sl.GetArrayElementAtIndex(0).objectReferenceValue = Spr(DeitarArt + "Bigode_Dormindo_0.png");
        sl.GetArrayElementAtIndex(1).objectReferenceValue = Spr(DeitarArt + "Bigode_Dormindo_1.png");
        cso.FindProperty("zSprite").objectReferenceValue = Spr(DeitarArt + "Sono_Z.png");
        cso.FindProperty("nextSceneName").stringValue = "10_Sonho";
        cso.ApplyModifiedPropertiesWithoutUndo();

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
        Narration(c, "Narrador_Chamado", "Que estranho. Parece que tem alguma coisa me chamando lá em cima...", 15f, 0f, 24f, 6f);
        Narration(c, "Deusa_1", "Pequeno Bigode... Eu vi quando escapou das gaiolas e correu na chuva.", 41f, 3.6f, 47f, 9f, "Fina");
        Narration(c, "Deusa_2", "Eu sou a Deusa Gata, guardiã das sete vidas de todos os gatos. Lá fora, as ruas guardam seus próprios predadores.", 47f, 3.6f, 51f, 9f, "Fina");
        Narration(c, "Deusa_3", "Quando a fome e o medo apertarem, siga o cheiro de casa. Ele vai te dar a coragem e o fôlego para saltar mais alto do que nunca. Agora... acorde.", 51f, 3.6f, 55f, 9f, "Fina");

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
                    "Pressione E para acordar", "", "11_Despertar", new Vector2(54.5f, 3.7f));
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
        string[] mine = { BecoScene, Beco2Scene, EscScene, SonhoScene, DespScene, ParqueScene, LarScene };
        list.RemoveAll(s => mine.Contains(s.path));
        int i = list.FindIndex(s => s.path == Template);
        i = i < 0 ? list.Count : i + 1;
        foreach (var path in mine)
            if (File.Exists(path)) list.Insert(i++, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ------------------------------------------------------------------ screenshots for checking the layout
    static void TakeShots(string dir)
    {
        Directory.CreateDirectory(dir);
        var s = EditorSceneManager.OpenScene(BecoScene, OpenSceneMode.Single);
        SimulateParticles(s);
        Shot(dir, "_aquecimento.png", new Vector3(114f, 5f, -10f), 8f);
        Shot(dir, "beco1_final.png", new Vector3(116f, 5f, -10f), 8f);
        s = EditorSceneManager.OpenScene(Beco2Scene, OpenSceneMode.Single);
        SimulateParticles(s);
        Shot(dir, "beco2_inicio.png", new Vector3(14f, 6f, -10f), 8f);
        Shot(dir, "beco2_meio.png", new Vector3(50f, 6f, -10f), 8f);
        Shot(dir, "beco2_fim.png", new Vector3(90f, 6f, -10f), 8f);
        Shot(dir, "beco2_geral.png", new Vector3(52f, 6f, -10f), 30f, 2400, 1350);
        s = EditorSceneManager.OpenScene(EscScene, OpenSceneMode.Single);
        Shot(dir, "esconderijo.png", new Vector3(15f, 6.5f, -10f), 8.5f);
    }

    // ================================================================== BECO 1 (patch only)
    // Ends the hand-tuned Beco with a tall wall that only Bigode can climb (box -> scaffold -> wall)
    // and an automatic exit to Beco2. Safe to run again: it removes what it added before.
    static readonly string[] PatchNames = { "Degrau_Caixa", "Andaime_Saida", "Muro_Grande", "Muro_Grande_Colisor", "Saida_Para_Beco2", "Narrador_Andaime" };

    static void PatchBeco1()
    {
        var scene = EditorSceneManager.OpenScene(BecoScene, OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
        GameObject Find(string n) => all.FirstOrDefault(g => g != null && g.name == n);

        // remove the old ending (fence gap + sleep) and anything this patch added before
        foreach (var n in PatchNames.Concat(new[] { "Cerca_Fresta", "Bloqueio_Cachorro (so o cao bate)", "Dormir_Esconderijo", "Narrador_Fresta", "Narrador_Ufa" }))
            foreach (var g in all.Where(g => g != null && g.name == n).ToList())
                UnityEngine.Object.DestroyImmediate(g);

        var chao = Find("Chao").GetComponent<BoxCollider2D>();
        float F = chao.bounds.max.y;               // her floor height
        var objetos = Find("Objetos").transform;

        // the dog: easier to get past (starts farther from the wall, slower)
        var dog = Find("CaoVadio");
        if (dog.transform.position.x < 58f) dog.transform.position = new Vector3(58f, dog.transform.position.y, 0f);
        var ai = new SerializedObject(dog.GetComponent<EnemyChaseAI2D>());
        ai.FindProperty("chaseSpeed").floatValue = 5.0f;
        ai.FindProperty("jumpForce").floatValue = 6.8f;
        ai.FindProperty("maxMidairJumps").intValue = 0;
        ai.FindProperty("zoomInAmount").floatValue = 0f;
        ai.ApplyModifiedPropertiesWithoutUndo();

        // box -> scaffold -> tall wall
        var step = PlainSprite("Degrau_Caixa", Spr(BecoArt + "Beco_CaixaEmpurrar.png"), 120.5f, F, 3, objetos);
        ColliderOnSprite(step, 0.98f, 1f);
        Scaffold("Andaime_Saida", 123.5f, F + 4.2f, objetos);
        var wall = PlainSprite("Muro_Grande", Spr(BecoArt + "Beco_Muro.png"), 127.2f, F, -4, objetos);
        wall.transform.localScale = new Vector3(1f, 1.45f, 1f);
        var wc = new GameObject("Muro_Grande_Colisor") { layer = GroundLayer };
        wc.transform.SetParent(objetos, false);
        wc.transform.position = new Vector3(127.2f, F + 3f, 0f);
        wc.AddComponent<BoxCollider2D>().size = new Vector2(2.4f, 6f);

        // exit on top of the wall
        var exit = new GameObject("Saida_Para_Beco2");
        exit.transform.SetParent(objetos, false);
        exit.transform.position = new Vector3(128f, F + 7.5f, 0f);
        exit.AddComponent<BoxCollider2D>().size = new Vector2(2f, 3f);
        var ex = new SerializedObject(exit.AddComponent<SceneExitTrigger2D>());
        ex.FindProperty("nextSceneName").stringValue = "08_Beco2";
        ex.ApplyModifiedPropertiesWithoutUndo();

        var template = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<NarratorTrigger>(true)).FirstOrDefault();
        if (template != null)
            NarrationFrom(template, "Narrador_Andaime", "Um muro enorme! Sobe na caixa e depois no andaime, rápido!", 110f, F, 121f, F + 8f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static GameObject PlainSprite(string name, Sprite s, float x, float y, int order, Transform parent, float scale = 1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sortingOrder = order; sr.sharedMaterial = SpriteLitMaterial();
        return go;
    }

    // one-way metal platform; (x, top) = centre of its walkable top edge
    static GameObject Scaffold(string name, float x, float top, Transform parent)
    {
        var go = PlainSprite(name, Spr(BecoArt + "Beco_Andaime.png"), x, top, 5, parent);
        go.layer = GroundLayer;
        var b = go.AddComponent<BoxCollider2D>();
        b.size = new Vector2(3.9f, 0.25f);
        b.offset = new Vector2(0f, -0.125f);
        b.usedByEffector = true;
        var e = go.AddComponent<PlatformEffector2D>();
        e.useOneWay = true; e.surfaceArc = 160f;
        return go;
    }

    static void NarrationFrom(NarratorTrigger template, string name, string text, float xMin, float yMin, float xMax, float yMax)
    {
        var go = UnityEngine.Object.Instantiate(template.gameObject, template.transform.parent);
        go.name = name;
        go.SetActive(true);
        go.transform.position = new Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, 0f);
        go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
        float hx = (xMax - xMin) / 2f, hy = (yMax - yMin) / 2f;
        var poly = go.GetComponent<PolygonCollider2D>();
        if (poly != null)
        {
            poly.offset = Vector2.zero; poly.pathCount = 1;
            poly.SetPath(0, new[] { new Vector2(-hx, -hy), new Vector2(hx, -hy), new Vector2(hx, hy), new Vector2(-hx, hy) });
        }
        var so = new SerializedObject(go.GetComponent<NarratorTrigger>());
        so.FindProperty("narration").stringValue = text;
        so.FindProperty("showOnlyOnce").boolValue = true;
        so.FindProperty("backgroundColor").colorValue = new Color(0.06f, 0.04f, 0.12f, 0.82f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Rain(Ctx c)
    {
        var mainCam = c.scene.GetRootGameObjects().First(g => g.name == "Main Camera");
        var rain = new GameObject("Chuva");
        rain.transform.SetParent(mainCam.transform, false);
        rain.transform.localPosition = new Vector3(2f, 10f, 10f);
        rain.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var ps = rain.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 1.3f; main.startSpeed = 22f;
        main.startSize3D = true; main.startSizeX = 0.07f; main.startSizeY = 0.6f; main.startSizeZ = 1f;
        main.maxParticles = 3000; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(0.8f, 0.85f, 1f, 0.55f); main.prewarm = true;
        var em = ps.emission; em.rateOverTime = 700f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 4f, 0.1f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-2.5f); vel.y = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(0f);
        var pr = rain.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.sharedMaterial = ParticleMat("Chuva", Spr(BecoArt + "Chuva_Gota.png"));
        pr.sortingOrder = 60;
    }

    // ================================================================== BECO 2: chase over the scaffolds
    static void BuildBeco2()
    {
        var c = OpenFromTemplate(Beco2Scene);
        var bg = new GameObject("Fundo").transform; bg.SetParent(c.level, false);
        var props = new GameObject("Objetos").transform; props.SetParent(c.level, false);

        // mirrored alley pieces (different from the first Beco)
        float ppuB = 1168f / BgHeight, ppuC = 976f / BgHeight;
        float wC = 2400f / ppuC, wB = 1016f / ppuB;
        float x0 = 0f;
        void Mirrored(string name, string file, float width, float y)
        {
            var go = Sprite(c, name, Spr(BecoArt + file), x0 + width, y, -20, bg);
            go.GetComponent<SpriteRenderer>().flipX = true;   // flips around the bottom-left pivot
            x0 += width;
        }
        Mirrored("Fundo_C_espelho", "Beco_Fundo_C.png", wC, -0.139f * BgHeight);
        Mirrored("Fundo_D_espelho", "Beco_Fundo_D.png", wC, -0.15f * BgHeight);
        Mirrored("Fundo_B_espelho", "Beco_Fundo_B.png", wB, -0.144f * BgHeight);
        float L = x0;

        // start: on top of the wall Bigode just climbed
        TallWall(c, props, 1.5f, "Muro_Inicio");

        // the scaffold route (x, top). The dog cannot reach anything above ~2.4.
        var route = new[]
        {
            new Vector2(6.5f, 5.0f), new Vector2(13f, 5.6f), new Vector2(19.5f, 4.6f), new Vector2(26f, 5.6f),
            new Vector2(33f, 6.2f), new Vector2(39.5f, 5.2f), new Vector2(45f, 4.8f), new Vector2(49f, 4.8f),
            new Vector2(57f, 5.6f), new Vector2(63.5f, 4.6f), new Vector2(70f, 5.4f), new Vector2(76.5f, 6.0f), new Vector2(82.5f, 4.0f)
        };
        int k = 0;
        foreach (var p in route) Scaffold("Andaime_" + (k++), p.x, p.y, props);

        // ground clutter the dog jumps over
        var cacamba = Spr(BecoArt + "Beco_Cacamba.png");
        var saco = Spr(BecoArt + "Beco_SacoLixo.png");
        foreach (float x in new[] { 29f, 61f })
        {
            var cb = Sprite(c, "Cacamba", cacamba, x, -0.33f, 2, props);
            var col = Solid(c, "Cacamba_Colisor", x - 1.85f, 0f, x + 1.85f, 1.95f);
            col.transform.SetParent(cb.transform, true);
            Sprite(c, "SacoLixo", saco, x + 2.6f, -0.05f, 3, props, 0.75f);
        }

        // the dog can't pass this wall: Bigode jumps it from the last scaffold
        TallWall(c, props, 87f, "Muro_Final");

        // the fence gap: Bigode slips behind the fence (drawn in front of him) into the dark
        float fenceX = 97f;
        Sprite(c, "Cerca_Fresta", Spr(BecoArt + "Beco_CercaFresta.png"), fenceX, -0.05f, 15, props, 1.3f);
        Lamp(c, fenceX - 1.2f, 0.6f, new Color(1f, 0.85f, 0.55f), 2.2f, 1f);
        var exit = new GameObject("Saida_Para_Esconderijo");
        exit.transform.SetParent(c.level, false);
        exit.transform.position = new Vector3(fenceX + 0.2f, 0.8f, 0f);
        exit.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 1.6f);
        var ex = new SerializedObject(exit.AddComponent<SceneExitTrigger2D>());
        ex.FindProperty("nextSceneName").stringValue = "09_Esconderijo";
        ex.FindProperty("fadeDuration").floatValue = 1.2f;
        ex.ApplyModifiedPropertiesWithoutUndo();

        // dog waiting below, it sees Bigode at once and follows him under the scaffolds
        c.dog.name = "CaoVadio";
        c.dog.transform.position = new Vector3(9f, 0.05f, 0f);
        foreach (var sr in c.dog.GetComponentsInChildren<SpriteRenderer>(true)) sr.color = new Color(0.78f, 0.6f, 0.45f);
        var ai = new SerializedObject(c.dog.GetComponent<EnemyChaseAI2D>());
        ai.FindProperty("patrolPoints").arraySize = 0;
        ai.FindProperty("player").objectReferenceValue = c.bigode.transform;
        ai.FindProperty("detectionRadius").floatValue = 10f;
        ai.FindProperty("loseRadius").floatValue = 60f;
        ai.FindProperty("chaseSpeed").floatValue = 5.0f;
        ai.FindProperty("maxSlowdown").floatValue = 0.1f;
        ai.FindProperty("jumpForce").floatValue = 6.8f;
        ai.FindProperty("maxMidairJumps").intValue = 0;
        ai.FindProperty("catchDistance").floatValue = 0.5f;
        ai.FindProperty("zoomInAmount").floatValue = 0f;
        ai.ApplyModifiedPropertiesWithoutUndo();

        Narration(c, "Narrador_Inicio", "Ele está lá embaixo, esperando eu cair! Vamos pelos andaimes, Bigode. Nada de olhar pra baixo!", 0f, 5f, 6f, 10f);
        Narration(c, "Narrador_Meio", "Isso! Continua pulando, ele não alcança a gente aqui em cima!", 43f, 4.8f, 51f, 10f);
        Narration(c, "Narrador_MuroFinal", "Outro muro! Ele não passa daqui. Pula, Bigode!", 80f, 4f, 87f, 10f);
        Narration(c, "Narrador_Fresta", "Ali! Uma fresta na cerca, pequena demais pra ele. Entra!", 89f, 0f, fenceX - 0.6f, 5f);

        // lamps painted on the mirrored backgrounds
        Color warm = new Color(1f, 0.78f, 0.45f);
        float MirrorX(float start, float width, float px, float ppu) => start + width - px / ppu;
        float Y(float oy, float ppu, float imgH, float py) => oy + (imgH - py) / ppu;
        Lamp(c, MirrorX(0f, wC, 1164f, ppuC), Y(-0.139f * BgHeight, ppuC, 976f, 558f), warm, 5f, 1f);
        Lamp(c, MirrorX(0f, wC, 240f, ppuC), Y(-0.139f * BgHeight, ppuC, 976f, 360f), new Color(1f, 0.35f, 0.85f), 6f, 1.2f);
        foreach (var p in new[] { new Vector2(168f, 474f), new Vector2(892f, 476f), new Vector2(1836f, 404f) })
            Lamp(c, MirrorX(wC, wC, p.x, ppuC), Y(-0.15f * BgHeight, ppuC, 976f, p.y), warm, 5f, 0.9f);
        Lamp(c, MirrorX(wC, wC, 1380f, ppuC), Y(-0.15f * BgHeight, ppuC, 976f, 420f), new Color(0.85f, 0.35f, 1f), 6f, 1.1f);
        Lamp(c, MirrorX(2f * wC, wB, 112f, ppuB), Y(-0.144f * BgHeight, ppuB, 1168f, 488f), warm, 7f, 1.1f);

        SetupCommon(c, new Vector2(2.2f, 6.02f), new Vector2(-1.5f, 0f), L, -2.45f, 14.6f,
                    new Color(0.6f, 0.68f, 0.95f), 0.78f, "", "", "", new Vector2(L + 5f, 0f));
        UnityEngine.Object.DestroyImmediate(c.end);
        Rain(c);
        Finish(c);
    }

    static void TallWall(Ctx c, Transform parent, float x, string name)
    {
        var wall = Sprite(c, name, Spr(BecoArt + "Beco_Muro.png"), x, 0f, -4, parent);
        wall.transform.localScale = new Vector3(1f, 1.45f, 1f);
        Solid(c, name + "_Colisor", x - 1.2f, 0f, x + 1.2f, 6f, GroundLayer, parent);
    }

    // ================================================================== ESCONDERIJO: dark hiding place, he sleeps
    static void BuildEsconderijo()
    {
        var c = OpenFromTemplate(EscScene);
        const float L = 30f;
        Sprite(c, "Esconderijo_Fundo", Spr(EscArt + "Esconderijo_Fundo.png"), 0f, -2f, -20, c.level);
        if (c.dog != null) UnityEngine.Object.DestroyImmediate(c.dog);

        Lamp(c, 1.2f, 0.9f, new Color(0.55f, 0.68f, 1f), 9f, 1.2f);     // street light through the gap
        Lamp(c, 23.8f, 9f, new Color(1f, 0.72f, 0.4f), 9f, 0.7f);       // warm crack
        Lamp(c, 25f, 1.2f, new Color(1f, 0.75f, 0.45f), 4f, 0.5f);       // the bed corner

        // the dog barking outside when Bigode gets in
        var barkClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Cachorros/Som_Trovão.wav");
        if (barkClip != null)
        {
            var bark = new GameObject("Latido_LaFora");
            bark.transform.SetParent(c.level, false);
            var a = bark.AddComponent<AudioSource>();
            a.clip = barkClip; a.playOnAwake = true; a.loop = false; a.volume = 0.55f; a.pitch = 0.85f;
        }

        Narration(c, "Narrador_Ufa", "Ufa... ele não cabe aqui. Mas continua lá fora, esperando.", 0f, 0f, 9f, 6f);
        Narration(c, "Narrador_Cama", "Que escuro... mas quentinho. Acho que posso descansar um pouco...", 16f, 0f, 22.5f, 6f);

        var sleep = new GameObject("Dormir_Esconderijo");
        sleep.transform.SetParent(c.level, false);
        sleep.transform.position = new Vector3(24.5f, 1.5f, 0f);
        var box = sleep.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(3f, 3f);
        var cso = new SerializedObject(sleep.AddComponent<SleepCutscene2D>());
        var lie = cso.FindProperty("lieDownFrames"); lie.arraySize = 8;
        for (int i = 0; i < 8; i++) lie.GetArrayElementAtIndex(i).objectReferenceValue = Spr(DeitarArt + "Bigode_Deitar_" + i + ".png");
        var sl = cso.FindProperty("sleepFrames"); sl.arraySize = 2;
        sl.GetArrayElementAtIndex(0).objectReferenceValue = Spr(DeitarArt + "Bigode_Dormindo_0.png");
        sl.GetArrayElementAtIndex(1).objectReferenceValue = Spr(DeitarArt + "Bigode_Dormindo_1.png");
        cso.FindProperty("zSprite").objectReferenceValue = Spr(DeitarArt + "Sono_Z.png");
        cso.FindProperty("nextSceneName").stringValue = "10_Sonho";
        cso.FindProperty("sleepSeconds").floatValue = 4.5f;
        cso.ApplyModifiedPropertiesWithoutUndo();

        SetupCommon(c, new Vector2(6f, 0.02f), new Vector2(-5.5f, 0f), L, -2f, 15f,
                    new Color(0.5f, 0.55f, 0.8f), 0.35f, "", "", "", new Vector2(L + 5f, 0f));
        UnityEngine.Object.DestroyImmediate(c.end);
        Finish(c);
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
        var camData = go.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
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
