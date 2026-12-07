#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using Canyon;

public static class CanyonSetup
{
    [MenuItem("Mellstroynost/Create HDRP canyon scene")]
    public static void CreateScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        const string folder = "Assets/PathlessInspired/Generated";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/PathlessInspired", "Generated");
        const string pipelinePath = folder + "/CanyonHDRP.asset";
        var pipeline = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(pipelinePath);
        if (pipeline == null)
        {
            pipeline = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(pipeline, pipelinePath);
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Canyon bootstrap");
        var builder = root.AddComponent<CanyonScene>();
        builder.paintedShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/PathlessInspired/Shaders/PaintedStone.shader");
        builder.emberShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/PathlessInspired/Shaders/EmberRibbon.shader");
        if (builder.paintedShader == null || builder.emberShader == null) { Debug.LogError("Canyon shaders are missing or did not import."); return; }
        EditorUtility.SetDirty(builder);
        string path = folder + "/Canyon.unity";
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Canyon scene created. If prompted, complete the HDRP Wizard fixes before pressing Play.");
    }
}
#endif
