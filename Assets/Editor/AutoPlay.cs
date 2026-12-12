using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 검증용 자동 플레이. 프로젝트 루트에 PLAY_REQUEST.txt 가 있으면
/// HouseScene 을 열고 플레이 모드로 진입한 뒤 8초 후 자동 종료한다.
/// </summary>
[InitializeOnLoad]
public static class AutoPlay
{
    const string Req = "PLAY_REQUEST.txt";
    const string KeyRunning = "AutoPlay.Running";
    const string KeyStop = "AutoPlay.StopAt";

    static AutoPlay()
    {
        EditorApplication.update += Pump;
    }

    static void Pump()
    {
        // 자동 종료
        if (SessionState.GetBool(KeyRunning, false))
        {
            if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool(KeyRunning, false);
                return;
            }
            float stop = SessionState.GetFloat(KeyStop, 0f);
            if (EditorApplication.isPlaying && Time.realtimeSinceStartup > 1f &&
                EditorApplication.timeSinceStartup > stop)
            {
                SessionState.SetBool(KeyRunning, false);
                Debug.Log("[AutoPlay] 플레이 모드 종료");
                EditorApplication.ExitPlaymode();
            }
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying) return;

        string path = Path.Combine(Directory.GetCurrentDirectory(), Req);
        if (!File.Exists(path)) return;

        // 재컴파일 전에 낡은 어셈블리로 실행되는 것을 막는다.
        if ((System.DateTime.Now - File.GetLastWriteTime(path)).TotalSeconds < 3.0) return;

        File.Delete(path);
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/HouseScene.unity", OpenSceneMode.Single);
            PlayerPrefs.SetInt("autoshot", 1);
            PlayerPrefs.Save();
            SessionState.SetBool(KeyRunning, true);
            SessionState.SetFloat(KeyStop, (float)EditorApplication.timeSinceStartup + 38f);
            Debug.Log("[AutoPlay] 플레이 모드 시작");
            EditorApplication.EnterPlaymode();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "PLAY_ERROR.txt"), e.ToString());
        }
    }
}
