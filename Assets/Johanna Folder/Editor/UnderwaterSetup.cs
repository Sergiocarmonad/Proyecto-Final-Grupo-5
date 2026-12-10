using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Monta el ambiente bajo el agua en la escena abierta: color de agua (Volume aparte), plancton flotando
// y rayos de luz desde la superficie. Ademas refuerza un poco las causticas que ya estaban.
// Todo queda dentro del objeto "Ambient_Underwater": apagandolo se ve como estaba antes.
// Se puede correr las veces que haga falta.
public static class UnderwaterSetup
{
    const string Dir = "Assets/Art/Ambiente";
    const string DotTex = Dir + "/Plankton_Dot.png";
    const string RayTex = Dir + "/Light_Ray.png";
    const string PlanktonMat = Dir + "/Plankton_Mat.mat";
    const string RayMat = Dir + "/Light_Ray_Mat.mat";
    const string ProfilePath = Dir + "/Underwater_Profile.asset";
    const string PrefabPath = "Assets/Prefabs/Ambient_Underwater.prefab";
    const string CausticsMat = "Assets/Shader Graph/Caustics Effect.mat";
    const string RootName = "Ambient_Underwater";

    [MenuItem("Tools/Arte/Montar ambiente bajo el agua")]
    public static void Setup()
    {
        ImportTexture(DotTex);
        ImportTexture(RayTex);
        var plankton = ParticleMaterial(PlanktonMat, DotTex, false, new Color(0.85f, 1f, 0.97f, 0.75f));
        var rays = ParticleMaterial(RayMat, RayTex, true, new Color(0.6f, 0.95f, 0.9f, 0.22f));
        var profile = Profile();
        ReinforceCaustics();

        Vector3 center = PlayerCenter();
        var root = new GameObject(RootName);
        try
        {
            var vol = new GameObject("Volume_Underwater");
            vol.transform.SetParent(root.transform, false);
            var volume = vol.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 1f;
            volume.sharedProfile = profile;

            Plankton(root.transform, "Plankton", plankton, new Vector3(36f, 9f, 36f), 4.5f, 75f, 900,
                     new Vector2(0.03f, 0.09f), new Vector2(0.55f, 0.85f), 0.02f);
            Plankton(root.transform, "Plankton_Cerca", plankton, new Vector3(9f, 4f, 9f), center.y, 6f, 80,
                     new Vector2(0.06f, 0.14f), new Vector2(0.2f, 0.4f), 0.035f);
            Rays(root.transform, rays);
            var floatGo = new GameObject("CameraFloat");
            floatGo.transform.SetParent(root.transform, false);
            floatGo.AddComponent<CameraFloat>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            root = null;

            var scene = EditorSceneManager.GetActiveScene();
            foreach (var go in scene.GetRootGameObjects().Where(o => o.name == RootName).ToList())
            {
                Object.DestroyImmediate(go);
            }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            inst.transform.position = new Vector3(center.x, 0f, center.z);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (root != null) Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Arte] Listo: ambiente bajo el agua (apaga Ambient_Underwater en la escena para ver el antes)");
    }

    static Vector3 PlayerCenter()
    {
        var cam = GameObject.Find("Main Camera");
        if (cam == null && Camera.main != null) cam = Camera.main.gameObject;
        return cam != null ? cam.transform.position : new Vector3(0f, 2f, 0f);
    }

    static void ImportTexture(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning("[Arte] Falta " + path); return; }
        ti.textureType = TextureImporterType.Default;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = true;
        ti.SaveAndReimport();
    }

    // material de particulas de URP, sin luz, transparente (suave) o aditivo (brilla), visible por los dos lados
    static Material ParticleMaterial(string path, string texPath, bool additive, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", additive ? 2f : 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetOverrideTag("RenderType", "Transparent");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // color bajo el agua: el rojo se pierde, todo tira a azul verdoso y las sombras se van a azul profundo.
    // Solo cambia lo que hace falta; lo demas (bloom, tonemapping) sigue saliendo del Global Volume del equipo.
    static VolumeProfile Profile()
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
        }

        var wb = Get<WhiteBalance>(profile);
        wb.temperature.Override(-14f);
        wb.tint.Override(-5f);

        var ca = Get<ColorAdjustments>(profile);
        ca.postExposure.Override(0.15f);
        ca.contrast.Override(4f);
        ca.colorFilter.Override(new Color(0.84f, 0.97f, 1f));
        ca.saturation.Override(-5f);

        var smh = Get<ShadowsMidtonesHighlights>(profile);
        smh.shadows.Override(new Vector4(0.9f, 1f, 1.05f, 0f));
        smh.midtones.Override(new Vector4(0.96f, 1f, 1.02f, 0f));

        var vig = Get<Vignette>(profile);
        vig.color.Override(new Color(0.01f, 0.12f, 0.16f));
        vig.intensity.Override(0.28f);
        vig.smoothness.Override(0.45f);

        EditorUtility.SetDirty(profile);
        return profile;
    }

    static T Get<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet(out T existing)) return existing;
        var c = profile.Add<T>(false);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }

    // las causticas de Julian quedan igual, solo un poco mas visibles
    static void ReinforceCaustics()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(CausticsMat);
        if (mat == null) { Debug.LogWarning("[Arte] No encontre " + CausticsMat); return; }
        if (mat.HasProperty("_Alpha"))
        {
            float before = mat.GetFloat("_Alpha");
            mat.SetFloat("_Alpha", 0.72f);
            Debug.Log($"[Arte] Causticas: opacidad de {before:F2} a 0.72");
        }
        EditorUtility.SetDirty(mat);
    }

    // particulas que flotan despacio en el agua, alrededor del jugador
    static void Plankton(Transform parent, string name, Material mat, Vector3 box, float centerY, float rate, int max,
                         Vector2 size, Vector2 alpha, float maxScreenSize)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 10f;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, alpha.x), new Color(0.9f, 1f, 1f, alpha.y));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = max;
        main.playOnAwake = true;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        shape.position = new Vector3(0f, centerY, 0f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.05f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.12f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.05f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.maxParticleSize = maxScreenSize;
    }

    // unos pocos rayos suaves alrededor del jugador, lejos de la zona de juego
    static void Rays(Transform parent, Material mat)
    {
        var holder = new GameObject("LightRays");
        holder.transform.SetParent(parent, false);
        holder.AddComponent<LightRays>();
        // angulo (90 = al frente), distancia, ancho
        var list = new[]
        {
            new Vector3(70f, 16f, 4f), new Vector3(110f, 21f, 5f), new Vector3(150f, 14f, 3f),
            new Vector3(215f, 19f, 4.5f), new Vector3(275f, 15f, 3.5f), new Vector3(330f, 22f, 5f),
            new Vector3(20f, 18f, 3.5f),
        };
        const float height = 18f;
        for (int i = 0; i < list.Length; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Ray_" + i;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(holder.transform, false);
            float a = list[i].x * Mathf.Deg2Rad;
            q.transform.localPosition = new Vector3(Mathf.Cos(a) * list[i].y, height * 0.5f - 1f, Mathf.Sin(a) * list[i].y);
            q.transform.localScale = new Vector3(list[i].z, height, 1f);
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
