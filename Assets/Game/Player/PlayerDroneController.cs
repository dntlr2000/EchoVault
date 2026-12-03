using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerDroneController : MonoBehaviour
    {
        private const string GameplayMapName = "Gameplay";

        [SerializeField, Min(0.1f)] private float moveSpeed = 6f;
        [SerializeField, Min(0.1f)] private float rotationSpeed = 18f;
        [SerializeField, Min(0f)] private float hoverAmplitude = 0.12f;
        [SerializeField, Min(0f)] private float hoverFrequency = 2.4f;
        [SerializeField] private Transform visualRoot;

        private CharacterController characterController;
        private DroneDash dash;
        private DronePulseWeapon weapon;
        private DroneScanner scanner;
        private PlayerInteractor interactor;
        private Vector3 movementDirection;
        private Vector3 aimDirection = Vector3.forward;
        private Vector3 visualBaseLocalPosition;
        private InputActionMap gameplayActions;
        private InputAction moveAction;
        private InputAction aimAction;
        private InputAction fireAction;
        private InputAction dashAction;
        private InputAction scanAction;
        private InputAction interactAction;
        private InputAction communicateAction;
        private InputAction pauseAction;
        private NoraPresentationDriver noraPresentation;
        private bool externalInputSuppressed;
        private int inputReleasedFrame = -1;

        public Vector3 AimDirection { get { return aimDirection; } }
        public float BaseMoveSpeed => moveSpeed;
        public Vector3 MovementDirection { get { return movementDirection; } }
        public DroneDash Dash { get { return dash; } }
        public DronePulseWeapon Weapon { get { return weapon; } }
        public DroneScanner Scanner { get { return scanner; } }
        public PlayerInteractor Interactor { get { return interactor; } }
        public bool IsExternalInputSuppressed { get { return externalInputSuppressed; } }
        public event Action CommunicateRequested;
        public event Action PauseRequested;

        // 이동·행동 컴포넌트와 시각 루트를 찾아 초기화합니다.
        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            dash = GetComponent<DroneDash>();
            weapon = GetComponent<DronePulseWeapon>();
            scanner = GetComponent<DroneScanner>();
            interactor = GetComponent<PlayerInteractor>();

            if (visualRoot == null)
                visualRoot = transform.Find("Visual");
            if (visualRoot != null)
                visualBaseLocalPosition = visualRoot.localPosition;

            ResolveInputActions();
        }

        // 프로젝트 전용 Gameplay Action Map을 활성화합니다.
        private void OnEnable()
        {
            if (gameplayActions == null)
                ResolveInputActions();
            gameplayActions?.Enable();
        }

        // 비활성 드론이 프로젝트 전역 입력을 소비하지 않도록 Gameplay Action Map을 비활성화합니다.
        private void OnDisable()
        {
            gameplayActions?.Disable();
            externalInputSuppressed = false;
            movementDirection = Vector3.zero;
        }

        // 프로젝트 Input Actions를 읽어 이동, 조준과 전투 행동을 갱신합니다.
        private void Update()
        {
            UpdateHoverVisual();
            if (!CanAcceptGameplayInput())
                return;

            movementDirection = ReadMovementInput();
            UpdateAimDirection();
            HandleActionInput();
            MoveDrone();
        }

        // Move Action의 2차원 값을 월드 수평 이동 벡터로 변환합니다.
        private Vector3 ReadMovementInput()
        {
            if (moveAction == null)
                return Vector3.zero;

            Vector2 input = moveAction.ReadValue<Vector2>();
            return Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);
        }

        // Aim Action의 화면 위치를 바닥 평면에 투영해 드론의 조준 방향을 갱신합니다.
        private void UpdateAimDirection()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null || aimAction == null)
            {
                if (movementDirection.sqrMagnitude > 0.001f)
                    aimDirection = movementDirection.normalized;
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(aimAction.ReadValue<Vector2>());
            Plane groundPlane = new Plane(Vector3.up, transform.position);
            if (groundPlane.Raycast(ray, out float enter))
            {
                Vector3 point = ray.GetPoint(enter);
                Vector3 direction = point - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.001f)
                    aimDirection = direction.normalized;
            }

            Quaternion targetRotation = Quaternion.LookRotation(aimDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
        }

        // Gameplay Action의 공격, 대시, 스캔, 상호작용과 시스템 요청을 처리합니다.
        private void HandleActionInput()
        {
            if (fireAction != null && fireAction.WasPressedThisFrame() && !IsPointerOwnedByNora())
                weapon?.TryFire();
            if (dashAction != null && dashAction.WasPressedThisFrame())
                dash?.TryStartDash(movementDirection.sqrMagnitude > 0.001f ? movementDirection : aimDirection);
            if (scanAction != null && scanAction.WasPressedThisFrame())
                scanner?.TryScan();
            if (interactAction != null && interactAction.WasPressedThisFrame())
                interactor?.TryInteract();
            if (communicateAction != null && communicateAction.WasPressedThisFrame())
                CommunicateRequested?.Invoke();
            if (pauseAction != null && pauseAction.WasPressedThisFrame())
                PauseRequested?.Invoke();
        }

        // UI Toolkit의 포커스 이벤트보다 먼저 실행되어도 NORA 영역 클릭으로 발사하지 않습니다.
        private bool IsPointerOwnedByNora()
        {
            if (noraPresentation == null)
                noraPresentation = FindAnyObjectByType<NoraPresentationDriver>();
            if (aimAction == null) return false;
            Vector2 screenPoint = aimAction.ReadValue<Vector2>();
            return (noraPresentation != null && noraPresentation.BlocksGameplayPointer(screenPoint)) ||
                   MissionHUD.BlocksGameplayPointer(screenPoint);
        }

        // 프로젝트 전역 InputActionAsset에서 필수 Gameplay Action을 찾아 캐시합니다.
        private void ResolveInputActions()
        {
            InputActionAsset projectActions = InputSystem.actions;
            gameplayActions = projectActions != null
                ? projectActions.FindActionMap(GameplayMapName, false)
                : null;

            moveAction = FindGameplayAction("Move");
            aimAction = FindGameplayAction("Aim");
            fireAction = FindGameplayAction("Fire");
            dashAction = FindGameplayAction("Dash");
            scanAction = FindGameplayAction("Scan");
            interactAction = FindGameplayAction("Interact");
            communicateAction = FindGameplayAction("Communicate");
            pauseAction = FindGameplayAction("Pause");

            if (gameplayActions == null || moveAction == null || aimAction == null || fireAction == null ||
                dashAction == null || scanAction == null || interactAction == null ||
                communicateAction == null || pauseAction == null)
            {
                Debug.LogError("ECHO VAULT Gameplay Input Actions are missing or incomplete.", this);
            }
        }

        // 현재 Gameplay Action Map에서 지정된 Action을 찾습니다.
        private InputAction FindGameplayAction(string actionName)
        {
            return gameplayActions != null ? gameplayActions.FindAction(actionName, false) : null;
        }

        // 일반 속도 또는 활성 대시 속도로 CharacterController를 이동합니다.
        private void MoveDrone()
        {
            Vector3 velocity = dash != null && dash.IsDashing
                ? dash.CurrentVelocity
                : movementDirection * moveSpeed;
            characterController.Move(velocity * Time.deltaTime);
        }

        // 본체에 부유와 이동 기울기를 적용해 정적 메시만으로 움직임을 표현합니다.
        private void UpdateHoverVisual()
        {
            if (visualRoot == null)
                return;

            float hover = Mathf.Sin(Time.time * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude;
            visualRoot.localPosition = visualBaseLocalPosition + Vector3.up * hover;
            Quaternion tilt = Quaternion.Euler(movementDirection.z * 7f, 0f, -movementDirection.x * 7f);
            visualRoot.localRotation = Quaternion.Slerp(
                visualRoot.localRotation,
                tilt,
                1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        // 임무 실패·최종 선택·완료 중에는 게임플레이 입력을 차단합니다.
        private bool CanAcceptGameplayInput()
        {
            if (GameSessionController.IsSimulationSuspended || externalInputSuppressed || inputReleasedFrame == Time.frameCount)
                return false;

            MissionDirector mission = MissionDirector.Instance;
            if (mission == null)
                return true;
            return !mission.HasFailed &&
                   mission.Phase != MissionPhase.FinalChoice &&
                   mission.Phase != MissionPhase.Completed;
        }

        // 대화 입력처럼 외부 UI가 키보드를 소유하는 동안 이동과 모든 게임플레이 행동을 차단합니다.
        public void SetExternalInputSuppressed(bool suppressed)
        {
            if (externalInputSuppressed && !suppressed)
                inputReleasedFrame = Time.frameCount;
            externalInputSuppressed = suppressed;
            if (suppressed)
                movementDirection = Vector3.zero;
        }

        // 자동 검증과 런 복원이 드론을 지정 위치로 안전하게 옮기게 합니다.
        public void TeleportTo(Vector3 worldPosition)
        {
            bool wasEnabled = characterController != null && characterController.enabled;
            if (wasEnabled) characterController.enabled = false;
            transform.position = worldPosition;
            if (wasEnabled) characterController.enabled = true;
        }
    }
}
