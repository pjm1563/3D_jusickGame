using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StockHouse.EditorTools
{
    /// <summary>
    /// 빌드 시 보안/난독화 기본값을 강제한다.
    /// - Managed Stripping Level 상향
    /// - (선택) IL2CPP는 이미 선택된 경우에만 Release 구성 적용
    /// - Development Build/Script Debugging 비활성
    /// - 스택트레이스 노출 최소화
    /// </summary>
    public class BuildHardening : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var group = report.summary.platformGroup;
            var target = report.summary.platform;

            // 릴리스 빌드에서 디버그성 옵션 차단
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.buildWithDeepProfilingSupport = false;

            // 코드 스트리핑(관리 코드) - 난독화/리버싱 난이도 및 크기 개선
            // Medium 권장. 리플렉션 사용 코드가 있으면 link.xml로 보존 필요.
            PlayerSettings.SetManagedStrippingLevel(group, ManagedStrippingLevel.Medium);

            // IL2CPP는 역공학 난이도를 높이지만, 해당 플랫폼 모듈이 설치되어 있어야 함.
            // 미설치 환경에서 자동 강제 전환하면 빌드 오류가 나므로 "강제 전환"은 하지 않는다.
            try
            {
                var current = PlayerSettings.GetScriptingBackend(group);
                if (current == ScriptingImplementation.IL2CPP)
                {
                    PlayerSettings.SetIl2CppCompilerConfiguration(group, Il2CppCompilerConfiguration.Release);
                    Debug.Log("[BuildHardening] IL2CPP 감지: Release 구성 적용.");
                }
                else
                {
                    Debug.LogWarning("[BuildHardening] 현재 Scripting Backend가 Mono입니다. IL2CPP 모듈이 설치된 경우에만 Player Settings에서 IL2CPP로 전환하세요(미설치 시 빌드 오류).");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BuildHardening] IL2CPP 설정 확인 스킵: " + e.Message);
            }

            // 스택트레이스 최소화(정보 노출 완화)
            PlayerSettings.SetStackTraceLogType(LogType.Error, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Exception, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Assert, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);

            Debug.Log("[BuildHardening] Security hardening applied for " + target + " (dev/debug off, stripping=Medium, stacktrace=none)");
        }
    }
}
