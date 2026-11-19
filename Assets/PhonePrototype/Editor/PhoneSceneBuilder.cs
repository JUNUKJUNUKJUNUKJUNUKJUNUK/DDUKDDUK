#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TteokBangatgan.Phone.EditorTools
{
    /// <summary>스마트폰 프로토타입 씬을 만들어 Build Settings 에 등록한다.</summary>
    public static class PhoneSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/PhonePrototype.unity";

        [MenuItem("떡방앗간/스마트폰 프로토타입 씬 생성")]
        public static void BuildAndSaveScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.078f, 0.067f, 0.098f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;

            new GameObject("PhoneShell", typeof(PhoneShell));

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == ScenePath))
                list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Phone] 씬 생성 완료: {ScenePath}");
        }
    }
}
#endif
