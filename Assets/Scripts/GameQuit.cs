using UnityEngine;

// 구버전 즉시종료 스크립트. ESC 메뉴는 GameManager/PauseManager가 처리한다.
public class GameQuit : MonoBehaviour
{
    void Awake(){ enabled=false; } void Update() { }
}
