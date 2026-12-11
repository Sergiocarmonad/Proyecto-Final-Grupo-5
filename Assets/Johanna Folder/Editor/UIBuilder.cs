// Herramienta temporal para montar la UI de Figma en Unity.
// Menu: Tools > UI > Montar todo (en la escena abierta)
// No cambia scripts de nadie: solo arma objetos en la escena y cambia campos en el Inspector.
#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class UIBuilder
{
    const string Root = "Assets/Johanna Folder";
    const string SpriteDir = Root + "/UI/Sprites";
    const string PrefabDir = Root + "/UI/Prefabs";
    const string FontDir = Root + "/Fonts";

    static readonly Rect SCREEN = new Rect(0, 0, 1920, 1080);
    static readonly Vector2 C = new Vector2(0.5f, 0.5f);
    static readonly Color BgBlue = new Color(0.05f, 0.17f, 0.43f, 1f);

    static TMP_FontAsset titan, fredoka;
    // Borde azul por fuera de la letra (como el stroke de Figma) y sombra hacia abajo
    const float FaceDilate = 0.45f, OutlineWidth = 0.45f, ShadowY = -0.45f;
    static Material matBlue, matFredoka, matOrange, matRed;

    // ---------------------------------------------------------------- menu
    [MenuItem("Tools/UI/Montar todo (escena abierta)")]
    public static void BuildAll()
    {
        PrepareAssets();
        BuildHud();
        BuildMenus();
        BuildTutorial();
        BuildLevelIntro();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[UI] Listo: HUD y pantallas montadas.");
    }

    // Agrega (o rehace) la fila de idioma en el prefab de Ajustes sin volver a montar todo
    [MenuItem("Tools/UI/Agregar selector de idioma (Settings)")]
    public static void AddLanguageRow()
    {
        PrepareAssets();
        string path = PrefabDir + "/Screen_Settings.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform old = root.transform.Find("Row_Language");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            LanguageRow(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("[UI] Listo: fila de idioma en Screen_Settings.");
    }

    // Arma el pop-up del tutorial (nivel cero) como prefab en UI/Resources; MenuFlow lo pone en el HUD al jugar
    [MenuItem("Tools/UI/Crear tutorial (nivel cero)")]
    public static void CreateTutorial()
    {
        PrepareAssets();
        BuildTutorial();
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] Listo: tutorial en " + TutorialPrefab);
    }

    // Cómo jugar en el orden de los niveles (basura, petróleo, pez, pulpo, y cómo limpiar la tinta) y botón "How to Play" en la pausa,
    // sin volver a montar todo
    [MenuItem("Tools/UI/Actualizar Cómo jugar y Pausa")]
    public static void UpdateHowToPlayAndPause()
    {
        PrepareAssets();
        EditPrefab("Screen_HowToPlay", s =>
        {
            AddVignetteUnderBackground(s);
            SetRowText(s, "Row_1", "Catch the trash", "Don't let falling trash hit the reef");
            SetRowText(s, "Row_2", "Clean the coral", "Spray the oil off the corals");
            SetRowText(s, "Row_4", "Face the octopus", "Watch out for its ink! Spray to clean it");
        });
        EditPrefab("Screen_Pause", s =>
        {
            bool firstTime = s.Find("Button_HowToPlay") == null;
            foreach (var n in new[] { "Icon_HowToPlay", "Button_HowToPlay" })
            {
                var old = s.Find(n);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            Place((RectTransform)s.Find("Panel"), SCREEN, F(608, 419, 704, 487), C, C);
            // las filas de Ajustes y Menú principal bajan una fila (solo la primera vez)
            if (firstTime)
            {
                foreach (var n in new[] { "Icon_Settings", "Button_Settings", "Icon_Menu", "Button_MainMenu" })
                {
                    var rt = (RectTransform)s.Find(n);
                    if (rt != null) rt.anchoredPosition -= new Vector2(0, 82);
                }
            }
            var icon = RoundButton(s, "Icon_HowToPlay", "icon_help", F(715, 600, 66, 60));
            var button = BubbleButton(s, "Button_HowToPlay", 3, "How to Play", F(795, 607, 410, 46), 26);
            int at = s.Find("Button_Resume").GetSiblingIndex() + 1;
            icon.transform.SetSiblingIndex(at);
            button.transform.SetSiblingIndex(at + 1);
        });
        Debug.Log("[UI] Listo: Cómo jugar y Pausa actualizados.");
    }

    // Pantalla de título como en Figma: placa más ancha, "CORAL RESCUE" en Matcha, estrella más grande
    // y coral asomado detrás de la placa, sin volver a montar todo
    [MenuItem("Tools/UI/Actualizar pantalla de título")]
    public static void UpdateTitle()
    {
        PrepareAssets();
        EditPrefab("Screen_Title", TitleArt);
        Debug.Log("[UI] Listo: pantalla de título actualizada.");
    }

    static void TitleArt(Transform s)
    {
        foreach (var n in new[] { "Coral_Clip", "Title_CoralRescue" })
        {
            var old = s.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        var plate = (RectTransform)s.Find("TitlePlate");
        Place(plate, SCREEN, F(243, 143, 1435, 242.4f), C, C);

        // el coral asoma por encima de la placa; la máscara corta la parte que se vería a través del vidrio
        var clipF = F(708, 41, 520, 110);
        var clip = NewRT("Coral_Clip", s); Place(clip, SCREEN, clipF, C, C);
        clip.gameObject.AddComponent<RectMask2D>();
        Img("Coral", clip, clipF, F(708, 41, 520, 206), "pause_coral", C, C);
        clip.SetSiblingIndex(plate.GetSiblingIndex());

        // el nombre va como imagen porque la fuente Matcha no está como fuente de texto en Unity
        foreach (var n in new[] { "Text_GameName", "J_Stroke_Text_GameName" })
        {
            var t = s.Find(n);
            if (t != null) t.gameObject.SetActive(false);
        }
        var title = Pic(s, "Title_CoralRescue", "title_coral_rescue", F(353, 180, 1217, 206));
        title.transform.SetSiblingIndex(plate.GetSiblingIndex() + 1);

        var star = s.Find("Starfish").GetComponent<Image>();
        star.sprite = S("title_starfish_big");
        Place((RectTransform)star.transform, SCREEN, F(169, 87, 225, 215), C, C);
    }

    // Viñeta debajo del azul: si la pantalla se abre desde la pausa, MenuFlow apaga el azul
    // y se ve el juego congelado oscurecido (igual que Ajustes)
    static void AddVignetteUnderBackground(Transform s)
    {
        if (s.Find("BackgroundVignette") != null) return;
        var vig = NewRT("BackgroundVignette", s); Stretch(vig); vig.SetSiblingIndex(0);
        var vigImg = vig.gameObject.AddComponent<Image>(); vigImg.sprite = S("menu_vignette"); vigImg.raycastTarget = true;
    }

    static void EditPrefab(string name, System.Action<Transform> edit)
    {
        string path = $"{PrefabDir}/{name}.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void SetRowText(Transform screen, string row, string title, string description)
    {
        var r = screen.Find(row);
        if (r == null) { Debug.LogWarning("[UI] No encontré " + row); return; }
        foreach (var t in r.GetComponentsInChildren<TMP_Text>(true))
        {
            // el texto de adelante y su copia del borde
            if (t.name == "Title" || t.name == "J_Stroke_Title") t.text = title;
            if (t.name == "Description" || t.name == "J_Stroke_Description") t.text = description;
        }
    }

    // Pantalla de inicio de nivel (LEVEL N + qué hay de nuevo + Let's go!) como prefab en UI/Resources
    [MenuItem("Tools/UI/Crear inicio de nivel")]
    public static void CreateLevelIntro()
    {
        PrepareAssets();
        BuildLevelIntro();
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] Listo: inicio de nivel en " + LevelIntroPrefab);
    }

    // Título con el arrecife vivo detrás: cambia el azul plano por la viñeta (solo toca ese prefab)
    [MenuItem("Tools/UI/Fondo vivo en el título")]
    public static void LiveTitleBackground()
    {
        // el título, las pantallas que se abren desde él (ajustes y créditos) y "Reef Saved!"
        foreach (var name in new[] { "Screen_Title", "Screen_Settings", "Screen_Credits", "Screen_GameComplete" })
        {
            string path = PrefabDir + "/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                VignetteBackground(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] Listo: título, ajustes, créditos y Reef Saved dejan ver el arrecife detrás");
    }

    // Transición de burbujas (las de Eli) entre el inicio de nivel y el juego; solo toca ese prefab
    [MenuItem("Tools/UI/Agregar transición de burbujas")]
    public static void AddBubbleTransition()
    {
        string path = SpriteDir + "/fx_bubble.png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning("[UI] Falta " + path); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();

        var root = PrefabUtility.LoadPrefabContents(LevelIntroPrefab);
        try
        {
            var intro = root.GetComponent<LevelIntro>();
            if (intro == null) { Debug.LogWarning("[UI] El inicio de nivel no tiene LevelIntro"); return; }
            SetRef(intro, "_bubble", S("fx_bubble"));
            PrefabUtility.SaveAsPrefabAsset(root, LevelIntroPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] Listo: transición de burbujas en el inicio de nivel");
    }

    // El tutorial y el aviso de la tinta salen solo la primera vez; esto los deja como si nunca se hubieran visto
    // Cómic de inicio (las viñetas de Eli antes de How To Play) como prefab en UI/Resources
    [MenuItem("Tools/UI/Crear cómic de inicio")]
    public static void CreateComicIntro()
    {
        PrepareAssets();
        PrepareComicSprites();
        BuildComicIntro();
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] Listo: cómic de inicio en " + ComicIntroPrefab);
    }

    [MenuItem("Tools/UI/Volver a mostrar el tutorial")]
    public static void ResetTutorial()
    {
        TutorialFlow.ResetDone();
        Debug.Log("[UI] El tutorial vuelve a salir la próxima vez que se juegue.");
    }

    [MenuItem("Tools/UI/Solo actualizar estilo de textos")]
    public static void OnlyTextStyle()
    {
        PrepareAssets();
        Debug.Log("[UI] Materiales de texto actualizados.");
    }

    // ---------------------------------------------------------------- assets
    static void PrepareAssets()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool changed = ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled ||
                           ti.textureCompression != TextureImporterCompression.Uncompressed || ti.spriteImportMode != SpriteImportMode.Single;
            if (!changed) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder(Root + "/UI", "Prefabs");

        titan = MakeFont("TitanOne-Regular.ttf", "TitanOne SDF");
        fredoka = MakeFont("Fredoka-SemiBold.ttf", "Fredoka SemiBold SDF");
        matBlue = MakeMat(titan, "TitanOne Stroke Blue", Hex("0B5E9C"));
        matOrange = MakeMat(titan, "TitanOne Stroke Orange", Hex("8A3B00"));
        matRed = MakeMat(titan, "TitanOne Stroke Red", Hex("6E0B0B"));
        matFredoka = MakeMat(fredoka, "Fredoka Stroke Blue", Hex("0B5E9C"));
        AssetDatabase.SaveAssets();
    }

    static TMP_FontAsset MakeFont(string ttf, string assetName)
    {
        string path = $"{FontDir}/{assetName}.asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa != null && fa.atlasPadding >= 16) return fa;
        if (fa != null) AssetDatabase.DeleteAsset(path); // se rehace con más espacio para el borde
        var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontDir}/{ttf}");
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 18, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = assetName;
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = assetName + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = assetName + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~");
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // Borde de color y sombra suave, como en Figma
    static Material MakeMat(TMP_FontAsset fa, string name, Color outline)
    {
        string path = $"{FontDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(fa.material) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        // El shader "Mobile" que trae la fuente no hace borde; se usa el normal de TextMeshPro
        var sdf = Shader.Find("TextMeshPro/Distance Field");
        m.shader = sdf != null ? sdf : fa.material.shader;
        m.CopyPropertiesFromMaterial(fa.material);
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        m.SetFloat(ShaderUtilities.ID_FaceDilate, FaceDilate);
        m.SetColor(ShaderUtilities.ID_OutlineColor, outline);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.02f, 0.2f, 0.4f, 0.4f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, ShadowY);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, FaceDilate + OutlineWidth);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        ShaderUtilities.UpdateShaderRatios(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- helpers
    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static Rect F(float x, float y, float w, float h) => new Rect(x, y, w, h);
    static Sprite S(string n)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{n}.png");
        if (s == null) Debug.LogWarning("[UI] Falta sprite " + n);
        return s;
    }

    static RectTransform NewRT(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // f y parentF van en coordenadas de Figma (arriba-izquierda, 1920x1080)
    static void Place(RectTransform rt, Rect parentF, Rect f, Vector2 anchor, Vector2 pivot)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = new Vector2(f.width, f.height);
        float ux = f.x - parentF.x;
        float uy = parentF.height - (f.y - parentF.y) - f.height;
        var pivotPt = new Vector2(ux + pivot.x * f.width, uy + pivot.y * f.height);
        var anchorPt = new Vector2(anchor.x * parentF.width, anchor.y * parentF.height);
        rt.anchoredPosition = pivotPt - anchorPt;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero; rt.pivot = C;
        rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
    }

    static Image Img(string name, Transform parent, Rect parentF, Rect f, string sprite, Vector2 anchor, Vector2 pivot)
    {
        var rt = NewRT(name, parent);
        Place(rt, parentF, f, anchor, pivot);
        var img = rt.gameObject.AddComponent<Image>();
        if (sprite != null) img.sprite = S(sprite);
        img.raycastTarget = false;
        return img;
    }

    // El texto de adelante va blanco y limpio; el borde y la sombra van en una copia detrás (TextStroke)
    static void Style(TextMeshProUGUI t, string text, TMP_FontAsset font, Material mat, float size, TextAlignmentOptions align)
    {
        if (text != null) t.text = text;
        t.font = font;
        t.fontSharedMaterial = font.material;
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.alignment = align;
        t.color = Color.white;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.margin = Vector4.zero;
        t.raycastTarget = false;
        AddStroke(t, mat);
    }

    static void AddStroke(TextMeshProUGUI t, Material strokeMat)
    {
        var parent = t.transform.parent;
        string n = "J_Stroke_" + t.name;
        var old = parent.Find(n);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var rt = NewRT(n, parent);
        rt.SetSiblingIndex(t.transform.GetSiblingIndex());
        var src = t.rectTransform;
        rt.anchorMin = src.anchorMin; rt.anchorMax = src.anchorMax; rt.pivot = src.pivot;
        rt.sizeDelta = src.sizeDelta; rt.anchoredPosition = src.anchoredPosition;
        var c = rt.gameObject.AddComponent<TextMeshProUGUI>();
        c.font = t.font;
        c.fontSharedMaterial = strokeMat;
        c.color = strokeMat.GetColor(ShaderUtilities.ID_OutlineColor);
        c.text = t.text; c.fontSize = t.fontSize; c.alignment = t.alignment;
        c.enableAutoSizing = false;
        c.textWrappingMode = TextWrappingModes.NoWrap;
        c.overflowMode = TextOverflowModes.Overflow;
        c.margin = Vector4.zero;
        c.raycastTarget = false;
        SetRef(rt.gameObject.AddComponent<TextStroke>(), "_source", t);
    }

    static TextMeshProUGUI Txt(string name, Transform parent, Rect parentF, Rect f, string text, TMP_FontAsset font, Material mat,
                               float size, TextAlignmentOptions align, Vector2 anchor, Vector2 pivot)
    {
        var rt = NewRT(name, parent);
        Place(rt, parentF, f, anchor, pivot);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        Style(t, text, font, mat, size, align);
        return t;
    }

    static Component View(GameObject go, string typeName) =>
        go.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == typeName);

    static void SetField(Object target, string field, System.Action<SerializedProperty> set)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"[UI] No encontré {field} en {target.name}"); return; }
        set(p);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void SetRef(Object t, string f, Object v) => SetField(t, f, p => p.objectReferenceValue = v);
    static void SetInt(Object t, string f, int v) => SetField(t, f, p => p.intValue = v);
    static void SetRefArray(Object t, string f, Object[] values) => SetField(t, f, p =>
    {
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    });
    static void SetColor(Object t, string f, Color v) => SetField(t, f, p => p.colorValue = v);
    static void SetFloat(Object t, string f, float v) => SetField(t, f, p => p.floatValue = v);
    static void SetString(Object t, string f, string v) => SetField(t, f, p => p.stringValue = v);

    // Mueve un objeto de Julian adentro de un contenedor nuestro
    static RectTransform Adopt(Transform hud, string name, Transform newParent)
    {
        var t = hud.Find(name);
        if (t == null) t = FindDeep(hud, name);
        if (t == null) { Debug.LogWarning("[UI] No encontré " + name); return null; }
        t.SetParent(newParent, false);
        return (RectTransform)t;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform c in root.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
        return null;
    }

    // ---------------------------------------------------------------- HUD
    static void BuildHud()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) { Debug.LogError("[UI] No hay Canvas en la escena."); return; }
        var hud = canvas.transform.Find("HUD");

        // Si ya se había montado, devolver los objetos de Julian y borrar lo nuestro
        foreach (var t in hud.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("J_")).ToList())
        {
            if (t == null) continue;
            foreach (var child in t.Cast<Transform>().ToList())
                if (!child.name.StartsWith("J_")) child.SetParent(hud, false);
        }
        foreach (var t in hud.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("J_")).ToList())
            if (t != null) Object.DestroyImmediate(t.gameObject);

        var vHealth = View(canvas, "ReefHealthHudView");
        var vTimer = View(canvas, "LevelTimerHudView");
        var vTrash = View(canvas, "TrashCounterHudView");
        var vWeapon = View(canvas, "ActiveWeaponHudView");
        var vCoral = View(canvas, "CoralAlertHudView");
        var vWheel = View(hud.gameObject, "WeaponWheelHudView");
        var vRadar = View(hud.gameObject, "RadarHudView");
        var vOcto = View(hud.gameObject, "OctopusAlertHudView");
        var vInk = View(hud.gameObject, "ScreenInkHudView");
        var TL = new Vector2(0, 1); var TC = new Vector2(0.5f, 1); var TR = new Vector2(1, 1);
        var BL = new Vector2(0, 0); var BC = new Vector2(0.5f, 0); var BR = new Vector2(1, 0);

        // --- Tinta del pulpo (atrás de todo el HUD)
        var ink = hud.Find("HUD_Ink");
        ink.SetSiblingIndex(0);
        SetColor(vInk, "_inkColor", new Color(0, 0, 0, 0));
        ink.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        var splat1 = InkSplat(ink, "J_InkSplat_1", "ink_splat_1", 1260, 1323.4f, 520, 429.7f, 0);
        var splat2 = InkSplat(ink, "J_InkSplat_2", "ink_splat_2", 1140, 999.1f, 1470.5f, 559.7f, -25);
        var splat3 = InkSplat(ink, "J_InkSplat_3", "ink_splat_1", 840, 882.3f, 999.8f, 900, 150);
        // Temblor de las manchas al caer (escucha el evento de Julian, no cambia su script)
        if (vInk != null)
        {
            var impact = vInk.GetComponent<InkImpact>();
            if (impact == null) impact = vInk.gameObject.AddComponent<InkImpact>();
            SetRef(impact, "_screenInk", new SerializedObject(vInk).FindProperty("_screenInk").objectReferenceValue);
            SetRefArray(impact, "_splats", new Object[] { splat1, splat2, splat3 });
            EditorUtility.SetDirty(impact);
        }
        var vig = NewRT("J_InkVignette", ink); Stretch(vig);
        var vigImg = vig.gameObject.AddComponent<Image>(); vigImg.sprite = S("ink_vignette"); vigImg.raycastTarget = false;

        // --- Puntos por pez atrapado: "+50" que sale al lado del pez, sube y se desvanece
        {
            var tpl = NewRT("J_FishBonusTemplate", hud);
            tpl.anchorMin = tpl.anchorMax = tpl.pivot = C; tpl.sizeDelta = new Vector2(220, 80);
            tpl.gameObject.AddComponent<CanvasGroup>();
            var val = NewRT("J_Value", tpl); Stretch(val);
            var valTmp = val.gameObject.AddComponent<TextMeshProUGUI>();
            Style(valTmp, "+10", titan, matBlue, 54, TextAlignmentOptions.Center); // blanco con borde azul
            tpl.gameObject.SetActive(false);
            var fishBonus = hud.GetComponent<FishBonusPopup>();
            if (fishBonus == null) fishBonus = hud.gameObject.AddComponent<FishBonusPopup>();
            SetRef(fishBonus, "_popupTemplate", tpl);
            SetInt(fishBonus, "_pointsPerFish", 10);
            SetRef(fishBonus, "_canvas", canvas.transform);
            SetRef(fishBonus, "_fishSpawner", Object.FindFirstObjectByType<Game.Reef.FishSpawner>(FindObjectsInactive.Include));
            SetRef(fishBonus, "_levelFlowController", Object.FindFirstObjectByType<Game.Flow.LevelFlowController>(FindObjectsInactive.Include));
            EditorUtility.SetDirty(fishBonus);
        }

        // --- Basura (arriba izquierda)
        var fTrash = F(40, 40, 402, 83);
        var trash = NewRT("J_TrashPanel", hud); Place(trash, SCREEN, fTrash, TL, TL);
        Img("J_Bg", trash, fTrash, fTrash, "hud_trash_bg", TL, TL);
        var trashText = Adopt(hud, "HUD_Trash", trash);
        Place(trashText, fTrash, F(186, 57, 200, 46), TL, TL);
        Style(trashText.GetComponent<TextMeshProUGUI>(), "12", titan, matBlue, 40, TextAlignmentOptions.MidlineLeft);
        SetString(vTrash, "_textFormat", "{0}");

        // --- Tiempo (arriba centro)
        var fTimer = F(771, 40, 378, 79.31f);
        var timer = NewRT("J_TimerPanel", hud); Place(timer, SCREEN, fTimer, TC, TC);
        Img("J_Bg", timer, fTimer, fTimer, "hud_timer_bg", TL, TL);
        var timerText = Adopt(hud, "HUD_Timer", timer);
        Place(timerText, fTimer, F(913, 57, 200, 44), TL, TL);
        Style(timerText.GetComponent<TextMeshProUGUI>(), "01:45", titan, matBlue, 38, TextAlignmentOptions.MidlineLeft);
        SetColor(vTimer, "_lowTimeColor", Hex("FF6B6B"));

        // --- Salud del arrecife (arriba derecha)
        var fHealth = F(1330, 40, 434, 98);
        var health = NewRT("J_HealthPanel", hud); Place(health, SCREEN, fHealth, TR, TR);
        // Burbuja del corazón separada del texto para alinearla con las burbujas de basura y tiempo (centro en y = 81.5)
        Img("J_Heart", health, fHealth, F(1330, 44, 83, 75), "hud_health_heart", TL, TL);
        Img("J_Label", health, fHealth, F(1432, 41, 156, 30), "hud_health_label", TL, TL);
        // el relleno ocupa todo el vidrio por dentro (6 px de margen a cada lado) para llegar al borde en 100
        var fill = Img("J_Fill", health, fHealth, F(1430, 94, 328, 17.2f), "hud_health_fill", TL, TL);
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.fillAmount = 0.8f;
        fill.color = new Color(0.25f, 0.85f, 0.45f, 1f);
        Img("J_Glass", health, fHealth, F(1424, 89, 340, 27.2f), "hud_health_glass", TL, TL);
        var healthText = Adopt(hud, "HUD_Health", health);
        Place(healthText, fHealth, F(1600, 44, 158, 25), TL, TL);
        Style(healthText.GetComponent<TextMeshProUGUI>(), "80/100", titan, matBlue, 22, TextAlignmentOptions.MidlineRight);
        SetRef(vHealth, "_fillImage", fill);

        // --- Pausa (arriba derecha)
        var pause = Img("J_PauseButton", hud, SCREEN, F(1788, 47, 92, 83.64f), "hud_pause", TR, TR);
        pause.raycastTarget = true;
        pause.gameObject.AddComponent<Button>().targetGraphic = pause;

        // --- Radar (abajo izquierda)
        var radar = (RectTransform)hud.Find("HUD_Radar");
        Place(radar, SCREEN, F(40, 760, 280, 280), BL, BL);
        var radarImg = radar.GetComponent<Image>(); radarImg.sprite = S("hud_radar_bg"); radarImg.color = Color.white; radarImg.raycastTarget = false;
        SetFloat(vRadar, "_edgePadding", 32);
        var blip = radar.Find("Blip");
        if (blip != null) { var bi = blip.GetComponent<Image>(); bi.sprite = S("hud_radar_blip"); ((RectTransform)blip).sizeDelta = new Vector2(22, 22); }
        // Basura en el radar (el radar de Julian solo muestra corales y peces)
        {
            var trashRadar = radar.GetComponent<TrashRadarIcons>();
            if (trashRadar == null) trashRadar = radar.gameObject.AddComponent<TrashRadarIcons>();
            var radarCtrl = Object.FindFirstObjectByType<Game.Radar.RadarController>(FindObjectsInactive.Include);
            SetRef(trashRadar, "_radarController", radarCtrl);
            SetRef(trashRadar, "_radarOrigin", radarCtrl != null ? new SerializedObject(radarCtrl).FindProperty("_radarOrigin").objectReferenceValue : null);
            var area = vRadar != null ? new SerializedObject(vRadar).FindProperty("_radarArea").objectReferenceValue as RectTransform : null;
            SetRef(trashRadar, "_radarArea", area != null ? area : radar);
            SetRef(trashRadar, "_trashSpawner", Object.FindFirstObjectByType<Game.Reef.TrashSpawner>(FindObjectsInactive.Include));
            SetRef(trashRadar, "_icon", S("radar_trash"));
            SetFloat(trashRadar, "_iconSize", 24f);
            EditorUtility.SetDirty(trashRadar);
        }

        // --- Herramienta activa (abajo derecha)
        var fWeapon = F(1450, 916, 430, 124);
        var weapon = NewRT("J_WeaponPanel", hud); Place(weapon, SCREEN, fWeapon, BR, BR);
        Img("J_Plate", weapon, fWeapon, F(1450, 931.39f, 400, 93.23f), "hud_tool_plate", TL, TL);
        var nameText = Adopt(hud, "HUD_Weapon", weapon);
        Place(nameText, fWeapon, F(1494, 963, 180, 34), TL, TL);
        Style(nameText.GetComponent<TextMeshProUGUI>(), "Spray", titan, matBlue, 30, TextAlignmentOptions.MidlineLeft);
        var ammo = Txt("J_Ammo", weapon, fWeapon, F(1600, 963, 142, 34), "75/100", titan, matBlue, 30, TextAlignmentOptions.MidlineRight, TL, TL);
        var reload = NewRT("J_ReloadBar", weapon); Place(reload, fWeapon, F(1494, 1002, 170, 13.6f), TL, TL);
        var rFill = Img("J_Fill", reload, F(1494, 1002, 170, 13.6f), F(1498, 1005, 162, 7.6f), "hud_reload_fill", TL, TL);
        rFill.type = Image.Type.Filled; rFill.fillMethod = Image.FillMethod.Horizontal; rFill.fillOrigin = 0; rFill.fillAmount = 0.55f;
        Img("J_Glass", reload, F(1494, 1002, 170, 13.6f), F(1494, 1002, 170, 13.6f), "hud_reload_glass", TL, TL);
        reload.gameObject.SetActive(false);
        Img("J_Ring", weapon, fWeapon, F(1756, 916, 124, 124), "hud_tool_ring", TL, TL);
        var icon = Img("J_ToolIcon", weapon, fWeapon, F(1798, 958, 40, 40), "icon_waterdrops", TL, TL);
        icon.preserveAspect = true;
        SetRef(vWeapon, "_weaponNameText", nameText.GetComponent<TextMeshProUGUI>());
        SetRef(vWeapon, "_ammoText", ammo);
        SetRef(vWeapon, "_weaponIconImage", icon);
        SetRef(vWeapon, "_reloadRoot", reload.gameObject);
        SetRef(vWeapon, "_reloadFillImage", rFill);
        SetString(vWeapon, "_noAmmoText", "");

        // Iconos de las herramientas (los usa el código para el HUD y la rueda)
        SetToolIcon("Assets/Game/Data/Weapon_Collect.asset", "icon_trashbag");
        SetToolIcon("Assets/Game/Data/Weapon_Clean.asset", "icon_waterdrops");
        SetToolIcon("Assets/Game/Data/Weapon_Hunt.asset", "icon_lionfish");

        // --- Alerta de coral (abajo centro)
        var fAlert = F(640, 914, 639.29f, 126.29f);
        var alert = NewRT("J_CoralAlertPanel", hud); Place(alert, SCREEN, fAlert, BC, BC);
        var alertCg = alert.gameObject.AddComponent<CanvasGroup>(); alertCg.blocksRaycasts = false; alertCg.interactable = false;
        Img("J_Bg", alert, fAlert, fAlert, "hud_alert_coral", TL, TL);
        var alertText = Adopt(hud, "HUD_Alert", alert);
        Place(alertText, fAlert, F(785, 960, 470, 34), TL, TL);
        var at = alertText.GetComponent<TextMeshProUGUI>();
        Style(at, "Coral getting dirty!", titan, matOrange, 28, TextAlignmentOptions.MidlineLeft);
        at.enableAutoSizing = true; at.fontSizeMin = 16; at.fontSizeMax = 28;
        SetRef(vCoral, "_alertRoot", alert.gameObject);
        SetRef(vCoral, "_canvasGroup", alertCg);
        SetColor(vCoral, "_alertColor", Color.white);
        // Textos para el jugador (sin los nombres internos tipo "Coral_B")
        SetString(vCoral, "_singleAlertFormat", "A coral needs cleaning!");
        SetString(vCoral, "_multipleAlertsFormat", "{0} corals need cleaning!");
        SetString(vCoral, "_fallbackCountFormat", "{0} corals need cleaning!");

        // --- Alerta del pulpo (centro)
        var fOcto = F(593, 428, 734, 145);
        var octo = NewRT("J_OctopusAlertPanel", hud); Place(octo, SCREEN, fOcto, C, C);
        var octoCg = octo.gameObject.AddComponent<CanvasGroup>(); octoCg.blocksRaycasts = false; octoCg.interactable = false;
        Img("J_Bg", octo, fOcto, fOcto, "hud_alert_enemy", TL, TL);
        var octoText = Adopt(hud, "HUD_OctopusAlert", octo);
        Place(octoText, fOcto, F(759, 481, 540, 37), TL, TL);
        var ot = octoText.GetComponent<TextMeshProUGUI>();
        Style(ot, "An enemy is approaching!", titan, matRed, 32, TextAlignmentOptions.MidlineLeft);
        ot.enableAutoSizing = true; ot.fontSizeMin = 18; ot.fontSizeMax = 32;
        var oldCg = octoText.GetComponent<CanvasGroup>(); if (oldCg != null) oldCg.alpha = 1f;
        SetRef(vOcto, "_alertRoot", octo.gameObject);
        SetRef(vOcto, "_canvasGroup", octoCg);
        SetColor(vOcto, "_warningColor", Color.white);

        // --- Rueda de herramientas (centro)
        var wheel = (RectTransform)hud.Find("HUD_Wheel");
        wheel.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        var overlay = NewRT("J_WheelOverlay", wheel);
        overlay.anchorMin = overlay.anchorMax = C; overlay.sizeDelta = new Vector2(4000, 2400); overlay.anchoredPosition = Vector2.zero;
        var ovImg = overlay.gameObject.AddComponent<Image>(); ovImg.color = new Color(4 / 255f, 22 / 255f, 63 / 255f, 0.6f); ovImg.raycastTarget = false;
        overlay.SetSiblingIndex(0);
        var ring = NewRT("J_WheelRing", wheel); ring.anchorMin = ring.anchorMax = C; ring.sizeDelta = new Vector2(540, 540); ring.anchoredPosition = Vector2.zero;
        var ringImg = ring.gameObject.AddComponent<Image>(); ringImg.sprite = S("hud_wheel_ring"); ringImg.raycastTarget = false;
        ring.SetSiblingIndex(1);
        var slotPos = new[] { new Vector2(0, 270), new Vector2(234, -135), new Vector2(-234, -135) };
        for (int i = 0; i < 3; i++)
        {
            var slot = (RectTransform)wheel.Find("Slot_" + i);
            if (slot == null) continue;
            slot.anchorMin = slot.anchorMax = C; slot.pivot = C; slot.sizeDelta = new Vector2(108, 108); slot.anchoredPosition = slotPos[i];
            slot.GetComponent<Image>().sprite = S("hud_wheel_disc");
            var lb = NewRT("J_Lifebuoy", slot); lb.anchorMin = lb.anchorMax = C; lb.sizeDelta = new Vector2(240, 240); lb.anchoredPosition = Vector2.zero;
            var lbImg = lb.gameObject.AddComponent<Image>(); lbImg.sprite = S("hud_lifebuoy"); lbImg.raycastTarget = false;
            lb.SetSiblingIndex(0);
            var ic = (RectTransform)slot.Find("Icon_" + i);
            if (ic != null) { ic.anchorMin = ic.anchorMax = C; ic.sizeDelta = new Vector2(72, 72); ic.anchoredPosition = Vector2.zero; ic.GetComponent<Image>().preserveAspect = true; }
            var nm = (RectTransform)slot.Find("Name_" + i);
            if (nm != null)
            {
                nm.anchorMin = nm.anchorMax = C; nm.pivot = C; nm.sizeDelta = new Vector2(260, 34); nm.anchoredPosition = new Vector2(0, -140);
                Style(nm.GetComponent<TextMeshProUGUI>(), null, titan, matBlue, 28, TextAlignmentOptions.Center);
            }
        }
        var center = NewRT("J_WheelHoveredName", wheel); center.anchorMin = center.anchorMax = C; center.sizeDelta = new Vector2(400, 80); center.anchoredPosition = Vector2.zero;
        var ct = center.gameObject.AddComponent<TextMeshProUGUI>(); Style(ct, "Spray", titan, matBlue, 64, TextAlignmentOptions.Center);
        var hint = NewRT("J_WheelHint", wheel); hint.anchorMin = hint.anchorMax = C; hint.sizeDelta = new Vector2(500, 34); hint.anchoredPosition = new Vector2(0, -325);
        var ht = hint.gameObject.AddComponent<TextMeshProUGUI>(); Style(ht, "Release TAB to equip", titan, matBlue, 26, TextAlignmentOptions.Center);
        SetRef(vWheel, "_hoveredWeaponNameText", ct);
        SetColor(vWheel, "_normalSlotColor", new Color(0.88f, 0.95f, 1f, 0.8f));
        SetColor(vWheel, "_equippedSlotColor", Color.white);
        SetColor(vWheel, "_hoveredSlotColor", new Color(0.45f, 0.8f, 1f, 1f));

        // La pantalla de victoria ahora es la nuestra; Julian sigue prendiendo la cámara del personaje
        var vVictory = View(hud.gameObject, "VictoryUIView");
        foreach (var f in new[] { "_victoryPanel", "_trashText", "_healthText", "_bonusPointsText" }) SetRef(vVictory, f, null);

        // Fuera de Play estas piezas quedan ocultas (los scripts las muestran cuando toca)
        foreach (var n in new[] { "HUD_Wheel", "HUD_Ink", "J_CoralAlertPanel", "J_OctopusAlertPanel" })
        {
            var t = FindDeep(hud, n);
            var cg = t != null ? t.GetComponent<CanvasGroup>() : null;
            if (cg != null) cg.alpha = 0f;
        }
    }

    static RectTransform InkSplat(Transform parent, string name, string sprite, float w, float h, float cx, float cy, float rot)
    {
        var rt = NewRT(name, parent);
        rt.anchorMin = rt.anchorMax = C; rt.pivot = C;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(cx - 960f, 540f - cy);
        rt.localRotation = Quaternion.Euler(0, 0, rot);
        var img = rt.gameObject.AddComponent<Image>(); img.sprite = S(sprite); img.raycastTarget = false;
        img.color = new Color(1, 1, 1, 0.94f);
        return rt;
    }

    static void SetToolIcon(string assetPath, string sprite)
    {
        var cfg = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
        if (cfg == null) { Debug.LogWarning("[UI] No encontré " + assetPath); return; }
        SetRef(cfg, "_icon", S(sprite));
        EditorUtility.SetDirty(cfg);
    }

    // ---------------------------------------------------------------- Menús
    static void BuildMenus()
    {
        var old = GameObject.Find("J_MenuCanvas");
        if (old != null) Object.DestroyImmediate(old);
        var cgo = new GameObject("J_MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.layer = LayerMask.NameToLayer("UI");
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
        var scaler = cgo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;

        var title = BuildTitle(cgo.transform);
        var howTo = BuildHowToPlay(cgo.transform);
        var credits = BuildCredits(cgo.transform);
        var settings = BuildSettings(cgo.transform);
        var pause = BuildPause(cgo.transform);
        var gameOver = BuildGameOver(cgo.transform);
        var levelDone = BuildLevelComplete(cgo.transform);
        var gameDone = BuildGameComplete(cgo.transform);

        var flow = cgo.AddComponent<MenuFlow>();
        cgo.AddComponent<DebugKeys>();
        SetRef(flow, "_titleScreen", title); SetRef(flow, "_howToPlayScreen", howTo);
        SetRef(flow, "_creditsScreen", credits); SetRef(flow, "_settingsScreen", settings);
        SetRef(flow, "_pauseScreen", pause); SetRef(flow, "_gameOverScreen", gameOver);
        SetRef(flow, "_levelCompleteScreen", levelDone); SetRef(flow, "_gameCompleteScreen", gameDone);
        var levelFlow = Object.FindFirstObjectByType<Game.Flow.LevelFlowController>(FindObjectsInactive.Include);
        SetRef(flow, "_levelFlowController", levelFlow);
        var hudCanvas = GameObject.Find("Canvas"); SetRef(flow, "_hudCanvas", hudCanvas != null ? hudCanvas.GetComponent<Canvas>() : null);
        var pb = GameObject.Find("Canvas/HUD/J_PauseButton"); SetRef(flow, "_hudPauseButton", pb != null ? pb.GetComponent<Button>() : null);
        SetRef(flow, "_levelTrashText", levelDone.transform.Find("Value_Trash").GetComponent<TMP_Text>());
        SetRef(flow, "_levelHealthText", levelDone.transform.Find("Value_Health").GetComponent<TMP_Text>());
        SetRef(flow, "_levelBonusText", levelDone.transform.Find("Value_Bonus").GetComponent<TMP_Text>());
        SetRef(flow, "_blurImage", levelDone.transform.Find("BlurredGame").GetComponent<RawImage>());
        SetRef(flow, "_fishBonus", Object.FindFirstObjectByType<FishBonusPopup>(FindObjectsInactive.Include));
        SetRef(flow, "_totalTrashText", gameDone.transform.Find("Value_Trash").GetComponent<TMP_Text>());
        SetRef(flow, "_totalHealthText", gameDone.transform.Find("Value_Health").GetComponent<TMP_Text>());
        SetRef(flow, "_totalPointsText", gameDone.transform.Find("Value_Points").GetComponent<TMP_Text>());
        if (levelFlow != null)
        {
            var so = new SerializedObject(levelFlow);
            var arr = so.FindProperty("_levelConfigs");
            SetInt(flow, "_totalLevels", arr != null && arr.arraySize > 0 ? arr.arraySize : 1);
            // El nivel arranca cuando la jugadora presiona Start (no al abrir la escena)
            SetField(levelFlow, "_autoStartOnStart", p => p.boolValue = false);
            // En la escena de Julian se arranca en el nivel 4 para probar el pulpo; aquí se juega desde el nivel 1
            SetField(levelFlow, "_debugStartLevel", p => p.intValue = 0);
        }

        foreach (var s in new[] { title, howTo, credits, settings, pause, gameOver, levelDone, gameDone })
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(s, $"{PrefabDir}/{s.name.Replace("J_", "")}.prefab", InteractionMode.AutomatedAction);
            s.SetActive(false);
        }
    }

    static GameObject NewScreen(string name, Transform parent)
    {
        var rt = NewRT(name, parent); Stretch(rt);
        var bg = NewRT("Background", rt); Stretch(bg);
        var img = bg.gameObject.AddComponent<Image>(); img.color = BgBlue; img.raycastTarget = true;
        return rt.gameObject;
    }

    // En vez del azul plano: se ve el juego congelado detrás, oscurecido con un viñeteado (más oscuro en los bordes)
    static void VignetteBackground(Transform screen)
    {
        var bg = screen.Find("Background").GetComponent<Image>();
        bg.sprite = S("menu_vignette");
        bg.color = Color.white;
    }

    static Image Pic(Transform p, string name, string sprite, Rect f) => Img(name, p, SCREEN, f, sprite, C, C);

    static Button RoundButton(Transform p, string name, string sprite, Rect f)
    {
        var img = Pic(p, name, sprite, f); img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        return b;
    }

    // Botón de burbuja de Eli: el dibujo trae 18px de margen para el brillo del hover
    static Button BubbleButton(Transform p, string name, int shape, string label, Rect f, float fontSize) =>
        BubbleButton(p, SCREEN, C, name, shape, label, f, fontSize);

    static Button BubbleButton(Transform p, Rect parentF, Vector2 anchor, string name, int shape, string label, Rect f, float fontSize)
    {
        float k = f.width / 720f, pad = 18f * k;
        var holder = NewRT(name, p); Place(holder, parentF, f, anchor, anchor);
        var img = Img("Bubble", holder, f, F(f.x - pad, f.y - pad, f.width + 2 * pad, f.height + 2 * pad), $"btn_bubble_{shape}_default", C, C);
        img.raycastTarget = true;
        var b = holder.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        var ss = b.spriteState; var hover = S($"btn_bubble_{shape}_hover");
        ss.highlightedSprite = hover; ss.pressedSprite = hover; ss.selectedSprite = hover; b.spriteState = ss;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        Txt("Label", holder, f, f, label, titan, matBlue, fontSize, TextAlignmentOptions.Center, C, C);
        return b;
    }

    static GameObject BuildTitle(Transform parent)
    {
        var s = NewScreen("J_Screen_Title", parent).transform;
        Pic(s, "TitlePlate", "title_plate_bg", F(243, 143, 1435, 242.4f));
        BubbleButton(s, "Button_Play", 3, "Play", F(600, 420, 720, 81), 46);
        BubbleButton(s, "Button_Settings", 1, "Settings", F(600, 529, 720, 84), 46);
        BubbleButton(s, "Button_Credits", 2, "Credits", F(600, 641, 720, 80), 46);
        BubbleButton(s, "Button_Quit", 3, "Quit", F(600, 750, 720, 81), 46);
        Pic(s, "Starfish", "title_starfish_big", F(169, 87, 225, 215));
        Txt("Text_Footer", s, SCREEN, F(806, 987, 310, 34), "Generation Final Project", fredoka, matFredoka, 28, TextAlignmentOptions.Center, C, C);
        TitleArt(s);
        VignetteBackground(s); // el arrecife vivo se ve detrás, oscurecido en los bordes
        return s.gameObject;
    }

    static GameObject BuildCredits(Transform parent)
    {
        var s = NewScreen("J_Screen_Credits", parent).transform;
        VignetteBackground(s);
        Pic(s, "Coral", "credits_coral", F(700, 40, 520, 245.3f));
        Pic(s, "Panel", "credits_panel", F(400, 231, 1120, 700.28f));
        var rows = new (string name, string role, float y)[]
        {
            ("Eli", "Narrative & UI Art", 337), ("Johanna", "UI Design & Programming, GDD", 428.2f), ("Julian", "Programming & VFX", 519.4f),
            ("Luis", "Level Design", 610.6f), ("Sergio", "Sound, PM & DevOps", 701.8f)
        };
        foreach (var r in rows)
        {
            var row = NewRT("Row_" + r.name, s); var fr = F(490, r.y, 940, 75.2f); Place(row, SCREEN, fr, C, C);
            Img("Bar", row, fr, fr, "credits_row", C, C);
            Txt("Name", row, fr, F(583, r.y + 12, 300, 50), r.name, titan, matBlue, 44, TextAlignmentOptions.MidlineLeft, C, C);
            Txt("Role", row, fr, F(777, r.y + 17, 500, 39), r.role, fredoka, matFredoka, 30, TextAlignmentOptions.MidlineRight, C, C);
        }
        Pic(s, "Plate_Credits", "credits_plate", F(713.14f, 173.29f, 493.71f, 125.3f));
        RoundButton(s, "Button_Close", "btn_close", F(1438, 249, 96, 87.27f));
        Txt("Text_Footer", s, SCREEN, F(728, 803, 465, 36), "Group 5 - Generation Final Project", fredoka, matFredoka, 30, TextAlignmentOptions.Center, C, C);
        return s.gameObject;
    }

    static GameObject BuildSettings(Transform parent)
    {
        var s = NewScreen("J_Screen_Settings", parent).transform;
        VignetteBackground(s);
        // Viñeteado debajo del azul: si Settings se abre desde la pausa, MenuFlow apaga el azul
        // y se ve el juego congelado oscurecido, igual que en la pausa
        var vig = NewRT("BackgroundVignette", s); Stretch(vig); vig.SetSiblingIndex(0);
        var vigImg = vig.gameObject.AddComponent<Image>(); vigImg.sprite = S("menu_vignette"); vigImg.raycastTarget = true;
        Pic(s, "Coral", "settings_coral", F(680, 224, 560, 206.1f));
        Pic(s, "Panel", "settings_panel", F(608, 389, 704, 460));
        Pic(s, "Plate_Settings", "settings_plate", F(718.73f, 332.43f, 482.53f, 122.42f));
        RoundButton(s, "Button_Close", "btn_close", F(1240, 407, 86, 78));
        Pic(s, "Icon_Music", "icon_music", F(855, 488, 64, 58.18f));
        Txt("Label_Music", s, SCREEN, F(933, 494, 132, 46), "MUSIC", titan, matBlue, 40, TextAlignmentOptions.MidlineLeft, C, C);
        Pic(s, "Icon_Sound", "icon_sound", F(757, 648, 64, 58.18f));
        Txt("Label_SoundEffects", s, SCREEN, F(835, 654, 340, 46), "SOUND EFFECTS", titan, matBlue, 40, TextAlignmentOptions.MidlineLeft, C, C);
        VolumeRow(s, "Row_Music", 0, 0.75f);
        VolumeRow(s, "Row_SoundEffects", 160, 0.5f);
        LanguageRow(s);
        RaiseSettings(s);
        return s.gameObject;
    }

    // Ajustes se veía muy abajo: todo sube para que el coral quede en esta altura (centro en y = 273)
    const float SettingsCoralY = 273f;
    static void RaiseSettings(Transform s)
    {
        var coral = s.Find("Coral") as RectTransform;
        if (coral == null) return;
        float dy = SettingsCoralY - coral.anchoredPosition.y;
        if (Mathf.Abs(dy) < 0.5f) return;
        foreach (Transform c in s)
        {
            if (c.name == "Background" || c.name == "BackgroundVignette") continue;
            var rt = (RectTransform)c;
            rt.anchoredPosition += new Vector2(0f, dy);
        }
    }

    [MenuItem("Tools/UI/Subir pantalla de ajustes")]
    public static void RaiseSettingsMenu()
    {
        string path = PrefabDir + "/Screen_Settings.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            RaiseSettings(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] Listo: la pantalla de ajustes quedó más arriba");
    }

    // Fila de idioma debajo del panel: English / Español (LanguageSelector cambia el idioma)
    static void LanguageRow(Transform s)
    {
        var row = NewRT("Row_Language", s); Stretch(row);
        Txt("Label_Language", row, SCREEN, F(760, 866, 400, 44), "LANGUAGE", titan, matBlue, 36, TextAlignmentOptions.Center, C, C);
        BubbleButton(row, "Button_English", 1, "English", F(630, 928, 310, 60), 30);
        BubbleButton(row, "Button_Spanish", 2, "Español", F(980, 928, 310, 60), 30);
        row.gameObject.AddComponent<LanguageSelector>();
    }

    static void VolumeRow(Transform s, string name, float dy, float value)
    {
        var row = NewRT(name, s); var fr = F(710, 552.18f + dy, 500, 55); Place(row, SCREEN, fr, C, C);
        Img("Button_Minus", row, fr, F(710, 552.18f + dy, 60.28f, 54.8f), "btn_minus", C, C).raycastTarget = true;
        row.Find("Button_Minus").gameObject.AddComponent<Button>();
        Img("Button_Plus", row, fr, F(1149.72f, 552.18f + dy, 60.28f, 54.8f), "btn_plus", C, C).raycastTarget = true;
        row.Find("Button_Plus").gameObject.AddComponent<Button>();

        var fs = F(782.69f, 557.42f + dy, 354.61f, 44.33f);
        var sl = NewRT("Slider", row); Place(sl, fr, fs, C, C);
        var slider = sl.gameObject.AddComponent<Slider>();
        var fa = NewRT("Fill Area", sl); var fFa = F(786.57f, 569.06f + dy, 347.2f, 21.05f); Place(fa, fs, fFa, C, C);
        var fillRt = NewRT("Fill", fa); fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(value, 1); fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        var fillImg = fillRt.gameObject.AddComponent<Image>(); fillImg.sprite = S("slider_fill"); fillImg.raycastTarget = false;
        Img("Glass", sl, fs, F(782.69f, 565.4f + dy, 354.61f, 28.37f), "slider_glass", C, C);
        var ha = NewRT("Handle Slide Area", sl); Place(ha, fs, F(786.57f, 557.42f + dy, 347.2f, 44.33f), C, C);
        var handle = NewRT("Handle", ha); handle.anchorMin = handle.anchorMax = new Vector2(value, 0.5f); handle.pivot = C; handle.anchoredPosition = Vector2.zero;
        // El Slider estira el handle a lo alto del área (44.33), por eso el alto va en negativo
        handle.anchorMin = new Vector2(value, 0); handle.anchorMax = new Vector2(value, 1); handle.sizeDelta = new Vector2(43.22f, 38.95f - 44.33f);
        var hImg = handle.gameObject.AddComponent<Image>(); hImg.sprite = S("slider_knob"); hImg.raycastTarget = true;
        slider.fillRect = fillRt; slider.handleRect = handle; slider.targetGraphic = hImg;
        slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0; slider.maxValue = 1; slider.value = value;
        var nav = slider.navigation; nav.mode = Navigation.Mode.None; slider.navigation = nav;
    }

    static GameObject BuildHowToPlay(Transform parent)
    {
        var s = NewScreen("J_Screen_HowToPlay", parent).transform;
        AddVignetteUnderBackground(s);
        Pic(s, "Coral", "htp_coral", F(720, 35, 480, 219.04f));
        Pic(s, "Panel", "htp_panel", F(333, 273, 1255, 688));
        Pic(s, "Plate_HowToPlay", "htp_plate", F(673.41f, 206.35f, 573.18f, 143.78f));
        Txt("Header_Goal", s, SCREEN, F(453, 365, 200, 35), "GOAL", titan, matBlue, 31, TextAlignmentOptions.MidlineLeft, C, C);
        Txt("Header_Controls", s, SCREEN, F(986.2f, 365, 250, 35), "CONTROLS", titan, matBlue, 31, TextAlignmentOptions.MidlineLeft, C, C);
        var rows = new (string t, string d)[]
        {
            ("Catch the trash", "Don't let falling trash hit the reef"), ("Clean the coral", "Spray the oil off the corals"),
            ("Stop the lionfish", "Catch them before they attack the coral"), ("Face the octopus", "Watch out for its ink! Spray to clean it"),
            ("Change tool", "Hold TAB, point at a tool and let go"), ("Use tool", "Aim with the mouse and left click"),
            ("Reload", "Press R or right click"), ("Look around", "Move the mouse to the screen edges")
        };
        var ys = new[] { 412.04f, 536.33f, 660.63f, 784.92f };
        for (int i = 0; i < 8; i++)
        {
            float x = i < 4 ? 453f : 986.2f, y = ys[i % 4];
            var row = NewRT("Row_" + (i + 1), s); var fr = F(x, y, 481.6f, 112.25f); Place(row, SCREEN, fr, C, C);
            Img("Bar", row, fr, fr, "htp_row_" + (i + 1), C, C);
            Txt("Title", row, fr, F(x + 117.2f, y + 28.9f, 340, 28), rows[i].t, titan, matBlue, 24.1f, TextAlignmentOptions.MidlineLeft, C, C);
            Txt("Description", row, fr, F(x + 117.2f, y + 58.5f, 350, 21), rows[i].d, fredoka, matFredoka, 17.7f, TextAlignmentOptions.MidlineLeft, C, C);
        }
        RoundButton(s, "Icon_Play", "icon_play", F(715, 985, 66, 60));
        BubbleButton(s, "Button_Start", 1, "Start", F(795, 991.1f, 410, 47.8f), 26);
        return s.gameObject;
    }

    // ---------------------------------------------------------------- Tutorial (nivel cero)
    const string TutorialPrefab = Root + "/UI/Resources/TutorialPanel.prefab";
    const string TutorialLevel = Root + "/Data/Level_00_Tutorial.asset";

    static void BuildTutorial()
    {
        // Nivel cero: sin amenazas automáticas y con tiempo de sobra (el tutorial pone cada cosa cuando toca)
        var level = AssetDatabase.LoadAssetAtPath<Game.Flow.LevelConfig>(TutorialLevel);
        if (level == null)
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Data")) AssetDatabase.CreateFolder(Root, "Data");
            level = ScriptableObject.CreateInstance<Game.Flow.LevelConfig>();
            AssetDatabase.CreateAsset(level, TutorialLevel);
        }
        SetFloat(level, "_durationSeconds", 99999f);
        SetFloat(level, "_maxHealth", 100f);
        foreach (var f in new[] { "_trashEnabled", "_cleaningEnabled", "_oilSpillsEnabled", "_fishEnabled", "_octopusEnabled" })
            SetField(level, f, p => p.boolValue = false);
        EditorUtility.SetDirty(level);

        var root = new GameObject("TutorialPanel", typeof(RectTransform));
        root.layer = LayerMask.NameToLayer("UI");
        try
        {
            Stretch((RectTransform)root.transform);
            var TC = new Vector2(0.5f, 1);

            // Pop-up arriba al centro (el tiempo se oculta mientras dura el tutorial).
            // Todo va anclado arriba a la izquierda: TutorialFlow ajusta el alto del panel al texto.
            var TL = new Vector2(0, 1);

            // Viñeta oscura (la misma de la pausa) para la bienvenida y el final
            var dim = NewRT("J_Dim", root.transform); Stretch(dim);
            var dimImg = dim.gameObject.AddComponent<Image>(); dimImg.sprite = S("menu_vignette"); dimImg.raycastTarget = false;
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>();
            dimGroup.alpha = 0f; dimGroup.blocksRaycasts = false; dimGroup.interactable = false;

            var fP = F(455, 150, 965, 288);
            var popup = NewRT("J_Popup", root.transform); Place(popup, SCREEN, fP, TC, C);
            var group = popup.gameObject.AddComponent<CanvasGroup>();

            var bg = Img("J_Bg", popup, fP, F(500, 150, 920, 120), "tut_panel", TL, TL);
            bg.type = Image.Type.Sliced; // el sprite trae bordes para estirarse sin deformar las esquinas

            // Salvavidas con el icono del paso (como el de la herramienta activa), centrado en el alto del panel
            var badge = NewRT("J_Badge", popup);
            badge.anchorMin = badge.anchorMax = TL; badge.pivot = C;
            badge.sizeDelta = new Vector2(160, 160); badge.anchoredPosition = new Vector2(95, -60);
            var fB = new Rect(0, 0, 160, 160);
            Img("J_Lifebuoy", badge, fB, F(0, 0, 160, 160), "hud_lifebuoy", C, C);
            Img("J_Disc", badge, fB, F(44, 44, 72, 72), "hud_wheel_disc", C, C).color = new Color(0.88f, 0.95f, 1f, 1f);
            var icon = Img("Icon", badge, fB, F(55, 55, 50, 50), "icon_trashbag", C, C);
            icon.preserveAspect = true;
            // Tecla del paso (TAB, R, MOUSE) en azul sobre el disco
            var keyRt = NewRT("Key", badge); Place(keyRt, fB, F(45, 63, 70, 34), C, C);
            var key = keyRt.gameObject.AddComponent<TextMeshProUGUI>();
            key.font = titan; key.fontSharedMaterial = titan.material; key.color = Hex("0B5E9C");
            key.text = "TAB"; key.alignment = TextAlignmentOptions.Center; key.raycastTarget = false;
            key.enableAutoSizing = true; key.fontSizeMin = 12; key.fontSizeMax = 24;
            key.textWrappingMode = TextWrappingModes.NoWrap;

            var title = Txt("Title", popup, fP, F(660, 166, 620, 46), "Collect the trash", titan, matBlue, 38, TextAlignmentOptions.MidlineLeft, TL, TL);
            var counter = Txt("Counter", popup, fP, F(1300, 168, 90, 40), "2/7", titan, matBlue, 26, TextAlignmentOptions.MidlineRight, TL, TL);
            var body = Txt("Body", popup, fP, F(660, 212, 730, 34), "Trash is falling! Point at it and click to pick it up.", fredoka, matFredoka, 26, TextAlignmentOptions.TopLeft, TL, TL);
            var hint = Txt("Hint", popup, fP, F(660, 252, 730, 30), "Can't find it? Check the radar.", fredoka, matFredoka, 22, TextAlignmentOptions.TopLeft, TL, TL);
            hint.color = Hex("FFE27A");
            // Cuerpo y pista bajan de línea (la copia del borde también)
            foreach (var t in new[] { body, hint })
            {
                t.textWrappingMode = TextWrappingModes.Normal;
                var stroke = popup.Find("J_Stroke_" + t.name);
                if (stroke != null) stroke.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;
            }
            var skip = BubbleButton(popup, fP, TL, "Button_Skip", 2, "Skip tutorial", F(1170, 280, 250, 44), 22);
            ((RectTransform)skip.transform).pivot = TL;
            ((RectTransform)skip.transform).anchoredPosition = new Vector2(715, -130);

            var flow = root.AddComponent<TutorialFlow>();
            SetRef(flow, "_tutorialLevel", level);
            SetRef(flow, "_trashFrom", AssetDatabase.LoadAssetAtPath<Game.Flow.LevelConfig>("Assets/Game/Data/Level_01.asset"));
            SetRef(flow, "_fishFrom", AssetDatabase.LoadAssetAtPath<Game.Flow.LevelConfig>("Assets/Game/Data/Level_03.asset"));
            SetRef(flow, "_popup", popup);
            SetRef(flow, "_group", group);
            SetRef(flow, "_panelBg", bg.rectTransform);
            SetRef(flow, "_badge", badge);
            SetRef(flow, "_dim", dimGroup);
            SetRef(flow, "_title", title);
            SetRef(flow, "_body", body);
            SetRef(flow, "_hint", hint);
            SetRef(flow, "_counter", counter);
            SetRef(flow, "_key", key);
            SetRef(flow, "_icon", icon);
            SetRef(flow, "_skipButton", skip);
            SetRef(flow, "_iconStar", S("title_starfish"));
            SetRef(flow, "_iconTrash", S("icon_trashbag"));
            SetRef(flow, "_iconSpray", S("icon_waterdrops"));
            SetRef(flow, "_iconFish", S("icon_lionfish"));

            PrefabUtility.SaveAsPrefabAsset(root, TutorialPrefab);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------------------------------------------------------------- Cómic de inicio
    const string ComicDir = Root + "/UI/Comic";
    const string ComicIntroPrefab = Root + "/UI/Resources/ComicIntroScreen.prefab";

    // Las viñetas son grandes: van comprimidas (las demás sprites de la UI van sin comprimir)
    static void PrepareComicSprites()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ComicDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }
    }

    static Sprite CS(string n)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{ComicDir}/{n}.png");
        if (s == null) Debug.LogWarning("[UI] Falta viñeta " + n);
        return s;
    }

    // Medidas de Figma: sección "Cómic de inicio", pantallas 31_Comic_01 a 35_Comic_05
    static void BuildComicIntro()
    {
        var root = new GameObject("ComicIntroScreen", typeof(RectTransform));
        root.layer = LayerMask.NameToLayer("UI");
        try
        {
            var s = (RectTransform)root.transform; Stretch(s);

            // De fondo el arrecife vivo del título con la viñeta de los menús
            var bg = NewRT("Background", s); Stretch(bg);
            var bgImg = bg.gameObject.AddComponent<Image>(); bgImg.sprite = S("menu_vignette"); bgImg.raycastTarget = true;

            // Viñeta con marco azul; los globos van dentro del grupo para moverse con ella
            var panelGroup = Group("J_PanelGroup", s);
            var border = Pic(panelGroup, "Comic_Border", "tut_panel", F(310, 40, 1300, 739));
            border.type = Image.Type.Sliced;
            var panel = Pic(panelGroup, "Comic_Image", null, F(328, 54, 1264, 711));
            panel.sprite = CS("comic_1");
            panel.raycastTarget = true;
            var panelClick = panel.gameObject.AddComponent<Button>();
            panelClick.transition = Selectable.Transition.None;
            var nav = panelClick.navigation; nav.mode = Navigation.Mode.None; panelClick.navigation = nav;

            var bubbles = new GameObject[5];
            var ring = NewRT("Bubble_Ring", panelGroup); Place(ring, SCREEN, F(725, 72, 420, 320), C, C);
            var ringImg = Img("Image", ring, F(725, 72, 420, 320), F(725, 72, 420, 320), null, C, C);
            ringImg.sprite = CS("comic_bubble_ring"); ringImg.preserveAspect = true;
            Txt("Text", ring, F(725, 72, 420, 320), F(835, 166, 200, 120), "RING!\nRING!", titan, matBlue, 44, TextAlignmentOptions.Center, C, C);
            bubbles[1] = ring.gameObject;

            var diver = NewRT("Bubble_Diver", panelGroup); Place(diver, SCREEN, F(1074, 241, 389, 268), C, C);
            var diverImg = Img("Image", diver, F(1074, 241, 389, 268), F(1074, 241, 389, 268), null, C, C);
            diverImg.sprite = CS("comic_bubble_diver"); diverImg.preserveAspect = true;
            Txt("Text", diver, F(1074, 241, 389, 268), F(1168, 303, 200, 100), "Time to\ndive in!", titan, matBlue, 40, TextAlignmentOptions.Center, C, C);
            bubbles[4] = diver.gameObject;

            // Narración en la placa azul
            var plate = Pic(s, "Caption_Plate", "tut_panel", F(310, 805, 1300, 130));
            plate.type = Image.Type.Sliced;
            var caption = Txt("Caption", s, SCREEN, F(360, 815, 1200, 110), "In the Colombian Caribbean lives an old diver who has protected the reef all his life.", fredoka, matFredoka, 36, TextAlignmentOptions.Center, C, C);
            caption.textWrappingMode = TextWrappingModes.Normal;
            var capStroke = s.Find("J_Stroke_Caption");
            if (capStroke != null) capStroke.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;

            // Saltar (arriba a la derecha, como "Skip tutorial")
            var skip = NewRT("Button_Skip", s); Place(skip, SCREEN, F(1700, 40, 130, 48), C, C);
            var skipImg = skip.gameObject.AddComponent<Image>(); skipImg.color = new Color(1, 1, 1, 0); skipImg.raycastTarget = true;
            var skipBtn = skip.gameObject.AddComponent<Button>(); skipBtn.targetGraphic = skipImg;
            var skipNav = skipBtn.navigation; skipNav.mode = Navigation.Mode.None; skipBtn.navigation = skipNav;
            Txt("Label", skip, F(1700, 40, 130, 48), F(1700, 40, 130, 48), "Skip ›", titan, matBlue, 28, TextAlignmentOptions.MidlineRight, C, C);

            // Puntos de avance
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var dots = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                float cx = 960f - 2f * 34f + i * 34f;
                var d = Pic(s, "Dot_" + (i + 1), null, F(cx - 10f, 975f, 20f, 20f));
                d.sprite = knob;
                dots[i] = d;
            }

            // Siguiente (en la última dice "Let's dive!")
            var nextIcon = RoundButton(s, "Icon_Play", "icon_play", F(1254, 952.3f, 72, 65.5f));
            var nextButton = BubbleButton(s, "Button_Next", 1, "Next", F(1340, 957.6f, 470, 54.8f), 30);

            var comic = root.AddComponent<ComicIntro>();
            SetRefArray(comic, "_panels", new Object[] { CS("comic_1"), CS("comic_2"), CS("comic_3"), CS("comic_4"), CS("comic_5") });
            SetRefArray(comic, "_bubbles", bubbles);
            SetRef(comic, "_panelGroup", panelGroup);
            SetRef(comic, "_panel", panel);
            SetRef(comic, "_caption", caption);
            SetRefArray(comic, "_dots", dots);
            SetRef(comic, "_nextButton", nextButton);
            SetRef(comic, "_nextIcon", nextIcon);
            SetRef(comic, "_skipButton", skipBtn);
            SetRef(comic, "_panelClick", panelClick);

            PrefabUtility.SaveAsPrefabAsset(root, ComicIntroPrefab);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------------------------------------------------------------- Inicio de nivel
    const string LevelIntroPrefab = Root + "/UI/Resources/LevelIntroScreen.prefab";

    static void BuildLevelIntro()
    {
        var root = new GameObject("LevelIntroScreen", typeof(RectTransform));
        root.layer = LayerMask.NameToLayer("UI");
        try
        {
            var s = (RectTransform)root.transform; Stretch(s);
            var TL = new Vector2(0, 1);

            // De fondo el juego quieto con la viñeta de la pausa
            var bg = NewRT("Background", s); Stretch(bg);
            var bgImg = bg.gameObject.AddComponent<Image>(); bgImg.sprite = S("menu_vignette"); bgImg.raycastTarget = true;

            // Placa "LEVEL N" (Matcha, como las demás placas)
            var plateGroup = Group("J_PlateGroup", s);
            var plate = Pic(plateGroup, "Plate_Level", "level_plate_1", F(640, 210, 640, 160.6f));
            plate.preserveAspect = true;

            // Tarjeta: salvavidas con el icono, qué pasa, qué hacer y cuánto dura
            var cardGroup = Group("J_CardGroup", s);
            var panel = Pic(cardGroup, "Panel", "tut_panel", F(500, 400, 920, 360));
            panel.type = Image.Type.Sliced;
            Pic(cardGroup, "J_Lifebuoy", "hud_lifebuoy", F(550, 460, 240, 240));
            Pic(cardGroup, "J_Disc", "hud_wheel_disc", F(616, 526, 108, 108)).color = new Color(0.88f, 0.95f, 1f, 1f);
            var icon = Pic(cardGroup, "Icon", "icon_waterdrops", F(622, 532, 96, 96));
            icon.preserveAspect = true;
            var headline = Txt("Headline", cardGroup, SCREEN, F(830, 470, 540, 58), "Oil is falling on the corals!", titan, matBlue, 44, TextAlignmentOptions.TopLeft, TL, TL);
            var description = Txt("Description", cardGroup, SCREEN, F(830, 540, 540, 40), "Clean them with the Spray before they get too dirty.", fredoka, matFredoka, 30, TextAlignmentOptions.TopLeft, TL, TL);
            foreach (var t in new[] { headline, description })
            {
                t.textWrappingMode = TextWrappingModes.Normal;
                var stroke = cardGroup.Find("J_Stroke_" + t.name);
                if (stroke != null) stroke.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;
            }
            var clock = Img("Clock", cardGroup, SCREEN, F(830, 640, 44, 44), "icon_clock", TL, TL);
            clock.preserveAspect = true;
            var time = Txt("Time", cardGroup, SCREEN, F(886, 640, 480, 44), "Protect the reef for 1:00", titan, matBlue, 30, TextAlignmentOptions.MidlineLeft, TL, TL);
            time.color = Hex("FFE27A");

            // Botón para empezar
            var goGroup = Group("J_GoGroup", s);
            var goIcon = RoundButton(goGroup, "Icon_Play", "icon_play", F(682, 830, 72, 65.5f));
            var goButton = BubbleButton(goGroup, "Button_Go", 1, "Let's go!", F(768, 835.3f, 470, 54.8f), 30);

            var intro = root.AddComponent<LevelIntro>();
            SetRefArray(intro, "_icons", new Object[] { S("icon_trashbag"), S("icon_waterdrops"), S("icon_lionfish"), S("icon_alert") });
            SetRefArray(intro, "_platesEnglish", new Object[] { S("level_plate_1"), S("level_plate_2"), S("level_plate_3"), S("level_plate_4") });
            SetRefArray(intro, "_platesSpanish", new Object[] { S("nivel_plate_1"), S("nivel_plate_2"), S("nivel_plate_3"), S("nivel_plate_4") });
            SetRef(intro, "_plateGroup", plateGroup);
            SetRef(intro, "_cardGroup", cardGroup);
            SetRef(intro, "_goGroup", goGroup);
            SetRef(intro, "_plate", plate);
            SetRef(intro, "_icon", icon);
            SetRef(intro, "_headline", headline);
            SetRef(intro, "_description", description);
            SetRef(intro, "_clock", clock.rectTransform);
            SetRef(intro, "_time", time);
            SetRef(intro, "_goButton", goButton);
            SetRef(intro, "_goIcon", goIcon);
            SetRef(intro, "_bubble", S("fx_bubble"));

            PrefabUtility.SaveAsPrefabAsset(root, LevelIntroPrefab);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Contenedor a pantalla completa con CanvasGroup (para animarlo entero)
    static RectTransform Group(string name, Transform parent)
    {
        var rt = NewRT(name, parent); Stretch(rt);
        var cg = rt.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = true;
        return rt;
    }

    static GameObject BuildGameOver(Transform parent)
    {
        var s = NewScreen("J_Screen_GameOver", parent).transform;
        VignetteBackground(s);
        Pic(s, "Coral", "go_coral", F(680, 249, 560, 205.7f));
        Pic(s, "Panel", "pause_panel", F(608, 414, 704, 406));
        Pic(s, "Plate_GameOver", "go_plate", F(673, 347.25f, 574, 145.15f));
        Txt("Text_Message", s, SCREEN, F(715, 520, 490, 46), "The reef ran out of health", fredoka, matFredoka, 38, TextAlignmentOptions.Center, C, C);
        RoundButton(s, "Icon_Restart", "icon_restart", F(715, 596, 66, 60));
        BubbleButton(s, "Button_Retry", 1, "Retry", F(795, 602.1f, 410, 47.8f), 26);
        RoundButton(s, "Icon_Menu", "icon_menu", F(715, 678, 66, 60));
        BubbleButton(s, "Button_MainMenu", 3, "Main Menu", F(795, 684.8f, 410, 46.4f), 26);
        return s.gameObject;
    }

    static GameObject BuildLevelComplete(Transform parent)
    {
        var s = NewScreen("J_Screen_LevelComplete", parent).transform;
        // Fondo: foto del juego congelada y desenfocada (la pone MenuFlow al ganar)
        // y encima un velo azul suave para que el panel resalte. Si no hay foto se ve el azul plano.
        var blur = NewRT("BlurredGame", s); Stretch(blur);
        var blurRaw = blur.gameObject.AddComponent<RawImage>(); blurRaw.raycastTarget = false; blurRaw.enabled = false;
        var tint = NewRT("Tint", s); Stretch(tint);
        var tintImg = tint.gameObject.AddComponent<Image>(); tintImg.raycastTarget = false;
        tintImg.color = new Color(BgBlue.r, BgBlue.g, BgBlue.b, 0.35f);
        // Aquí se ve el personaje que graba la Victory Camera de Julian (RT_Diver)
        // El recuadro llega hasta arriba de la pantalla para que el buzo no se corte cuando salta
        var ch = NewRT("Character", s); Place(ch, SCREEN, F(94.2f, -19.7f, 943.9f, 1078.7f), C, C);
        var raw = ch.gameObject.AddComponent<RawImage>(); raw.raycastTarget = false;
        raw.uvRect = new Rect(0.08f, 0.12f, 0.77f, 0.88f); // acerca al buzo para que se vea más grande
        raw.texture = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/Game/Renders/RT_Diver.renderTexture");
        // Columna derecha subida 26 px para que quede el mismo espacio arriba y abajo
        const float up = 26f;
        Pic(s, "Coral", "lc_coral", F(1210, 82 - up, 500, 282.9f));
        Pic(s, "Panel", "lc_panel", F(1080, 313 - up, 760, 648));
        Pic(s, "Plate_LevelComplete", "lc_plate", F(1134.31f, 236.58f - up, 651.38f, 160.21f));
        var stats = new (string img, string label, string value, string valueName, float y)[]
        {
            ("lc_stat_trash", "Trash Collected", "50/50", "Value_Trash", 423), ("lc_stat_health", "Health Lost", "10%", "Value_Health", 584.14f),
            ("lc_stat_bonus", "Bonus Points", "+500", "Value_Bonus", 745.28f)
        };
        foreach (var st in stats)
        {
            float y = st.y - up;
            Pic(s, "Stat_" + st.valueName.Replace("Value_", ""), st.img, F(1160, y, 600, 139.85f));
            Txt("Label_" + st.valueName.Replace("Value_", ""), s, SCREEN, F(1307.1f, y + 24.2f, 380, 33), st.label, titan, matBlue, 29, TextAlignmentOptions.MidlineLeft, C, C);
            Txt(st.valueName, s, SCREEN, F(1307.1f, y + 61.1f, 380, 51), st.value, titan, matBlue, 42, TextAlignmentOptions.MidlineLeft, C, C);
        }
        RoundButton(s, "Icon_Play", "icon_play", F(1182, 989 - up, 72, 65.5f));
        BubbleButton(s, "Button_NextLevel", 1, "Next Level", F(1268, 994.3f - up, 470, 54.8f), 30);
        return s.gameObject;
    }

    static GameObject BuildGameComplete(Transform parent)
    {
        var s = NewScreen("J_Screen_GameComplete", parent).transform;
        VignetteBackground(s);
        Pic(s, "Panel", "gc_panel", F(560, 266, 800, 679));
        Pic(s, "Plate_ReefSaved", "gc_plate", F(652.73f, 194.18f, 614.55f, 154.39f));
        var stats = new (string img, string label, string value, string valueName, float y)[]
        {
            ("gc_stat_trash", "Total Trash", "120/150", "Value_Trash", 376), ("gc_stat_health", "Reef Health", "85%", "Value_Health", 547.88f),
            ("gc_stat_points", "Total Points", "1500", "Value_Points", 719.76f)
        };
        foreach (var st in stats)
        {
            Pic(s, "Stat_" + st.valueName.Replace("Value_", ""), st.img, F(640, st.y, 640, 149.17f));
            Txt("Label_" + st.valueName.Replace("Value_", ""), s, SCREEN, F(796.9f, st.y + 25.8f, 400, 35), st.label, titan, matBlue, 31, TextAlignmentOptions.MidlineLeft, C, C);
            Txt(st.valueName, s, SCREEN, F(796.9f, st.y + 64.9f, 400, 54), st.value, titan, matBlue, 45, TextAlignmentOptions.MidlineLeft, C, C);
        }
        RoundButton(s, "Icon_Menu", "icon_menu", F(682, 973, 72, 65.5f));
        BubbleButton(s, "Button_MainMenu", 3, "Main Menu", F(768, 979.1f, 470, 53.2f), 30);
        Star(s, "Star_Left", 819.9f, 163.9f, 118, 112.7f, 14);
        Star(s, "Star_Center", 960, 134.6f, 150, 143.2f, 0);
        Star(s, "Star_Right", 1093.9f, 173.9f, 118, 112.7f, -14);
        return s.gameObject;
    }

    static void Star(Transform s, string name, float cx, float cy, float w, float h, float rot)
    {
        var rt = NewRT(name, s); rt.anchorMin = rt.anchorMax = C; rt.pivot = C;
        rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(cx - 960f, 540f - cy); rt.localRotation = Quaternion.Euler(0, 0, rot);
        var img = rt.gameObject.AddComponent<Image>(); img.sprite = S("gc_star"); img.raycastTarget = false;
    }

    static GameObject BuildPause(Transform parent)
    {
        var s = NewScreen("J_Screen_Pause", parent).transform;
        VignetteBackground(s);
        Pic(s, "Coral", "pause_coral", F(680, 241, 560, 221.9f));
        Pic(s, "Panel", "pause_panel", F(608, 419, 704, 487));
        Pic(s, "Plate_Pause", "pause_plate", F(718.29f, 362.32f, 483.43f, 123.03f));
        RoundButton(s, "Icon_Play", "icon_play", F(715, 518, 66, 60));
        BubbleButton(s, "Button_Resume", 1, "Resume", F(795, 524, 410, 48), 26);
        RoundButton(s, "Icon_HowToPlay", "icon_help", F(715, 600, 66, 60));
        BubbleButton(s, "Button_HowToPlay", 3, "How to Play", F(795, 607, 410, 46), 26);
        RoundButton(s, "Icon_Settings", "icon_settings", F(715, 682, 66, 60));
        BubbleButton(s, "Button_Settings", 2, "Settings", F(795, 689, 410, 46), 26);
        RoundButton(s, "Icon_Menu", "icon_menu", F(715, 764, 66, 60));
        BubbleButton(s, "Button_MainMenu", 3, "Main Menu", F(795, 771, 410, 46), 26);
        RoundButton(s, "Button_Close", "btn_close", F(1240, 437, 86, 78));
        return s.gameObject;
    }
}
#endif
