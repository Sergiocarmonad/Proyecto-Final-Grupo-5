using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Monta el pulpo nuevo (Assets/Art/Octopus) en el prefab del pulpo, con su animacion de nado en bucle.
// Se puede correr las veces que haga falta: deja el material, el controlador y el modelo al dia.
public static class OctopusSetup
{
    const string Dir = "Assets/Art/Octopus";
    const string FbxPath = Dir + "/Octopus.fbx";
    const string TexPath = Dir + "/Octopus_Texture.png";
    const string MatPath = Dir + "/Octopus_Mat.mat";
    const string CtrlPath = Dir + "/Octopus_Swim.controller";
    const string PrefabPath = "Assets/Prefabs/Octopus.prefab";
    const string ModelName = "Octopus_Model";
    // tamano del modelo dentro del prefab (el prefab ya tiene escala 2): 2 = unos 4 m de alto
    const float ModelScale = 2f;
    // espacio minimo entre la punta mas baja de los tentaculos y la arena, en metros
    const float FloorMargin = 0.15f;

    [MenuItem("Tools/Arte/Montar pulpo nuevo")]
    public static void Setup()
    {
        // material con la misma base que el del pez leon (URP Lit), con la textura del pulpo
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            var lion = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Lionfish/Lionfish_Mat.mat");
            mat = lion != null ? new Material(lion) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = "Octopus_Mat";
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(mat);

        // importacion del modelo: animacion generica sin avatar (como el pez leon), clip "Swim" en bucle
        var imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        imp.importAnimation = true;
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = "Swim";
            c.loopTime = true;
        }
        imp.clipAnimations = clips;
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Octopus_Mat"), mat);
        imp.SaveAndReimport();

        // controlador con un solo estado que repite el nado
        var clip = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
        if (ctrl == null)
        {
            ctrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(CtrlPath, clip);
        }
        else
        {
            foreach (var st in ctrl.layers[0].stateMachine.states) st.state.motion = clip;
            EditorUtility.SetDirty(ctrl);
        }

        // prefab del pulpo: el modelo anterior queda apagado (no se borra) y entra el nuevo
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var old = root.transform.Find("ENEMYOCTUPUS");
            if (old != null) old.gameObject.SetActive(false);
            var prev = root.transform.Find(ModelName);
            if (prev != null) Object.DestroyImmediate(prev.gameObject);

            var src = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            model.name = ModelName;
            // el pulpo nada subiendo y bajando; el modelo se sube para que en su punto mas bajo
            // (y con los tentaculos estirados por la animacion) no se meta en la arena
            float rootScale = root.transform.localScale.y;
            MeasureModel(src, clip, out float minY, out float radius);
            ReadMovement(root, out Vector3 spawn, out Vector2 amp);
            float footprint = radius * ModelScale * rootScale;
            float ground = FloorHeight(spawn, amp, footprint, out int hits);
            float lowestRootY = spawn.y - amp.y;
            float yOff = (ground + FloorMargin - lowestRootY) / rootScale - minY * ModelScale;
            Debug.Log($"[Arte] Pulpo: punto mas bajo del modelo {minY:F3}, radio {radius:F3}, arena mas alta {ground:F2} m ({hits} rayos), " +
                      $"centro entre {lowestRootY:F2} y {spawn.y + amp.y:F2} m, puntas a {lowestRootY + rootScale * (yOff + minY * ModelScale):F2} m en el punto mas bajo");
            model.transform.localPosition = new Vector3(0f, yOff, 0f);
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * ModelScale;
            // la caja de choque crece con el modelo para que el arpon le pegue donde se ve el cuerpo
            var box = root.GetComponent<BoxCollider>();
            if (box != null)
            {
                box.center = new Vector3(0f, yOff + 0.0685f * ModelScale, 0f);
                box.size = new Vector3(0.7f, 1.05f, 0.6f) * ModelScale;
            }
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.layer;

            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Arte] Listo: pulpo nuevo montado en " + PrefabPath);
    }

    // recorre la animacion de nado y guarda el punto mas bajo y el radio del modelo (a escala 1)
    static void MeasureModel(GameObject src, AnimationClip clip, out float minY, out float radius)
    {
        minY = -0.48f;
        radius = 0.49f;
        // se mide en una escena aparte para no tocar la escena abierta
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, scene);
        try
        {
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null) return;
            var baked = new Mesh();
            float low = float.MaxValue, far = 0f;
            const int Steps = 45;
            for (int i = 0; i <= Steps; i++)
            {
                clip.SampleAnimation(go, clip.length * i / Steps);
                smr.BakeMesh(baked, true);
                var tr = smr.transform;
                foreach (var v in baked.vertices)
                {
                    Vector3 w = tr.position + tr.rotation * v;
                    low = Mathf.Min(low, w.y);
                    far = Mathf.Max(far, new Vector2(w.x, w.z).magnitude);
                }
            }
            Object.DestroyImmediate(baked);
            // si la medida sale rara se quedan los valores medidos en Blender
            if (low < -0.2f && low > -1f) minY = low;
            if (far > 0.2f && far < 1f) radius = far;
        }
        finally
        {
            Object.DestroyImmediate(go);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    // lee donde aparece el pulpo y cuanto se mueve, del OctopusConfig que usa el prefab
    static void ReadMovement(GameObject root, out Vector3 spawn, out Vector2 amp)
    {
        spawn = new Vector3(0f, 2f, -8f);
        amp = new Vector2(3f, 0.75f);
        foreach (var mb in root.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            var cfgProp = new SerializedObject(mb).FindProperty("_octopusConfig");
            if (cfgProp == null || cfgProp.objectReferenceValue == null) continue;
            var cfg = new SerializedObject(cfgProp.objectReferenceValue);
            var sp = cfg.FindProperty("_spawnPosition");
            var am = cfg.FindProperty("_zoneMoveAmplitude");
            if (sp != null) spawn = sp.vector3Value;
            if (am != null) amp = new Vector2(Mathf.Max(0f, am.vector2Value.x), Mathf.Max(0f, am.vector2Value.y));
            return;
        }
    }

    // altura mas alta de la arena (capa Floor) en toda la zona por donde se mueve el pulpo, en la escena abierta
    static float FloorHeight(Vector3 spawn, Vector2 amp, float footprint, out int hits)
    {
        hits = 0;
        int mask = LayerMask.GetMask("Floor");
        if (mask == 0) return 0f;
        Physics.SyncTransforms();
        float best = float.NegativeInfinity;
        float xr = amp.x + footprint, zr = footprint;
        for (float x = -xr; x <= xr + 0.001f; x += 0.25f)
        {
            for (float z = -zr; z <= zr + 0.001f; z += 0.25f)
            {
                var from = new Vector3(spawn.x + x, spawn.y + 30f, spawn.z + z);
                if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 80f, mask, QueryTriggerInteraction.Ignore))
                {
                    hits++;
                    best = Mathf.Max(best, hit.point.y);
                }
            }
        }
        if (hits == 0)
        {
            Debug.LogWarning("[Arte] Pulpo: no encontre la arena (abre la escena develop); se toma el suelo en 0");
            return 0f;
        }
        return best;
    }
}
