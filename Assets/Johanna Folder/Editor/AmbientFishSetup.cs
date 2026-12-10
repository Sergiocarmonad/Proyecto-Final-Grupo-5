using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Monta los peces de ambiente (pez sargento) y los pone en la escena abierta.
// Se puede correr las veces que haga falta: deja el material, los prefabs y la escena al dia.
public static class AmbientFishSetup
{
    const string Dir = "Assets/Art/Sargento";
    const string FbxPath = Dir + "/Sargento.fbx";
    const string TexPath = Dir + "/Sargento_Texture.png";
    const string MatPath = Dir + "/Sargento_Mat.mat";
    const string CtrlPath = Dir + "/Sargento_Swim.controller";
    const string FishPrefabPath = Dir + "/Sargento_Fish.prefab";
    const string GroupPrefabPath = "Assets/Prefabs/Ambient_Fish.prefab";
    const string RootName = "Ambient_Fish";

    // grupos: nombre, peces, angulo, arco, distancia, vaiven, altura, vaiven altura, velocidad, horario, tamano del grupo, escala, semilla, es de fondo
    struct Group
    {
        public string Name; public int Count; public float Angle, Arc, Radius, Swing, Height, HeightSwing, Speed;
        public bool Clockwise; public Vector3 Spread; public float Scale; public int Seed; public bool Background;
    }

    static readonly Group[] Groups =
    {
        new Group { Name = "Cardumen_Frente", Count = 16, Angle = 90f, Arc = 45f, Radius = 21f, Swing = 2.5f, Height = 3f, HeightSwing = 0.8f,
                    Speed = 1.5f, Clockwise = false, Spread = new Vector3(3.4f, 1.3f, 4.6f), Scale = 0.75f, Seed = 11, Background = true },
        new Group { Name = "Cardumen_Atras", Count = 12, Angle = 235f, Arc = 40f, Radius = 23f, Swing = 2.5f, Height = 4.2f, HeightSwing = 1f,
                    Speed = 1.3f, Clockwise = true, Spread = new Vector3(3f, 1.2f, 4f), Scale = 0.75f, Seed = 23, Background = true },
        new Group { Name = "Pez_Suelto_1", Count = 1, Angle = 150f, Arc = 180f, Radius = 13f, Swing = 1.5f, Height = 2.8f, HeightSwing = 0.6f,
                    Speed = 1.1f, Clockwise = false, Spread = Vector3.zero, Scale = 0.6f, Seed = 5, Background = false },
        new Group { Name = "Peces_Sueltos_2", Count = 2, Angle = 20f, Arc = 55f, Radius = 14.5f, Swing = 2f, Height = 3.5f, HeightSwing = 0.7f,
                    Speed = 1.2f, Clockwise = true, Spread = new Vector3(1.1f, 0.5f, 1.4f), Scale = 0.6f, Seed = 7, Background = false },
        new Group { Name = "Pez_Suelto_3", Count = 1, Angle = 300f, Arc = 180f, Radius = 15.5f, Swing = 2f, Height = 2.4f, HeightSwing = 0.5f,
                    Speed = 0.9f, Clockwise = true, Spread = Vector3.zero, Scale = 0.58f, Seed = 9, Background = false },
    };

    [MenuItem("Tools/Arte/Montar peces de ambiente")]
    public static void Setup()
    {
        // material con la misma base que el del pez leon (URP Lit)
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            var lion = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Lionfish/Lionfish_Mat.mat");
            mat = lion != null ? new Material(lion) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = "Sargento_Mat";
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);

        // importacion: animacion generica sin avatar, clip "Swim" en bucle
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
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Sargento_Mat"), mat);
        imp.SaveAndReimport();

        var clip = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
        if (ctrl == null)
        {
            ctrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(CtrlPath, clip);
        }
        else
        {
            foreach (var st in ctrl.layers[0].stateMachine.states)
            {
                st.state.motion = clip;
                st.state.name = "Swim";
            }
            EditorUtility.SetDirty(ctrl);
        }

        // prefab de un pez: modelo + animacion, sin colision ni sombras (son pequenos y lejanos)
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var fish = (GameObject)PrefabUtility.InstantiatePrefab(src);
        fish.name = "Sargento_Fish";
        var anim = fish.GetComponent<Animator>();
        if (anim == null) anim = fish.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        foreach (var smr in fish.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.receiveShadows = false;
            smr.updateWhenOffscreen = false;
        }
        var fishPrefab = PrefabUtility.SaveAsPrefabAsset(fish, FishPrefabPath);
        Object.DestroyImmediate(fish);

        // zona de juego medida en la escena: los peces siempre quedan por fuera
        Vector3 center = PlayerCenter();
        float game = GameplayRadius(center, out string detail);
        Debug.Log($"[Arte] Peces: zona de juego hasta {game:F1} m del jugador ({detail})");

        // prefab con todos los grupos
        var root = new GameObject(RootName);
        foreach (var g in Groups)
        {
            var go = new GameObject(g.Name);
            go.transform.SetParent(root.transform, false);
            var school = go.AddComponent<AmbientFishSchool>();
            var so = new SerializedObject(school);
            float margin = g.Background ? 5.5f : 2.5f;
            float radius = Mathf.Max(g.Radius, game + margin + g.Swing + g.Spread.x);
            so.FindProperty("_fishPrefab").objectReferenceValue = fishPrefab;
            so.FindProperty("_count").intValue = g.Count;
            so.FindProperty("_centerAngle").floatValue = g.Angle;
            so.FindProperty("_arcHalfAngle").floatValue = g.Arc;
            so.FindProperty("_radius").floatValue = radius;
            so.FindProperty("_radiusSwing").floatValue = g.Swing;
            so.FindProperty("_height").floatValue = g.Height;
            so.FindProperty("_heightSwing").floatValue = g.HeightSwing;
            so.FindProperty("_speed").floatValue = g.Speed;
            so.FindProperty("_clockwise").boolValue = g.Clockwise;
            so.FindProperty("_spread").vector3Value = g.Spread;
            so.FindProperty("_fishScale").floatValue = g.Scale;
            so.FindProperty("_seed").intValue = g.Seed;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[Arte] Peces: {g.Name} con {g.Count} pez(es), entre {radius - g.Swing - g.Spread.x:F1} y {radius + g.Swing + g.Spread.x:F1} m del jugador");
        }
        var groupPrefab = PrefabUtility.SaveAsPrefabAsset(root, GroupPrefabPath);
        Object.DestroyImmediate(root);

        // en la escena abierta: se reemplaza el anterior si ya estaba
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in scene.GetRootGameObjects().Where(o => o.name == RootName).ToList())
        {
            Object.DestroyImmediate(go);
        }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(groupPrefab, scene);
        inst.transform.position = new Vector3(center.x, 0f, center.z);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        AssetDatabase.SaveAssets();
        Debug.Log($"[Arte] Listo: peces de ambiente en la escena {scene.name}");
    }

    static Vector3 PlayerCenter()
    {
        var cam = GameObject.Find("Main Camera");
        if (cam == null && Camera.main != null) cam = Camera.main.gameObject;
        return cam != null ? cam.transform.position : Vector3.zero;
    }

    // distancia mas lejana (en el piso) a la que pasa algo del juego: corales, peces del juego, basura, mancha y pulpo
    static float GameplayRadius(Vector3 center, out string detail)
    {
        float best = 0f;
        var found = new List<string>();
        foreach (var mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (mb == null || EditorUtility.IsPersistent(mb) || !mb.gameObject.scene.IsValid()) continue;
            string type = mb.GetType().Name;
            var so = new SerializedObject(mb);
            Vector3 p = mb.transform.position;
            float extra;
            switch (type)
            {
                case "CoralZone":
                    extra = 3f;
                    break;
                case "FishSpawner":
                    p = RefPosition(so, "_swimCenter", p);
                    extra = FloatField(so, "_swimRadius", 6f) + 1f;
                    break;
                case "TrashSpawner":
                    p = RefPosition(so, "_spawnCenter", p);
                    extra = FloatField(so, "_maxSpawnRadius", 6f) + 1f;
                    break;
                case "OilSpillSpawner":
                    extra = 3f;
                    break;
                case "OctopusEnemy":
                {
                    var cfg = so.FindProperty("_octopusConfig");
                    extra = 3f;
                    if (cfg != null && cfg.objectReferenceValue != null)
                    {
                        var cso = new SerializedObject(cfg.objectReferenceValue);
                        var sp = cso.FindProperty("_spawnPosition");
                        var am = cso.FindProperty("_zoneMoveAmplitude");
                        if (sp != null) p = sp.vector3Value;
                        if (am != null)
                        {
                            // se mueve de lado a lado: se toma el punto mas lejano y el tamano del pulpo
                            Vector3 sd = p - center;
                            float far = Mathf.Sqrt(Mathf.Pow(Mathf.Abs(sd.x) + am.vector2Value.x, 2f) + sd.z * sd.z);
                            float pulpo = far + 1.5f;
                            found.Add($"OctopusEnemy {pulpo:F1}");
                            best = Mathf.Max(best, pulpo);
                            continue;
                        }
                    }
                    break;
                }
                default:
                    continue;
            }
            Vector3 d = p - center;
            d.y = 0f;
            float r = d.magnitude + extra;
            found.Add($"{type} {r:F1}");
            best = Mathf.Max(best, r);
        }
        detail = found.Count > 0 ? string.Join(", ", found.Distinct()) : "no encontre nada del juego en la escena";
        return best > 0f ? best : 10f;
    }

    static Vector3 RefPosition(SerializedObject so, string field, Vector3 fallback)
    {
        var p = so.FindProperty(field);
        var t = p != null ? p.objectReferenceValue as Transform : null;
        return t != null ? t.position : fallback;
    }

    static float FloatField(SerializedObject so, string field, float fallback)
    {
        var p = so.FindProperty(field);
        return p != null && p.propertyType == SerializedPropertyType.Float ? p.floatValue : fallback;
    }
}
