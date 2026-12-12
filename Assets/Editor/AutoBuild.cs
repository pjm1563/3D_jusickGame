using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 프로젝트 루트의 BUILD_REQUEST.txt 가 있으면 씬을 자동 생성한다.
/// (Unity를 켜 둔 상태에서도 다음 컴파일 후 실행됨)
/// </summary>
[InitializeOnLoad]
public static class AutoBuild
{
    const string RequestFile = "BUILD_REQUEST.txt";

    static AutoBuild()
    {
        EditorApplication.update += Pump;
    }

    static void Pump()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string req = Path.Combine(Directory.GetCurrentDirectory(), RequestFile);
        if (!File.Exists(req)) return;

        // 재컴파일이 끝나기 전에 낡은 어셈블리로 실행되는 것을 막는다.
        if ((System.DateTime.Now - File.GetLastWriteTime(req)).TotalSeconds < 3.0) return;

        File.Delete(req);
        Debug.Log("[AutoBuild] 씬 생성을 시작합니다.");
        try
        {
            try { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); } catch { }
            HouseBuilder.Build();
            AssetDatabase.Refresh();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "BUILD_ERROR.txt"), e.ToString());
        }
    }

    [MenuItem("Tools/주식게임/빌드 요청 파일 만들기", false, 20)]
    static void CreateRequest()
    {
        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), RequestFile), "build");
    }
}
