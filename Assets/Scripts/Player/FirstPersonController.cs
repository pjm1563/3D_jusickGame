using UnityEngine;

namespace StockHouse
{
    /// <summary>1인칭 이동 + 마우스 시점 + 걷기 흔들림.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Transform cam;
        public float walkSpeed = 3.1f;
        public float sprintSpeed = 4.9f;
        public float mouseSensitivity = 2.4f;
        public float gravity = -18f;
        public float maxPitch = 85f;
        public float bobAmount = 0.028f;
        public float bobSpeed = 9f;

        public bool canMove = true;

        CharacterController _cc;
        float _yaw, _pitch, _vy, _bobT;
        Vector3 _camHome;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (cam == null)
            {
                var c = GetComponentInChildren<Camera>();
                if (c != null) cam = c.transform;
            }
            if (cam != null) _camHome = cam.localPosition;
            _yaw = transform.eulerAngles.y;
        }

        void Start() { SetCursor(true); }

        void Update()
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;

            // 에디터에서 ESC로 커서가 풀렸을 때 다시 잡아준다.
            if (!locked && canMove && Input.GetMouseButtonDown(0)) SetCursor(true);

            if (locked && canMove)
            {
                _yaw += Input.GetAxisRaw("Mouse X") * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxisRaw("Mouse Y") * mouseSensitivity, -maxPitch, maxPitch);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (cam != null) cam.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            Vector3 velocity = Vector3.zero;
            if (locked && canMove)
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                Vector3 dir = transform.right * h + transform.forward * v;
                if (dir.sqrMagnitude > 1f) dir.Normalize();
                float sp = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;
                velocity = dir * sp;

                if (dir.sqrMagnitude > 0.01f && _cc.isGrounded) _bobT += Time.deltaTime * bobSpeed;
            }

            if (_cc.isGrounded && _vy < 0f) _vy = -2f;
            _vy += gravity * Time.deltaTime;
            _cc.Move((velocity + Vector3.up * _vy) * Time.deltaTime);

            if (cam != null)
            {
                float targetY = _camHome.y + Mathf.Sin(_bobT) * bobAmount;
                var lp = cam.localPosition;
                lp.y = Mathf.Lerp(lp.y, targetY, Time.deltaTime * 12f);
                cam.localPosition = lp;
            }
        }

        public void SetCursor(bool lockedAndVisible)
        {
            if (lockedAndVisible && canMove)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }
}
